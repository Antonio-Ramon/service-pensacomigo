using MediatR;
using PensaComigo.Domain.Exceptions;
using PensaComigo.Domain.Repositories;

namespace PensaComigo.Application.Comentarios.Moderar;

public class ModerarComentarioCommandHandler(IComentarioRepository comentarios)
    : IRequestHandler<ModerarComentarioCommand, Unit>
{
    public async Task<Unit> Handle(ModerarComentarioCommand cmd, CancellationToken ct)
    {
        var comentario = await comentarios.ObterPorIdAsync(cmd.Id, ct)
                         ?? throw new NaoEncontradoException("Comentário", cmd.Id);

        comentario.Aprovado = cmd.Aprovado;

        return Unit.Value;
    }
}
