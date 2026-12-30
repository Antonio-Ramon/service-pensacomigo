using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Gridify;
using Gridify.EntityFramework;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using MediatR;
using PensaComigo.Application;
using PensaComigo.Application.Auth;
using PensaComigo.Application.Comentarios;
using PensaComigo.Application.Curtidas;
using PensaComigo.Application.Posts;
using PensaComigo.Application.Links;
using PensaComigo.Application.Storage;
using PensaComigo.Persistence;
using PensaComigo.Shared.Erros;
using PensaComigo.Web.Auth;
using PensaComigo.Web.Exceptions;
using PensaComigo.Web.Links;
using PensaComigo.Web.Realtime;
using PensaComigo.Web.Storage;
using PensaComigo.Web.Swagger;
using PensaComigo.Web.Visitantes;

GridifyGlobalConfiguration.EnableEntityFrameworkCompatibilityLayer();
GridifyGlobalConfiguration.IgnoreNotMappedFields = true;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(mvc =>
{
    mvc.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
})
.ConfigureApiBehaviorOptions(mvc =>
{
    mvc.InvalidModelStateResponseFactory = ctx =>
    {
        var resposta = new RespostaErro
        {
            Message = "Não foi possível ler a requisição. Confira o formato dos campos.",
            Notifications =
            [
                .. ctx.ModelState
                     .Where(campo => campo.Value?.Errors.Count > 0)
                     .SelectMany(campo => campo.Value!.Errors
                         .Select(e => new Notificacao(campo.Key, e.ErrorMessage))),
            ],
        };

        return new ObjectResult(resposta) { StatusCode = StatusCodes.Status400BadRequest };
    };
});
builder.Services.AddApplication();

builder.Services.AddSignalR();
builder.Services.AddScoped<INotificationHandler<ComentarioCriado>, ComentarioCriadoHandler>();
builder.Services.AddScoped<INotificationHandler<CurtidasAtualizadas>, CurtidasAtualizadasHandler>();
builder.Services.AddScoped<INotificationHandler<PostVisualizado>, PostVisualizadoHandler>();
builder.Services.AddScoped<INotificationHandler<PostPublicado>, PostPublicadoHandler>();
builder.Services.AddScoped<INotificationHandler<PostRemovido>, PostRemovidoHandler>();
builder.Services.AddPersistence(builder.Configuration);

builder.Services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();
builder.Services.AddHttpClient<IGoogleCodeExchanger, GoogleCodeExchanger>();

// SSRF: religar o redirect automático pula a guarda de IP de cada salto.
builder.Services.AddScoped<IBuscadorPaginaExterna, BuscadorPaginaExterna>();
builder.Services.AddHttpClient(BuscadorPaginaExterna.ClienteHttp, c =>
    {
        c.Timeout = TimeSpan.FromSeconds(5);
        c.DefaultRequestHeaders.UserAgent.ParseAdd("PensaComigo-LinkPreview/1.0");
    })
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

builder.Services.AddOptions<SupabaseOptions>()
    .Bind(builder.Configuration.GetSection("Supabase"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHttpClient<IStorage, SupabaseStorage>((sp, http) =>
{
    var supabase = sp.GetRequiredService<IOptions<SupabaseOptions>>().Value;
    http.BaseAddress = new Uri($"{supabase.Url.TrimEnd('/')}/storage/v1/");
    http.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", supabase.ServiceRoleKey);
});

var proxiesConfiaveis = builder.Configuration.GetSection("ProxiesConfiaveis").Get<string[]>() ?? [];
builder.Services.Configure<ForwardedHeadersOptions>(opcoes =>
{
    opcoes.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
    opcoes.KnownProxies.Clear();
    opcoes.KnownIPNetworks.Clear();

    if (proxiesConfiaveis.Length == 0)
    {
        opcoes.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("0.0.0.0/0"));
        opcoes.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("::/0"));
        return;
    }

    opcoes.ForwardedHeaders |= ForwardedHeaders.XForwardedFor;

    foreach (var proxy in proxiesConfiaveis)
    {
        if (proxy.Contains('/'))
        {
            opcoes.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(proxy));
        }
        else
        {
            opcoes.KnownProxies.Add(IPAddress.Parse(proxy));
        }
    }
});

builder.Services.AddOptions<VisitantesOptions>()
    .Bind(builder.Configuration.GetSection("Visitantes"))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<HashVisitante>();

var origensFront = builder.Configuration.GetSection("OrigensFront").Get<string[]>() ?? [];
builder.Services.AddCors(opcoes => opcoes.AddDefaultPolicy(p => p
    .WithOrigins(origensFront)
    .WithMethods("GET", "POST", "PUT", "DELETE")
    .WithHeaders("Content-Type", "x-signalr-user-agent", "x-requested-with")
    .AllowCredentials()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var jwt = builder.Configuration.GetSection("Jwt");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"] ?? "")),
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = contexto =>
            {
                if (string.IsNullOrEmpty(contexto.Request.Headers.Authorization))
                    contexto.Token = contexto.Request.Cookies[PensaComigo.Web.Controllers.AuthController.CookieSessao];
                return Task.CompletedTask;
            },
            OnChallenge = async contexto =>
            {
                contexto.HandleResponse();
                contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;

                await contexto.Response.WriteAsJsonAsync(new RespostaErro
                {
                    Message = "Autenticação necessária. Envie um token válido.",
                    Notifications = [new Notificacao("Erro", "Token ausente, inválido ou expirado.")],
                });
            },
        };
    });
builder.Services.AddAuthorization(opcoes =>
    opcoes.AddPolicy("Admin", politica => politica.RequireClaim("is_admin", "true")));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
    });
    options.DocumentFilter<SecurityRequirementOperationFilter>();
});

var app = builder.Build();

app.UseForwardedHeaders();

app.UseExceptionHandler();

app.UseSwagger();
app.UseSwaggerUI(ui => ui.EnableTryItOutByDefault());

if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<TempoRealHub>("/hubs/tempo-real");

app.Run();

public partial class Program;
