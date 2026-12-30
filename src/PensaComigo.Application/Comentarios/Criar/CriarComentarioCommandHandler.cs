using MediatR;
using PensaComigo.Application.Messaging;
using PensaComigo.Domain.Entities;
using PensaComigo.Domain.Exceptions;
using PensaComigo.Domain.Repositories;

namespace PensaComigo.Application.Comentarios.Criar;

public class CriarComentarioCommandHandler(
    IPostRepository posts,
    IComentarioRepository comentarios,
    IUsuarioRepository usuarios,
    LimitadorDeComentarios limitador,
    FilaDeEventos eventos)
    : IRequestHandler<CriarComentarioCommand, ComentarioResponse>
{
    public async Task<ComentarioResponse> Handle(CriarComentarioCommand cmd, CancellationToken ct)
    {
        if (cmd.UsuarioId is null)
            limitador.Registrar(cmd.Visitante);

        if (!await posts.ExistePorIdAsync(cmd.PostId, ct))
            throw new NaoEncontradoException("Post", cmd.PostId);

        if (cmd.ParentId is Guid paiId)
        {
            var pai = await comentarios.ObterPorIdAsync(paiId, ct)
                      ?? throw new NaoEncontradoException("Comentário", paiId);

            if (pai.ParentId is not null)
                throw new RegraDeNegocioException("Só é possível responder a um comentário original.");

            if (pai.PostId != cmd.PostId)
                throw new RegraDeNegocioException("O comentário respondido não é deste post.");
        }

        var usuario = cmd.UsuarioId is Guid id
            ? await usuarios.ObterPorIdAsync(id, ct) ?? throw new NaoEncontradoException("Usuário", id)
            : null;

        var comentario = new Comentario
        {
            Id = Guid.NewGuid(),
            PostId = cmd.PostId,
            ParentId = cmd.ParentId,
            UsuarioId = usuario?.Id,
            Autor = usuario?.Nome ?? cmd.Autor.Trim(),
            Conteudo = cmd.Conteudo.Trim(),
            Aprovado = true,
        };

        await comentarios.AdicionarAsync(comentario, ct);

        var resposta = new ComentarioResponse(
            comentario.Id, comentario.PostId, comentario.ParentId,
            comentario.Autor, comentario.Conteudo, comentario.Aprovado);

        eventos.Adicionar(new ComentarioCriado(resposta));

        return resposta;
    }
}
