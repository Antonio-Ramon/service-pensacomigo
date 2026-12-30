using Microsoft.AspNetCore.Authorization;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using PensaComigo.Application.Etapas;
using PensaComigo.Application.Etapas.Listar;

namespace PensaComigo.Web.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class EtapasController(ISender mediator) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EtapaResponse>>> Listar(CancellationToken ct) =>
        Ok(await mediator.Send(new ListarEtapasQuery(), ct));
}
