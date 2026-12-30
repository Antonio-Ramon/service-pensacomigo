using System.Text.RegularExpressions;
using CsCheck;
using PensaComigo.Application.Common;
using PensaComigo.Application.Posts.Criar;
using PensaComigo.Application.Tags.Criar;
using PensaComigo.Domain.Enums;

namespace PensaComigo.UnitTests.Propriedades;

public partial class GeradorSlugPropriedadesTests
{
    // Pedaços, não chars soltos: um char sorteado pode ser metade de emoji, que o JSON já recusa.
    private static readonly Gen<string> Texto =
        Gen.OneOf("a", "Z", "7", "ã", "É", "ç", "ß", "ª", "İ", "日", "ж", " ", "\t", "-", "--", "!", "_", "/", "🙏", "👨‍👩‍👧", "\u0301", "\u200b")
            .Array[0, 12].Select(string.Concat);

    [Fact]
    public void Slug_so_tem_minuscula_numero_e_hifen_simples() =>
        Texto.Sample(t => SlugValido().IsMatch(GeradorSlug.Gerar(t)), iter: 10_000);

    [Fact]
    public void Gerar_de_novo_nao_muda_o_slug() =>
        Texto.Sample(t => GeradorSlug.Gerar(GeradorSlug.Gerar(t)) == GeradorSlug.Gerar(t), iter: 10_000);

    [Fact]
    public void Titulo_aceito_sempre_gera_slug()
    {
        var validador = new CriarPostCommandValidator(TimeProvider.System);
        Texto.Sample(t =>
        {
            var erros = validador.Validate(new CriarPostCommand(
                Guid.NewGuid(), t, null, "posts/capa.webp", [], [], StatusPost.Rascunho, [], null, null)).Errors;
            return erros.Any(e => e.PropertyName == "Titulo") == (GeradorSlug.Gerar(t).Length == 0);
        }, iter: 10_000);
    }

    [Fact]
    public void Nome_de_tag_aceito_sempre_gera_slug()
    {
        var validador = new CriarTagCommandValidator();
        Texto.Where(t => t.Length <= 50).Sample(
            t => validador.Validate(new CriarTagCommand(t)).IsValid == (GeradorSlug.Gerar(t).Length > 0), iter: 10_000);
    }

    [Fact]
    public void Colisao_devolve_o_primeiro_slug_livre() =>
        Gen.Int[1, 12].HashSet[0, 12].Sample(numeros =>
        {
            static string Nome(int n) => n == 1 ? "post" : $"post-{n}";
            var primeiroLivre = Enumerable.Range(1, 13).First(n => !numeros.Contains(n));
            return GeradorSlug.ResolverColisao("post", numeros.Select(Nome)) == Nome(primeiroLivre);
        }, iter: 10_000);

    [GeneratedRegex("^([a-z0-9]+(-[a-z0-9]+)*)?$")]
    private static partial Regex SlugValido();
}
