using CsCheck;
using FluentValidation;
using MediatR;
using PensaComigo.Application.Messaging;
using PensaComigo.Application.Posts;
using PensaComigo.Application.Posts.Abrir;
using PensaComigo.Application.Posts.Criar;
using PensaComigo.Application.Posts.Deletar;
using PensaComigo.Application.Posts.Editar;
using PensaComigo.Domain.Entities;
using PensaComigo.Domain.Enums;
using PensaComigo.Domain.Exceptions;
using PensaComigo.Domain.Fluxos;
using PensaComigo.UnitTests.Fakes;

namespace PensaComigo.UnitTests.Propriedades;

/// <summary>
/// Os handlers de verdade contra a regra de antes da tabela (<see cref="Antigo"/>), em sequências
/// geradas de criar, editar, abrir e deletar com o relógio andando.
/// </summary>
public class FluxoDoPostPropriedadesTests
{
    private static readonly Guid Autor = Guid.Parse("22222222-2222-2222-2222-222222222222");

    // De poucos em poucos ticks: "vence exatamente agora" e "vence no tick seguinte" saem toda hora.
    private static readonly Gen<int> Avanco = Gen.Int[0, 3];
    private static readonly Gen<int?> Distancia = Gen.Int[-3, 4].Select(d => d == 4 ? (int?)null : d);
    private static readonly Gen<StatusPost> Status = Gen.Enum<StatusPost>();

    private static readonly Gen<(StatusPost Pedido, int? Distancia, int Avanco)[]> Passos =
        Gen.Select(Status, Distancia, Avanco).Array[1, 12];

    /// <summary>Cópia literal da regra dos handlers no commit anterior à tabela. Não simplifique.</summary>
    private static class Antigo
    {
        public static DateTime? DataAoCriar(StatusPost status, DateTime? escolhida, DateTime agora) => status switch
        {
            StatusPost.Publicado => agora,
            StatusPost.Agendado => escolhida,
            _ => null,
        };

        public static DateTime? DataAoEditar(StatusPost status, DateTime? atual, DateTime? escolhida, DateTime agora)
        {
            if (status == StatusPost.Publicado && (atual is null || atual > agora))
                return agora;
            else if (status == StatusPost.Agendado)
                return escolhida;
            return atual;
        }

        public static INotification[] AnuncioAoEditar(StatusPost antes, StatusPost depois, Post post)
        {
            var estavaNoAr = antes == StatusPost.Publicado;
            var ficouNoAr = depois == StatusPost.Publicado;
            if (!estavaNoAr && ficouNoAr) return [new PostPublicado(post.Id, post.Slug)];
            else if (estavaNoAr && !ficouNoAr) return [new PostRemovido(post.Id, post.Slug)];
            return [];
        }

        public static bool NoAr(StatusPost status, DateTime? data, DateTime agora) =>
            status == StatusPost.Publicado || (status == StatusPost.Agendado && data <= agora);
    }

    [Fact]
    public async Task Handlers_se_comportam_como_antes_da_tabela() =>
        await Passos.SampleAsync(async passos =>
        {
            var relogio = new RelogioFake();
            var fila = new FilaDeEventos();
            var tags = new SemTagsFake();

            var (pedido, distancia, _) = passos[0];
            var escolhida = Data(relogio, distancia);
            var repo = new PostRepositorioFake();
            await new CriarPostCommandHandler(repo, tags, null!, fila, relogio).Handle(
                new CriarPostCommand(Autor, "Meditar", null, "capa.webp", [], [], pedido, [], null, escolhida), default);

            var post = repo.Adicionado!;
            post.Autor = new Usuario { Id = Autor, Nome = "Autor" };
            repo = new PostRepositorioFake(post: post);

            var status = pedido;
            DateTime? primeira = null;
            var data = Antigo.DataAoCriar(pedido, escolhida, relogio.Agora);
            Igual(post, status, data, fila, pedido == StatusPost.Publicado ? [new PostPublicado(post.Id, post.Slug)] : []);
            await ConferirAbertura(repo, relogio, status, data);

            foreach (var (novo, dist, avanco) in passos.Skip(1))
            {
                relogio.Agora = relogio.Agora.AddTicks(avanco);
                await ConferirAbertura(repo, relogio, status, data);

                escolhida = Data(relogio, dist);
                if (status != StatusPost.Agendado || Antigo.NoAr(status, data, relogio.Agora))
                    primeira ??= data <= relogio.Agora ? data : null;

                var vencido = status == StatusPost.Agendado && Antigo.NoAr(status, data, relogio.Agora);
                var manter = vencido && novo == StatusPost.Agendado;
                var editar = () => new EditarPostCommandHandler(repo, tags, null!, fila, relogio).Handle(
                    new EditarPostCommand(post.Id, Autor, "Meditar", null, "capa.webp", [], [], novo, [], null, escolhida), default);

                if (novo == StatusPost.Agendado && !manter && !(escolhida > relogio.Agora))
                {
                    await Assert.ThrowsAsync<ValidationException>(editar);
                    Igual(post, status, data, fila, []);
                    continue;
                }

                await editar();
                var anuncio = manter ? [] : vencido
                    ? AnuncioDeAgendadoVencido(novo, post)
                    : Antigo.AnuncioAoEditar(status, novo, post);
                data = manter ? data : novo switch
                {
                    StatusPost.Rascunho => primeira,
                    StatusPost.Publicado => primeira ?? relogio.Agora,
                    _ => Antigo.DataAoEditar(novo, data, escolhida, relogio.Agora),
                };
                status = novo;
                Igual(post, status, data, fila, anuncio);
                Assert.Equal(relogio.Agora, post.DataAtualizacao);
                await ConferirAbertura(repo, relogio, status, data);
            }

            await new DeletarPostCommandHandler(repo, fila, relogio).Handle(new DeletarPostCommand(post.Id, Autor), default);
            Assert.Same(post, repo.Removido);
            Assert.Equal([new PostRemovido(post.Id, post.Slug)], fila.Drenar());
        }, iter: 20_000);

    private static INotification[] AnuncioDeAgendadoVencido(StatusPost novo, Post post) =>
        novo == StatusPost.Publicado ? [] : [new PostRemovido(post.Id, post.Slug)];

    /// <summary>O filtro do feed roda no banco; aqui ele é compilado e comparado com a regra antiga e com o estado.</summary>
    [Fact]
    public void Feed_e_leitura_concordam_sobre_o_que_esta_no_ar() =>
        Gen.Select(Status, Distancia).Sample((status, distancia) =>
        {
            var relogio = new RelogioFake();
            var post = new Post { Status = status, DataPublicacao = Data(relogio, distancia) };
            var antes = Antigo.NoAr(status, post.DataPublicacao, relogio.Agora);

            return FluxoDoPost.NoAr(relogio.Agora).Compile()(post) == antes
                && FluxoDoPost.EstaNoAr(FluxoDoPost.EstadoDe(post, relogio.Agora)) == antes;
        }, iter: 1_000);

    /// <summary>Só o relógio andando: a mudança de estado precisa estar na tabela, como <c>VencerData</c>.</summary>
    [Fact]
    public void O_relogio_so_faz_a_transicao_declarada() =>
        Gen.Select(Status, Distancia, Avanco).Sample((status, distancia, avanco) =>
        {
            var relogio = new RelogioFake();
            var post = new Post { Status = status, DataPublicacao = Data(relogio, distancia) };
            var de = FluxoDoPost.EstadoDe(post, relogio.Agora);
            var para = FluxoDoPost.EstadoDe(post, relogio.Agora.AddTicks(avanco));

            return de == para || FluxoDoPost.Transitar(de, EventoPost.VencerData).Para == para;
        }, iter: 1_000);

    [Fact]
    public void O_validador_so_aceita_agendar_para_depois_de_agora() =>
        Distancia.Sample(distancia =>
        {
            var relogio = new RelogioFake();
            var erros = new CriarPostCommandValidator(relogio).Validate(new CriarPostCommand(
                Autor, "Meditar", null, "capa.webp", [], [], StatusPost.Agendado, [], null, Data(relogio, distancia))).Errors;

            return erros.Any(e => e.PropertyName == "DataPublicacao") == distancia is null or <= 0;
        }, iter: 1_000);

    private static DateTime? Data(RelogioFake relogio, int? distancia) =>
        distancia is int d ? relogio.Agora.AddTicks(d) : null;

    private static void Igual(Post post, StatusPost status, DateTime? data, FilaDeEventos fila, INotification[] anuncio)
    {
        Assert.Equal(status, post.Status);
        Assert.Equal(data, post.DataPublicacao);
        Assert.Equal(anuncio, fila.Drenar());
    }

    private static async Task ConferirAbertura(PostRepositorioFake repo, RelogioFake relogio, StatusPost status, DateTime? data)
    {
        var erro = await Record.ExceptionAsync(() =>
            new AbrirPostCommandHandler(repo, new FilaDeEventos(), relogio).Handle(new AbrirPostCommand("meditar"), default));

        if (Antigo.NoAr(status, data, relogio.Agora)) Assert.Null(erro);
        else Assert.IsType<NaoEncontradoException>(erro);
    }
}
