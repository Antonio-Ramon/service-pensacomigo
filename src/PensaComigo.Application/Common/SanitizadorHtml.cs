using Ganss.Xss;
using PensaComigo.Domain.Enums;
using PensaComigo.Domain.ValueObjects;

namespace PensaComigo.Application.Common;

public static class SanitizadorHtml
{
    private static readonly HtmlSanitizer Sanitizer = Criar();

    private static readonly HashSet<string> RemoverComConteudo = ["script", "style", "iframe", "svg", "math", "object", "embed"];

    private static HtmlSanitizer Criar()
    {
        var s = new HtmlSanitizer();

        s.AllowedTags.Clear();
        s.AllowedTags.UnionWith([
            "p", "h2", "h3", "blockquote", "ul", "ol", "li", "hr",
            "strong", "em", "u", "s", "code", "mark", "a", "sup", "sub", "br",
            "div", "q", "b",
        ]);

        s.AllowedAttributes.Clear();
        s.AllowedAttributes.UnionWith(["href", "title", "class"]);

        s.AllowedSchemes.Clear();
        s.AllowedSchemes.UnionWith(["http", "https"]);

        s.AllowedClasses.Clear();
        s.AllowedClasses.UnionWith(["verse", "r", "aside"]);

        s.AllowedCssProperties.Clear();
        s.AllowedAtRules.Clear();

        s.KeepChildNodes = true;
        s.RemovingTag += (_, e) =>
        {
            if (RemoverComConteudo.Contains(e.Tag.TagName.ToLowerInvariant()))
                e.Tag.InnerHtml = string.Empty;
        };
        return s;
    }

    public static string Sanitizar(string html) => Sanitizer.Sanitize(html);

    public static void SanitizarBlocos(IEnumerable<Bloco> blocos)
    {
        foreach (var b in blocos)
            if (b.Tipo == TipoBloco.Texto && b.Html is not null)
                b.Html = Sanitizar(b.Html);
    }
}
