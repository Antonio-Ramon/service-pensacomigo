using System.Diagnostics;
using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using PensaComigo.Domain.Exceptions;
using PensaComigo.Shared.Erros;

namespace PensaComigo.Web.Exceptions;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger, IHostEnvironment ambiente) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        var (status, mensagem) = Traduzir(ex);

        var resposta = new RespostaErro
        {
            Message = mensagem,
            Notifications = Notificar(ex),
            Debug = ambiente.IsDevelopment() && status >= StatusCodes.Status500InternalServerError
                ? ex.ToString()
                : null,
        };

        var nivel = status >= StatusCodes.Status500InternalServerError ? LogLevel.Error : LogLevel.Information;
        logger.Log(nivel, ex, "{Status} em {Metodo} {Rota} (traceId {TraceId})",
            status, ctx.Request.Method, ctx.Request.Path, Activity.Current?.Id ?? ctx.TraceIdentifier);

        ctx.Response.StatusCode = status;

        await ctx.Response.WriteAsJsonAsync(resposta, options: null, contentType: "application/json", ct);

        return true;
    }

    private static (int Status, string Mensagem) Traduzir(Exception ex) => ex switch
    {
        NaoAutorizadoException => (StatusCodes.Status401Unauthorized, ex.Message),
        NaoEncontradoException => (StatusCodes.Status404NotFound, ex.Message),
        RegraDeNegocioException => (StatusCodes.Status422UnprocessableEntity, ex.Message),
        MuitasRequisicoesException => (StatusCodes.Status429TooManyRequests, ex.Message),

        ValidationException falhas when falhas.Errors.Any() =>
            (StatusCodes.Status422UnprocessableEntity,
             string.Join(" ", falhas.Errors.Select(e => e.ErrorMessage).Distinct())),
        ValidationException => (StatusCodes.Status422UnprocessableEntity, "Um ou mais campos estão inválidos."),

        DbUpdateException => (StatusCodes.Status409Conflict,
            "Não é possível concluir: este registro está em uso ou já existe."),

        _ => (StatusCodes.Status500InternalServerError, "Erro inesperado. Tente novamente."),
    };

    private static IReadOnlyList<Notificacao> Notificar(Exception ex) => ex switch
    {
        ValidationException falhas =>
            [.. falhas.Errors.Select(e => new Notificacao(
                JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), e.ErrorMessage))],

        NaoAutorizadoException or NaoEncontradoException or RegraDeNegocioException
            or MuitasRequisicoesException =>
            [new Notificacao("Erro", ex.Message)],

        DbUpdateException => [new Notificacao("Erro", "Registro em uso ou duplicado.")],

        _ => [new Notificacao("Erro", "Erro inesperado. Tente novamente.")],
    };
}
