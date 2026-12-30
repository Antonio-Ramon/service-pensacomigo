using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Gridify;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PensaComigo.Application.Comentarios;
using PensaComigo.Application.Comentarios.Criar;
using PensaComigo.Application.Comentarios.Listar;
using PensaComigo.Application.Comentarios.Moderar;
using PensaComigo.Domain.Common;
using PensaComigo.Web.Visitantes;

namespace PensaComigo.Web.Controllers;

[ApiController]
[Route("api/v1/posts/{postId:guid}/comentarios")]
public class ComentariosController(ISender mediator, HashVisitante hash) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost]
    public async Task<ActionResult<ComentarioResponse>> Criar(
        Guid postId, CriarComentarioRequest req, CancellationToken ct)
    {
        var command = new CriarComentarioCommand(
            postId, req.ParentId, req.Autor ?? string.Empty, req.Conteudo, hash.De(HttpContext), UsuarioLogado);

        return Ok(await mediator.Send(command, ct));
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<Pagina<ComentarioListaResponse>>> Listar(
        Guid postId, [FromQuery] GridifyQuery consulta, CancellationToken ct) =>
        Ok(await mediator.Send(
            new ListarComentariosQuery(postId, consulta) { IncluirOcultos = EhAdmin }, ct));

    private bool EhAdmin => User.HasClaim("is_admin", "true");

    private Guid? UsuarioLogado =>
        Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id) ? id : null;

    [Authorize(Policy = "Admin")]
    [HttpPatch("{id:guid}/ocultar")]
    public async Task<IActionResult> Ocultar(Guid id, CancellationToken ct)
    {
        await mediator.Send(new ModerarComentarioCommand(id, Aprovado: false), ct);

        return NoContent();
    }

    [Authorize(Policy = "Admin")]
    [HttpPatch("{id:guid}/reexibir")]
    public async Task<IActionResult> Reexibir(Guid id, CancellationToken ct)
    {
        await mediator.Send(new ModerarComentarioCommand(id, Aprovado: true), ct);

        return NoContent();
    }

    [Authorize(Policy = "Admin")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Deletar(Guid id, CancellationToken ct)
    {
        await mediator.Send(new DeletarComentarioCommand(id), ct);

        return NoContent();
    }
}
