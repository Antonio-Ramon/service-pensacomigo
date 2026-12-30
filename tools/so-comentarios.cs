#:package Microsoft.CodeAnalysis.CSharp@5.0.0
// Prova que uma mudança em .cs só tocou comentários: compara os tokens do Roslyn entre um commit e o disco.
// Uso, na raiz do repo: dotnet run tools/so-comentarios.cs -- <commit> [--listar]

using System.Diagnostics;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

if (args.Length == 0)
{
    Console.Error.WriteLine("Uso: dotnet run tools/so-comentarios.cs -- <commit> [--listar]");
    return 2;
}

var commit = args[0];
string[] pastas = ["src", "tests", "tools"];
var antes = Arquivos(["ls-tree", "-r", "-z", "--name-only", commit, "--", .. pastas]);
var depois = Arquivos(["ls-files", "-z", "--cached", "--others", "--exclude-standard", "--", .. pastas]).Where(File.Exists).ToHashSet();
var falhas = 0;
var (linhasAntes, linhasDepois, mudados) = (0, 0, 0);

// O diff não mostra arquivo sem `git add`, e um Directory.Build.props novo já muda o build.
var alterados = Nomes(["diff", "--name-only", "--no-renames", "-z", commit, "--", .. pastas])
    .Union(Nomes(["ls-files", "-z", "--others", "--exclude-standard", "--", .. pastas]));
foreach (var arquivo in alterados.Where(a => !EhCSharp(a)))
    Reprovar(arquivo, "não é .cs, então não há como provar");

foreach (var arquivo in antes.Union(depois).Order(StringComparer.Ordinal))
{
    if (!antes.Contains(arquivo) || !depois.Contains(arquivo))
    {
        Reprovar(arquivo, "arquivo criado ou apagado");
        continue;
    }

    var textoAntes = Git(["show", $"{commit}:{arquivo}"]);
    var textoDepois = File.ReadAllText(arquivo);
    var (arvoreAntes, arvoreDepois) = (CSharpSyntaxTree.ParseText(textoAntes), CSharpSyntaxTree.ParseText(textoDepois));
    var (codigoAntes, codigoDepois) = (Codigo(arvoreAntes), Codigo(arvoreDepois));
    linhasAntes += LinhasDeComentario(arvoreAntes);
    linhasDepois += LinhasDeComentario(arvoreDepois);
    if (textoAntes.TrimStart('\uFEFF') != textoDepois)
        mudados++;

    if (!codigoAntes.SequenceEqual(codigoDepois))
    {
        var i = codigoAntes.Zip(codigoDepois).TakeWhile(par => par.First == par.Second).Count();
        Reprovar(arquivo, $"token {i}: antes `{codigoAntes.ElementAtOrDefault(i).Texto}`, depois `{codigoDepois.ElementAtOrDefault(i).Texto}`");
    }

    if (args.Contains("--listar"))
        foreach (var c in Comentarios(arvoreDepois))
            Console.WriteLine($"{arquivo}:{c.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: {c.ToString().Trim()}");
}

Console.WriteLine($"{antes.Count} arquivos no commit, {mudados} com texto diferente, {falhas} reprovados. Linhas de comentário: {linhasAntes} antes, {linhasDepois} depois.");
return antes.Count > 0 && falhas == 0 ? 0 : 1;

void Reprovar(string arquivo, string motivo)
{
    falhas++;
    Console.Error.WriteLine($"REPROVADO {arquivo}: {motivo}");
}

// Diretivas (#if, #pragma) e texto desligado por #if não são tokens, mas mudam o que compila.
static List<(int Tipo, string Texto)> Codigo(SyntaxTree arvore) =>
    [.. arvore.GetRoot().DescendantTokens().SelectMany(t =>
        Compilaveis(t.LeadingTrivia).Append((t.RawKind, t.Text)).Concat(Compilaveis(t.TrailingTrivia)))];

static IEnumerable<(int, string)> Compilaveis(SyntaxTriviaList trivias) =>
    trivias.Where(t => t.IsDirective || t.IsKind(SyntaxKind.DisabledTextTrivia) || t.IsKind(SyntaxKind.SkippedTokensTrivia))
        .Select(t => (t.RawKind, t.ToFullString().Trim()));

static IEnumerable<SyntaxTrivia> Comentarios(SyntaxTree arvore) =>
    arvore.GetRoot().DescendantTrivia().Where(t => t.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia
        or SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia);

static int LinhasDeComentario(SyntaxTree arvore) =>
    Comentarios(arvore).Sum(c => c.ToString().TrimEnd().Split('\n').Length);

static HashSet<string> Arquivos(string[] argumentos) => [.. Nomes(argumentos).Where(EhCSharp)];

static string[] Nomes(string[] argumentos) => Git(argumentos).Split('\0', StringSplitOptions.RemoveEmptyEntries);

static bool EhCSharp(string arquivo) => arquivo.EndsWith(".cs", StringComparison.Ordinal);

static string Git(string[] argumentos)
{
    using var git = Process.Start(new ProcessStartInfo("git", argumentos)
    {
        RedirectStandardOutput = true,
        StandardOutputEncoding = Encoding.UTF8,
    })!;
    var saida = git.StandardOutput.ReadToEnd();
    git.WaitForExit();
    return git.ExitCode == 0 ? saida : throw new InvalidOperationException($"git {argumentos[0]} saiu com {git.ExitCode}");
}
