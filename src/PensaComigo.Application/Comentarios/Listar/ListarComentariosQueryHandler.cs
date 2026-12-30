using MediatR;
using PensaComigo.Domain.Common;
using PensaComigo.Domain.Repositories;

namespace PensaComigo.Application.Comentarios.Listar;

public class ListarComentariosQueryHandler(IComentarioRepository comentarios, IPostRepository posts)
    : IRequestHandler<ListarComentariosQuery, Pagina<ComentarioListaResponse>>
{
    public async Task<Pagina<ComentarioListaResponse>> Handle(ListarComentariosQuery q, CancellationToken ct)
    {
        var pagina = await comentarios.ListarAsync(q.PostId, q.Consulta, q.IncluirOcultos, ct);
        var autorDoPost = await posts.ObterAutorIdAsync(q.PostId, ct);

        return new Pagina<ComentarioListaResponse>(
            pagina.Items.Select(c => new ComentarioListaResponse(
                c.Id, c.Autor, c.Conteudo, c.DataCriacao, c.Aprovado,
                c.Usuario?.ImagemUrl, EhAutor(c.UsuarioId, autorDoPost),
                c.Respostas.Select(r => new RespostaResponse(
                    r.Id, r.Autor, r.Conteudo, r.DataCriacao, r.Aprovado,
                    r.Usuario?.ImagemUrl, EhAutor(r.UsuarioId, autorDoPost))).ToList()))
                .ToList(),
            pagina.TotalItems);
    }

    private static bool EhAutor(Guid? usuarioId, Guid? autorDoPost) =>
        usuarioId is not null && usuarioId == autorDoPost;
}
