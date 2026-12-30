using Microsoft.CodeAnalysis.CSharp;

namespace PensaComigo.UnitTests.Arquitetura;

public class ComentariosTests
{
    [Fact]
    public void Nenhum_comentario_novo()
    {
        var encontrado = new[] { "src", "tests", "tools" }
            .SelectMany(Codigo.Arquivos)
            .Select(a => (Arquivo: a, Linhas: LinhasDeComentario(a)))
            .Where(f => f.Linhas > 0)
            .Select(f => $"{f.Arquivo}: {f.Linhas}")
            .ToList();

        Codigo.Conferir(
            "Nenhum comentário novo (linhas por arquivo). Apague o comentário: o porquê vai no commit ou no PR, " +
            "e o que o código puder dizer vira nome ou teste.",
            encontrado,
            "src/PensaComigo.Web/Controllers/AuthController.cs: 2",
            "src/PensaComigo.Web/Links/BuscadorPaginaExterna.cs: 2",
            "src/PensaComigo.Web/Program.cs: 1",
            "src/PensaComigo.Web/Visitantes/VisitantesOptions.cs: 1");
    }

    private static int LinhasDeComentario(string arquivo) =>
        CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(Codigo.Raiz, arquivo)))
            .GetRoot()
            .DescendantTrivia()
            .Where(t => t.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia
                or SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia)
            .Sum(t => t.ToString().TrimEnd().Split('\n').Length);
}
