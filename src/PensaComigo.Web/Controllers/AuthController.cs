using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using PensaComigo.Application.Auth;
using PensaComigo.Application.Auth.Login;

namespace PensaComigo.Web.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController(
    ISender mediator, IConfiguration config, IWebHostEnvironment env, ILogger<AuthController> logger) : ControllerBase
{
    public const string CookieSessao = "pc_sessao";
    private const string CookieOAuth = "pc_oauth";

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(
        LoginGoogleCommand command, CancellationToken ct) =>
        Ok(await mediator.Send(command, ct));

    [HttpGet("google/iniciar")]
    [AllowAnonymous]
    public IActionResult IniciarGoogle([FromQuery] string? returnUrl)
    {
        var destino = ResolverDestino(returnUrl);
        var state = Guid.NewGuid().ToString("N");

        Response.Cookies.Append(CookieOAuth, $"{state}|{destino}", new CookieOptions
        {
            HttpOnly = true,
            Secure = !env.IsDevelopment(),
            SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromMinutes(10),
            Path = "/api/v1/auth",
        });

        var query = new QueryString()
            .Add("client_id", config["Google:ClientId"]!)
            .Add("redirect_uri", UrlCallback())
            .Add("response_type", "code")
            .Add("scope", "openid email profile")
            .Add("state", state);

        return Redirect("https://accounts.google.com/o/oauth2/v2/auth" + query);
    }

    [HttpGet("google/callback")]
    [AllowAnonymous]
    public async Task<IActionResult> CallbackGoogle(
        [FromQuery] string? code, [FromQuery] string? state, [FromQuery] string? error,
        [FromServices] IGoogleCodeExchanger exchanger, CancellationToken ct)
    {
        var cookie = Request.Cookies[CookieOAuth];
        Response.Cookies.Delete(CookieOAuth, new CookieOptions { Path = "/api/v1/auth" });

        var destino = ResolverDestino(null);

        try
        {
            if (!string.IsNullOrEmpty(error))
                return RedirectComErro(destino, "cancelado");

            if (string.IsNullOrEmpty(state) || string.IsNullOrEmpty(code) ||
                cookie is null || !cookie.StartsWith(state + "|"))
                return RedirectComErro(destino, "expirado");

            destino = ResolverDestino(cookie[(state.Length + 1)..]);

            var idToken = await exchanger.TrocarCodePorIdTokenAsync(code, UrlCallback(), ct);
            var login = await mediator.Send(new LoginGoogleCommand(idToken), ct);

            Response.Cookies.Append(CookieSessao, login.Token, OpcoesCookieSessao(
                maxAge: TimeSpan.FromHours(8)));

            return Redirect(DestinoComSessao(destino, login.Token));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Falha no callback do Google");
            return RedirectComErro(destino, "falhou");
        }
    }

    private IActionResult RedirectComErro(string destino, string motivo) =>
        Redirect(QueryHelpers.AddQueryString(destino, "erro", motivo));

    [HttpPost("logout")]
    [AllowAnonymous]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(CookieSessao, OpcoesCookieSessao(maxAge: null));
        return NoContent();
    }

    private CookieOptions OpcoesCookieSessao(TimeSpan? maxAge)
    {
        var crossSite = config.GetValue("Auth:CookieCrossSite", false);
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = crossSite || !env.IsDevelopment(),
            SameSite = crossSite ? SameSiteMode.None : SameSiteMode.Lax,
            MaxAge = maxAge,
            Path = "/",
        };
    }

    // O JWT vai na URL (exposto a log e histórico) porque o front em outro domínio não lê o
    // cookie host-only da API. Só pode ir para origem que passou por ResolverDestino.
    private string DestinoComSessao(string destino, string token)
    {
        if (!config.GetValue("Auth:CookieCrossSite", false) ||
            !Uri.TryCreate(destino, UriKind.Absolute, out var uri))
            return destino;

        return QueryHelpers.AddQueryString(
            $"{uri.GetLeftPart(UriPartial.Authority)}/api/sessao/entrar",
            new Dictionary<string, string?> { ["sessao"] = token, ["para"] = destino });
    }

    private string ResolverDestino(string? returnUrl)
    {
        var origens = config.GetSection("OrigensFront").Get<string[]>() ?? [];
        if (returnUrl is not null &&
            origens.Any(o => returnUrl == o || returnUrl.StartsWith(o + "/", StringComparison.Ordinal)))
            return returnUrl;

        return origens.FirstOrDefault() ?? "/";
    }

    private string UrlCallback() => $"{Request.Scheme}://{Request.Host}/api/v1/auth/google/callback";
}
