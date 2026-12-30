using MediatR;
using PensaComigo.Application.Messaging;
using PensaComigo.Domain.Entities;
using PensaComigo.Domain.Exceptions;
using PensaComigo.Domain.Repositories;

namespace PensaComigo.Application.Curtidas.Curtir;

public class CurtirPostCommandHandler(IPostRepository posts, ILikeRepository likes, FilaDeEventos eventos)
    : IRequestHandler<CurtirPostCommand, Unit>
{
    public async Task<Unit> Handle(CurtirPostCommand cmd, CancellationToken ct)
    {
        if (!await posts.ExistePorIdAsync(cmd.PostId, ct))
            throw new NaoEncontradoException("Post", cmd.PostId);

        if (await likes.ExisteAsync(cmd.PostId, cmd.Visitante, ct))
            return Unit.Value;

        await likes.AdicionarAsync(new Like
        {
            Id = Guid.NewGuid(),
            PostId = cmd.PostId,
            ViewerHash = cmd.Visitante,
        }, ct);

        var qtd = await posts.AjustarCurtidasAsync(cmd.PostId, +1, ct);

        if (qtd is int total)
            eventos.Adicionar(new CurtidasAtualizadas(cmd.PostId, total));

        return Unit.Value;
    }
}
