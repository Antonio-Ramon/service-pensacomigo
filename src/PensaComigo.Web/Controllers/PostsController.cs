using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PensaComigo.Application.Posts;
using PensaComigo.Application.Posts.Abrir;
using PensaComigo.Application.Posts.Criar;
using PensaComigo.Application.Posts.Deletar;
using PensaComigo.Application.Posts.Editar;
using PensaComigo.Application.Posts.Listar;
using PensaComigo.Application.Posts.Obter;
using PensaComigo.Domain.Common;

namespace PensaComigo.Web.Controllers;

/// <summary>Escrita de post é sempre em nome de si mesmo: o autor sai da claim `sub`,
/// nunca do corpo. Por isso o controller inteiro é <c>[Authorize]</c>.</summary>
[ApiController]
[Authorize]
[Route("api/v1/[controller]")]
public class PostsController(ISender mediator) : ControllerBase
{
    /// <summary>Feed público (só publicados). Autor logado vê rascunhos também e pode
    /// filtrar com <c>?filter=status=0</c>. Filtro/ordem/página na querystring (Gridify).</summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<Pagina<PostResumoResponse>>> Listar(
        [FromQuery] ListarPostsQuery query, CancellationToken ct)
    {
        // Sobrescreve SEMPRE, depois do binding: anônimo não vê rascunho nem pedindo na querystring.
        query.LeitorId = User.Identity?.IsAuthenticated == true ? AutorId : null;

        return Ok(await mediator.Send(query, ct));
    }

    /// <summary>Abrir post pelo slug (público). Rota `{slug}` fica depois de `{id:guid}`
    /// nas escritas, mas não conflita: aquelas são PUT/DELETE.</summary>
    [AllowAnonymous]
    [HttpGet("{slug}")]
    public async Task<ActionResult<PostDetalheResponse>> Abrir(string slug, CancellationToken ct) =>
        Ok(await mediator.Send(new AbrirPostCommand(slug), ct));

    /// <summary>Detalhe por id para o EDITOR (issue #29): só o dono, sem contar visualização.
    /// Prefixo `id/` para não colidir com a rota pública `{slug}`.</summary>
    [HttpGet("id/{id:guid}")]
    public async Task<ActionResult<PostDetalheResponse>> Obter(Guid id, CancellationToken ct) =>
        Ok(await mediator.Send(new ObterPostQuery(id, AutorId), ct));

    [HttpPost]
    public async Task<ActionResult<PostResponse>> Criar(CriarPostRequest req, CancellationToken ct)
    {
        var command = new CriarPostCommand(AutorId, req.Titulo, req.Dek, req.ImagemCapa, req.TagIds,
            req.Conteudo, req.Status, req.Moods ?? [], req.EtapaId, req.DataPublicacao);

        return Ok(await mediator.Send(command, ct));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<PostResponse>> Editar(Guid id, EditarPostRequest req, CancellationToken ct)
    {
        var command = new EditarPostCommand(id, AutorId, req.Titulo, req.Dek, req.ImagemCapa, req.TagIds,
            req.Conteudo, req.Status, req.Moods ?? [], req.EtapaId, req.DataPublicacao);

        return Ok(await mediator.Send(command, ct));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Deletar(Guid id, CancellationToken ct)
    {
        await mediator.Send(new DeletarPostCommand(id, AutorId), ct);

        return NoContent();
    }

    private Guid AutorId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
}
