using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace KD.UI.Rice.Controls.Markdowns;

/// <summary>Formatting of an inline HTML element the renderer understands (<c>&lt;sup&gt;</c>, <c>&lt;kbd&gt;</c>, …).</summary>
internal sealed class MdHtmlSpan(string tag) : MdContainerInline
{
    public string Tag { get; } = tag;
}

/// <summary>
/// HTML is not rendered, but the common bits of README files are honored: images, line breaks, links and simple
/// formatting tags (<c>b</c>, <c>i</c>, <c>code</c>, <c>kbd</c>, <c>sup</c>, …); other tags are dropped, their text kept.
/// </summary>
internal static partial class MarkdownHtml
{
    private static readonly HashSet<string> FormattingTags =
        ["b", "strong", "i", "em", "s", "del", "strike", "u", "ins", "code", "kbd", "tt", "samp", "sup", "sub", "mark", "small", "a"];

    private static readonly HashSet<string> BlockTags =
        ["p", "div", "h1", "h2", "h3", "h4", "h5", "h6", "li", "tr", "table", "ul", "ol", "blockquote", "pre", "details", "summary", "section", "header", "footer", "dt", "dd", "hr"];

    [GeneratedRegex(@"<(/?)([A-Za-z][A-Za-z0-9-]*)((?:\s+[^>]*?)?)(/?)>|<!--[\s\S]*?-->|<![^>]*>|<\?[\s\S]*?\?>", RegexOptions.IgnoreCase)]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"([A-Za-z_:][\w:.-]*)\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s""'=<>`]+))")]
    private static partial Regex AttributeRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"align\s*=\s*[""']?center", RegexOptions.IgnoreCase)]
    private static partial Regex CenterRegex();

    [GeneratedRegex(@"<summary(?:\s[^>]*)?>([\s\S]*?)</summary\s*>", RegexOptions.IgnoreCase)]
    private static partial Regex SummaryRegex();

    [GeneratedRegex(@"\bopen\b", RegexOptions.IgnoreCase)]
    private static partial Regex OpenAttributeRegex();

    public readonly record struct Tag(string Name, bool IsClosing, bool IsSelfClosing, IReadOnlyDictionary<string, string> Attributes);

    public static Tag? ParseTag(string html)
    {
        var m = TagRegex().Match(html);
        if (!m.Success || m.Groups[2].Length == 0)
            return null;
        var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match a in AttributeRegex().Matches(m.Groups[3].Value))
            attributes[a.Groups[1].Value] = WebUtility.HtmlDecode(a.Groups[2].Success ? a.Groups[2].Value : a.Groups[3].Success ? a.Groups[3].Value : a.Groups[4].Value);
        var name = m.Groups[2].Value.ToLowerInvariant();
        return new Tag(name, m.Groups[1].Length > 0, m.Groups[4].Length > 0 || name is "br" or "img" or "hr", attributes);
    }

    public static HtmlImage Image(Tag tag)
    {
        var image = new HtmlImage
        {
            Url = tag.Attributes.GetValueOrDefault("src") ?? "",
            Title = tag.Attributes.GetValueOrDefault("title"),
            Width = Dimension(tag.Attributes.GetValueOrDefault("width")),
            Height = Dimension(tag.Attributes.GetValueOrDefault("height")),
        };
        if (tag.Attributes.GetValueOrDefault("alt") is { Length: > 0 } alt)
            image.Children.Add(new MdText(alt));
        return image;
    }

    private static double? Dimension(string? value) =>
        value is not null && double.TryParse(value.TrimEnd('p', 'x'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) && d > 0 ? d : null;

    /// <summary>An image of an <c>&lt;img&gt;</c> tag, which may give its size.</summary>
    internal sealed class HtmlImage : MdContainerInline
    {
        public string Url { get; init; } = "";
        public string? Title { get; init; }
        public double? Width { get; init; }
        public double? Height { get; init; }
        public string AltText => MdInline.PlainTextOf(Children);
    }

    /// <summary>
    /// Pairs the opening and closing tags of a paragraph's inline HTML into spans; <c>&lt;br&gt;</c> and
    /// <c>&lt;img&gt;</c> become a line break and an image, unknown tags are dropped. The document is not changed.
    /// </summary>
    public static List<MdInline> Normalize(IReadOnlyList<MdInline> inlines)
    {
        if (!inlines.Any(i => i is MdHtmlInline))
            return inlines as List<MdInline> ?? inlines.ToList();
        var result = new List<MdInline>();
        for (var i = 0; i < inlines.Count; i++)
        {
            if (inlines[i] is not MdHtmlInline html)
            {
                result.Add(inlines[i]);
                continue;
            }
            if (ParseTag(html.Html) is not { } tag)
                continue;
            if (tag.Name == "br")
                result.Add(new MdLineBreak());
            else if (tag.Name == "img")
                result.Add(Image(tag));
            else if (!tag.IsClosing && !tag.IsSelfClosing && FormattingTags.Contains(tag.Name) && FindClose(inlines, i, tag.Name) is var close and > 0)
            {
                var children = Normalize(inlines.Skip(i + 1).Take(close - i - 1).ToList());
                result.Add(Span(tag, children));
                i = close;
            }
        }
        return result;
    }

    private static int FindClose(IReadOnlyList<MdInline> inlines, int open, string name)
    {
        var depth = 0;
        for (var j = open + 1; j < inlines.Count; j++)
        {
            if (inlines[j] is not MdHtmlInline h || ParseTag(h.Html) is not { } t || t.Name != name || t.IsSelfClosing)
                continue;
            if (!t.IsClosing)
                depth++;
            else if (depth-- == 0)
                return j;
        }
        return -1;
    }

    private static MdContainerInline Span(Tag tag, List<MdInline> children)
    {
        MdContainerInline span = tag.Name switch
        {
            "a" when tag.Attributes.GetValueOrDefault("href") is { } href => new MdLink { Url = href, Title = tag.Attributes.GetValueOrDefault("title") },
            "b" or "strong" => new MdStrong(),
            "i" or "em" => new MdEmphasis(),
            "s" or "del" or "strike" => new MdStrikethrough(),
            _ => new MdHtmlSpan(tag.Name),
        };
        span.Children.AddRange(children);
        return span;
    }

    /// <summary>The content of an HTML block as inlines: text, images, links and formatting; blocks become line breaks.</summary>
    public static (List<MdInline> Inlines, bool Centered) BlockToInlines(string html)
    {
        var flat = new List<MdInline>();
        var centered = CenterRegex().IsMatch(html);
        var position = 0;
        var inPre = false;
        foreach (Match m in TagRegex().Matches(html))
        {
            AddText(flat, html[position..m.Index], inPre);
            position = m.Index + m.Length;
            if (m.Groups[2].Length == 0)
                continue;
            var tag = ParseTag(m.Value)!.Value;
            if (tag.Name == "pre")
                inPre = !tag.IsClosing;
            if (tag.Name is "script" or "style")
            {
                // Their content is never text.
                if (!tag.IsClosing)
                {
                    var end = html.IndexOf("</" + tag.Name, position, StringComparison.OrdinalIgnoreCase);
                    position = end < 0 ? html.Length : end;
                }
                continue;
            }
            if (BlockTags.Contains(tag.Name) || tag.Name == "br")
            {
                if (flat.Count > 0 && flat[^1] is not MdLineBreak)
                    flat.Add(new MdLineBreak());
            }
            else
                flat.Add(new MdHtmlInline(m.Value));
        }
        AddText(flat, html[position..], inPre);
        while (flat.Count > 0 && flat[^1] is MdLineBreak)
            flat.RemoveAt(flat.Count - 1);
        while (flat.Count > 0 && flat[0] is MdLineBreak)
            flat.RemoveAt(0);
        return (Normalize(flat), centered);
    }

    private static void AddText(List<MdInline> output, string text, bool keepWhitespace)
    {
        if (text.Length == 0)
            return;
        text = WebUtility.HtmlDecode(text);
        if (!keepWhitespace)
        {
            text = WhitespaceRegex().Replace(text, " ");
            if (output.Count == 0 || output[^1] is MdLineBreak)
                text = text.TrimStart();
        }
        if (text.Length == 0 || (text == " " && output.Count > 0 && output[^1] is MdText { Text: [.., ' '] }))
            return;
        output.Add(new MdText(text));
    }

    /// <summary>
    /// Turns HTML that wraps Markdown blocks into container blocks: <c>&lt;details&gt;</c> … <c>&lt;/details&gt;</c>
    /// into <see cref="MdDetails"/> (the opening block gives the summary), a centering <c>div</c>, <c>p</c> or
    /// <c>center</c> closed in a later block into <see cref="MdCentered"/>. The blocks up to the HTML block that closes
    /// one are its content, nested ones too; an unclosed one runs to the end of its container.
    /// </summary>
    public static List<MdBlock> GroupDetails(List<MdBlock> blocks)
    {
        if (!blocks.Any(b => b is MdHtmlBlock h && WrapperRegex().IsMatch(h.Html)))
            return blocks;
        var result = new List<MdBlock>();
        var index = 0;
        Collect(blocks, ref index, result, closing: null);
        return result;
    }

    [GeneratedRegex(@"<details(\s[^>]*)?>|<center\s*>|<(div|p)\s[^>]*?align\s*=\s*[""']?center[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex WrapperRegex();

    /// <summary>
    /// Copies blocks into <paramref name="output"/> until the end tag <paramref name="closing"/> of the wrapper being
    /// read (null: to the end); true when it came.
    /// </summary>
    private static bool Collect(List<MdBlock> blocks, ref int index, List<MdBlock> output, string? closing)
    {
        while (index < blocks.Count)
        {
            var block = blocks[index++];
            if (block is not MdHtmlBlock html)
            {
                output.Add(block);
                continue;
            }
            var open = Wrapper(html.Html);
            var close = closing is null ? Match.Empty : Regex.Match(html.Html, $@"</{closing}\s*>", RegexOptions.IgnoreCase);
            if (close.Success && (open is null || close.Index < open.Index))
            {
                // What comes before the end tag is the last of the content; what follows it is outside again.
                AddHtml(output, html.Html[..close.Index], html.Line);
                var after = html.Html[(close.Index + close.Length)..];
                if (after.Trim().Length > 0)
                    blocks.Insert(index, new MdHtmlBlock { Html = after, Line = html.Line });
                return true;
            }
            if (open is null)
            {
                output.Add(block);
                continue;
            }
            AddHtml(output, html.Html[..open.Index], html.Line);
            var rest = html.Html[(open.Index + open.Length)..];
            var tag = open.Value.StartsWith("<details", StringComparison.OrdinalIgnoreCase) ? "details"
                : open.Value.StartsWith("<center", StringComparison.OrdinalIgnoreCase) ? "center" : open.Groups[2].Value.ToLowerInvariant();
            MdContainerBlock container;
            if (tag == "details")
            {
                var details = new MdDetails { Line = html.Line, IsOpen = OpenAttributeRegex().IsMatch(open.Groups[1].Value) };
                if (SummaryRegex().Match(rest) is { Success: true } summary)
                {
                    details.Summary.AddRange(BlockToInlines(summary.Groups[1].Value).Inlines);
                    rest = rest[(summary.Index + summary.Length)..];
                }
                if (details.Summary.Count == 0)
                    details.Summary.Add(new MdText("Details"));
                container = details;
            }
            else
                container = new MdCentered { Line = html.Line };
            output.Add(container);
            // The rest of the opening block is read again as the first of the content: it may close it too.
            if (rest.Trim().Length > 0)
                blocks.Insert(index, new MdHtmlBlock { Html = rest, Line = html.Line });
            Collect(blocks, ref index, container.Children, tag);
        }
        return false;
    }

    /// <summary>
    /// The first wrapper tag of an HTML block: a <c>details</c>, or a centering tag whose end is not in the same block
    /// (a centered block of HTML alone is centered as it is).
    /// </summary>
    private static Match? Wrapper(string html)
    {
        for (var m = WrapperRegex().Match(html); m.Success; m = m.NextMatch())
        {
            if (m.Value.StartsWith("<details", StringComparison.OrdinalIgnoreCase))
                return m;
            var tag = m.Value.StartsWith("<center", StringComparison.OrdinalIgnoreCase) ? "center" : m.Groups[2].Value;
            if (!Regex.IsMatch(html[(m.Index + m.Length)..], $@"</{tag}\s*>", RegexOptions.IgnoreCase))
                return m;
        }
        return null;
    }

    private static void AddHtml(List<MdBlock> output, string html, int line)
    {
        if (html.Trim().Length > 0)
            output.Add(new MdHtmlBlock { Html = html, Line = line });
    }

    /// <summary>Plain text of an HTML fragment.</summary>
    public static string ToPlainText(string html)
    {
        var builder = new StringBuilder();
        foreach (var inline in BlockToInlines(html).Inlines)
            builder.Append(inline is MdLineBreak ? "\n" : MdInline.PlainTextOf([inline]));
        return builder.ToString();
    }
}
