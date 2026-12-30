using System.Text.RegularExpressions;
using static PensaComigo.UnitTests.Arquitetura.Codigo;

namespace PensaComigo.UnitTests.Arquitetura;

/// <summary>
/// A arquitetura como regra. Cada lista passada a <c>Conferir</c> é legado congelado: só diminui.
/// Aumentar uma lista é mudar a arquitetura e precisa da decisão do dono.
/// </summary>
public partial class ArquiteturaTests
{
    [Theory]
    [InlineData("Domain", "")]
    [InlineData("Application", "Domain")]
    [InlineData("Persistence", "Application Domain")] // Application sem uso: dívida
    [InlineData("Shared", "Application Domain")]      // idem, as duas
    [InlineData("Web", "Application Persistence Shared")]
    public void Projeto_so_referencia_as_camadas_permitidas(string camada, string permitidas)
    {
        var referencias = Itens(camada, "ProjectReference")
            .Select(c => c.Replace('\\', '/').Split('/')[^1].Replace("PensaComigo.", "").Replace(".csproj", ""));

        Assert.Equal(permitidas.Split(' ', StringSplitOptions.RemoveEmptyEntries), referencias.Order());
    }

    [Theory]
    [InlineData("Domain", "Gridify")] // dívida: Domain não deve ter pacote
    [InlineData("Application", "FluentValidation FluentValidation.DependencyInjectionExtensions Gridify HtmlSanitizer MediatR Microsoft.Extensions.Caching.Memory Microsoft.Extensions.Logging.Abstractions")]
    [InlineData("Shared", "")]
    public void Camada_interna_so_usa_os_pacotes_listados(string camada, string permitidos) =>
        Assert.Equal(permitidos.Split(' ', StringSplitOptions.RemoveEmptyEntries), Itens(camada, "PackageReference|FrameworkReference").Order(StringComparer.Ordinal));

    [Fact]
    public void Domain_nao_conhece_nada_fora_dele() =>
        Conferir("Domain só usa System e o próprio Domain.",
            Contar("src/PensaComigo.Domain", @"^\s*(global )?using (static )?(?!System\b|PensaComigo\.Domain\b)[A-Z][\w.]*;"),
            "src/PensaComigo.Domain/Repositories/IComentarioRepository.cs: 1",
            "src/PensaComigo.Domain/Repositories/IPostRepository.cs: 1",
            "src/PensaComigo.Domain/Repositories/ITagRepository.cs: 1");

    [Fact]
    public void Application_nao_conhece_banco_nem_web() =>
        Conferir("Application não conhece EF Core, Npgsql, ASP.NET, Persistence nem Web. Declare uma interface e implemente fora.",
            Contar("src/PensaComigo.Application", @"\b(Microsoft\.EntityFrameworkCore|Microsoft\.AspNetCore|Npgsql|PensaComigo\.(Persistence|Web))\b"));

    [Fact]
    public void Persistence_nao_conhece_application_nem_web() =>
        Conferir("Persistence implementa interfaces do Domain.",
            Contar("src/PensaComigo.Persistence", @"\bPensaComigo\.(Application|Web)\b"));

    [Fact]
    public void Web_so_toca_o_banco_na_composicao() =>
        Conferir("Só o Program.cs conhece Persistence e EF Core. Traduza o erro na Persistence.",
            Contar("src/PensaComigo.Web", @"\b(Microsoft\.EntityFrameworkCore|PensaComigo\.Persistence)\b",
                a => a != "src/PensaComigo.Web/Program.cs"),
            "src/PensaComigo.Web/Exceptions/GlobalExceptionHandler.cs: 1");

    [Fact]
    public void Web_so_fala_com_a_aplicacao_pelo_mediator() =>
        Conferir("Controller e hub mandam command/query pelo ISender; nada de repositório ou DbContext.",
            Contar("src/PensaComigo.Web", @"\b(I\w+Repository|IUnitOfWork|\w*DbContext)\b",
                a => a != "src/PensaComigo.Web/Program.cs"));

    [Fact]
    public void Fatia_nao_importa_outra_fatia()
    {
        // O que é de todas. Pasta nova aqui é decisão de arquitetura.
        string[] compartilhadas = ["Behaviors", "Common", "Messaging", "Storage"];

        var cruzadas = Fontes("src/PensaComigo.Application")
            .SelectMany(f =>
            {
                var fatia = f.Arquivo.Split('/')[2];
                return ReferenciaAFatia().Matches(f.Texto)
                    .Select(m => m.Groups[1].Value)
                    .Where(outra => !fatia.EndsWith(".cs") && outra != fatia && !compartilhadas.Contains(fatia)
                                    && !compartilhadas.Contains(outra))
                    .Select(outra => $"{f.Arquivo} -> {outra}");
            })
            .Distinct().Order(StringComparer.Ordinal).ToList();

        Conferir("Caso de uso de uma funcionalidade não importa outra. Mova o que é comum para Common.", cruzadas,
            "src/PensaComigo.Application/Autores/ListarAutoresQuery.cs -> Posts",
            "src/PensaComigo.Application/Autores/ListarAutoresQueryHandler.cs -> Posts",
            "src/PensaComigo.Application/Posts/Abrir/AbrirPostCommandHandler.cs -> Tags",
            "src/PensaComigo.Application/Posts/Listar/ListarPostsQueryHandler.cs -> Tags",
            "src/PensaComigo.Application/Posts/Obter/ObterPostQueryHandler.cs -> Tags",
            "src/PensaComigo.Application/Posts/PostDetalheResponse.cs -> Etapas",
            "src/PensaComigo.Application/Posts/PostDetalheResponse.cs -> Tags",
            "src/PensaComigo.Application/Posts/PostResumoResponse.cs -> Etapas",
            "src/PensaComigo.Application/Posts/PostResumoResponse.cs -> Tags");
    }

    private const string EscritaDireta = @"\b(SaveChanges|SaveChangesAsync|CommitAsync|ExecuteUpdate|ExecuteUpdateAsync|ExecuteDelete|ExecuteDeleteAsync|ExecuteSql\w*|SqlQuery\w*)\s*(<[^>]*>)?\(";

    [Fact]
    public void So_os_pontos_listados_gravam_no_banco() =>
        Conferir("Quem grava é o UnitOfWorkBehavior. Escrita direta fura a transação.",
            Contar("src", EscritaDireta),
            "src/PensaComigo.Application/Behaviors/UnitOfWorkBehavior.cs: 1", // o ponto oficial
            "src/PensaComigo.Domain/Repositories/IUnitOfWork.cs: 1",          // a assinatura
            "src/PensaComigo.Persistence/PensaComigoDbContext.cs: 2",         // a implementação
            "src/PensaComigo.Persistence/Repositories/PostRepository.cs: 2"); // contadores, fora da transação

    [Fact]
    public void Contador_gravado_fora_da_transacao_nao_ganha_novos_usos() =>
        // Curtir e descurtir: defeito conhecido (descurtidas simultâneas zeram o contador).
        Conferir("AjustarCurtidasAsync e IncrementarVisualizacoesAsync gravam na hora, fora da transação.",
            Contar("src/PensaComigo.Application", @"\b(AjustarCurtidasAsync|IncrementarVisualizacoesAsync)\("),
            "src/PensaComigo.Application/Curtidas/Curtir/CurtirPostCommandHandler.cs: 1",
            "src/PensaComigo.Application/Curtidas/Descurtir/DescurtirPostCommandHandler.cs: 1",
            "src/PensaComigo.Application/Posts/Abrir/AbrirPostCommandHandler.cs: 1");

    [Fact]
    public void Entidade_nao_ganha_propriedade_com_set_publico() =>
        Conferir("Entidade nova ou campo novo muda por método, com set privado.",
            Contar("src/PensaComigo.Domain/Entities", @"\bpublic\b[^;{(\n]*\{\s*get;\s*set;\s*\}"),
            "src/PensaComigo.Domain/Entities/Comentario.cs: 12",
            "src/PensaComigo.Domain/Entities/Etapa.cs: 5",
            "src/PensaComigo.Domain/Entities/Like.cs: 5",
            "src/PensaComigo.Domain/Entities/Post.cs: 21",
            "src/PensaComigo.Domain/Entities/Tag.cs: 5",
            "src/PensaComigo.Domain/Entities/Usuario.cs: 9");

    [Fact]
    public void Nenhum_diagnostico_e_suprimido() =>
        Conferir("Conserte a causa. Supressão esconde a violação.",
            [.. Contar("src", Supressao), .. Contar("tests", Supressao)]);

    // Ancorado no começo da linha: o texto deste próprio padrão não conta como supressão.
    private const string Supressao = @"^\s*(#pragma\s+warning\s+disable|\[\s*(assembly:\s*)?[\w.]*SuppressMessage)";

    [Theory]
    [InlineData("var x = 1; // usa SaveChanges() depois", false)]
    [InlineData("/// <summary>chama SaveChangesAsync()</summary>", false)]
    [InlineData("await db.SaveChangesAsync(ct);", true)]
    [InlineData("db.Database.SqlQuery<int>($\"x\")", true)]
    [InlineData("var u = \"https://ex.com\"; db.SaveChanges();", true)]
    public void Detector_de_escrita_ignora_comentario_e_pega_chamada(string linha, bool pega) =>
        Assert.Equal(pega, Escrita().IsMatch(SemComentarios(linha)));

    [Fact]
    public void Catraca_reprova_violacao_nova_e_excecao_morta()
    {
        Assert.Throws<Xunit.Sdk.TrueException>(() => Conferir("r", ["a.cs: 2"], "a.cs: 1"));
        Assert.Throws<Xunit.Sdk.TrueException>(() => Conferir("r", [], "a.cs: 1"));
        Conferir("r", ["a.cs: 1"], "a.cs: 1");
    }

    private static IEnumerable<string> Itens(string camada, string elemento) =>
        Regex.Matches(File.ReadAllText(Path.Combine(Raiz, $"src/PensaComigo.{camada}/PensaComigo.{camada}.csproj")),
                $"<(?:{elemento}) Include=\"([^\"]+)\"")
            .Select(m => m.Groups[1].Value);

    [GeneratedRegex(@"\bPensaComigo\.Application\.(\w+)")]
    private static partial Regex ReferenciaAFatia();
    [GeneratedRegex(EscritaDireta)]
    private static partial Regex Escrita();
}
