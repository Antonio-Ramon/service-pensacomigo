using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PensaComigo.Application.Tags;
using PensaComigo.Application.Tags.Criar;
using PensaComigo.Application.Tags.Deletar;
using PensaComigo.Application.Tags.Listar;
using PensaComigo.Domain.Common;

namespace PensaComigo.Web.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class TagsController(ISender mediator) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<Pagina<TagResponse>>> Listar(
        [FromQuery] ListarTagsQuery query, CancellationToken ct) =>
        Ok(await mediator.Send(query, ct));

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<TagResponse>> Criar(CriarTagCommand command, CancellationToken ct) =>
        Ok(await mediator.Send(command, ct));

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Deletar(Guid id, CancellationToken ct)
    {
        await mediator.Send(new DeletarTagCommand(id), ct);

        return NoContent();
    }
}
