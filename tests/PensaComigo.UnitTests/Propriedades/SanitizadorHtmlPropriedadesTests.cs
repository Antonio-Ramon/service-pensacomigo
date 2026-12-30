using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using CsCheck;
using PensaComigo.Application.Common;

namespace PensaComigo.UnitTests.Propriedades;

public partial class SanitizadorHtmlPropriedadesTests
{
    // Escrita de novo aqui de propósito: se alguém afrouxar a lista do sanitizador, o teste acusa.
    private static readonly HashSet<string> Tags =
        ["p", "h2", "h3", "blockquote", "ul", "ol", "li", "hr", "strong", "em", "u", "s", "code", "mark", "a", "sup", "sub", "br", "div", "q", "b"];
    private static readonly HashSet<string> Atributos = ["href", "title", "class"];
    private static readonly HashSet<string> Classes = ["verse", "r", "aside"];

    private static readonly Gen<string> Tag = Gen.OneOf(
        "p", "h2", "ul", "li", "a", "A", "div", "q", "b", "code", "script", "ScRiPt", "style", "iframe", "svg", "math",
        "mtext", "img", "form", "input", "object", "template", "noscript", "textarea", "title", "table", "td", "select", "span");

    private static readonly Gen<string> Atributo = Gen.OneOf(
        " href=\"https://ex.com\"", " href=\"/post\"", " href=\"javascript:alert(1)\"", " href=\" JaVaScRiPt:alert(1)\"",
        " href=\"java&#10;script:alert(1)\"", " href=\"&#1;javascript:alert(1)\"", " href=data:text/html,x", " href=\"vbscript:x\"",
        " href=\"//ex.com\"", " src=x", " onerror=alert(1)", " onclick='a()'", " style=\"color:red\"", " class=\"verse r x\"",
        " class=aside", " title=\"a&quot;><script>x\"", " id=x", " xlink:href=\"javascript:x\"", " srcdoc=\"<b>\"", " /");

    // Fragmentos soltos, sem fechar tag nem aspas direito: é o HTML torto que engana sanitizador.
    private static readonly Gen<string> Html =
        Gen.OneOf(
                Gen.Select(Tag, Atributo.Array[0, 3], (t, a) => $"<{t}{string.Concat(a)}>"),
                Tag.Select(t => $"</{t}>"),
                Gen.OneOf("texto", "&lt;script&gt;", "<!--", "-->", "<![CDATA[", "]]>", "<", ">", "\"", "'", "&", "\0", "<a href=\""))
            .Array[0, 12].Select(string.Concat);

    [Fact]
    public void So_sobrevive_o_que_esta_na_lista() =>
        Html.Sample(sujo =>
        {
            var corpo = new HtmlParser().ParseDocument(SanitizadorHtml.Sanitizar(sujo)).Body!;
            return corpo.QuerySelectorAll("*").All(e =>
                Tags.Contains(e.LocalName)
                && e.Attributes.All(a => Atributos.Contains(a.Name))
                && e.ClassList.All(Classes.Contains)
                && LinkSeguro(e.GetAttribute("href")));
        }, iter: 20_000);

    // Compara o texto, não o HTML: em link dentro de link o parser reorganiza as tags na segunda passada.
    [Fact]
    public void Salvar_de_novo_nao_perde_texto() =>
        Html.Sample(sujo =>
        {
            var limpo = SanitizadorHtml.Sanitizar(sujo);
            return Texto(SanitizadorHtml.Sanitizar(limpo)) == Texto(limpo);
        }, iter: 20_000);

    private static string Texto(string html) => new HtmlParser().ParseDocument(html).Body!.TextContent;

    private static bool LinkSeguro(string? href)
    {
        // Navegador ignora espaço e caractere de controle ao ler o esquema.
        var visto = Controle().Replace(href ?? "", "").ToLowerInvariant();
        var esquema = Esquema().Match(visto);
        return !esquema.Success || esquema.Groups[1].Value is "http" or "https";
    }

    [GeneratedRegex(@"[\x00-\x20]")]
    private static partial Regex Controle();
    [GeneratedRegex("^([a-z][a-z0-9+.-]*):")]
    private static partial Regex Esquema();
}
