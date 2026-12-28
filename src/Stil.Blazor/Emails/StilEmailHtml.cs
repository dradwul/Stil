using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Stil.Blazor.Emails;

/// <summary>
/// Turns the rendered HTML into the message: checks every address, reads the subject and writes the
/// text version. The components say with data-stil-text how they read as text, which is
/// taken out of the HTML: "skip" (not at all), "button" (its address on a line of its own) or "line".
/// </summary>
internal static partial class StilEmailHtml
{
    private const string Marker = "data-stil-text";
    private const int LineLength = 76;

    private static readonly HashSet<string> Void =
        ["area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "source", "track", "wbr"];

    private static readonly HashSet<string> Hidden = ["head", "style", "script", "title", "template"];

    // Blocks with an empty line around them, and those that only start a new line.
    private static readonly HashSet<string> Paragraphs = ["p", "h1", "h2", "h3", "h4", "h5", "h6", "table", "ul", "ol", "blockquote", "pre", "hr"];
    private static readonly HashSet<string> Lines = ["div", "tr", "td", "th", "li", "section", "article", "header", "footer", "address", "center"];

    public static StilEmailMessage ToMessage(string html, string component)
    {
        var root = Parse(html);
        var title = Find(root, "title") ?? throw new InvalidOperationException($"{component} has no StilEmail, the frame that an e-mail needs around it.");
        Check(root);

        var subject = OneLine(WebUtility.HtmlDecode(string.Concat(title.Children.OfType<Text>().Select(text => text.Value))));
        if (subject.Length == 0)
        {
            throw new InvalidOperationException($"{component} has no Subject.");
        }

        var clean = Token().Replace(html, token => token.Groups["name"].Success ? MarkerAttribute().Replace(token.Value, "") : token.Value);
        return new StilEmailMessage(subject, clean.Trim(), ToText(root.Children));
    }

    private abstract record Node;

    private sealed record Text(string Value) : Node;

    private sealed record Element(string Name, Dictionary<string, string> Attributes) : Node
    {
        public List<Node> Children { get; } = [];

        public string? this[string attribute] => Attributes.GetValueOrDefault(attribute);
    }

    private static Element Parse(string html)
    {
        var root = new Element("", []);
        var open = new Stack<Element>([root]);
        foreach (Match token in Token().Matches(html))
        {
            if (token.Groups["text"].Success)
            {
                open.Peek().Children.Add(new Text(token.Value));
            }

            if (!token.Groups["name"].Success)
            {
                continue;
            }

            var name = token.Groups["name"].Value.ToLowerInvariant();
            if (token.Groups["close"].Value == "/")
            {
                if (open.Any(element => element.Name == name))
                {
                    while (open.Pop().Name != name)
                    {
                    }
                }

                continue;
            }

            var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match attribute in Attribute().Matches(token.Groups["attributes"].Value))
            {
                attributes.TryAdd(attribute.Groups["name"].Value, WebUtility.HtmlDecode(attribute.Groups["value"].Value));
            }

            var node = new Element(name, attributes);
            open.Peek().Children.Add(node);
            if (!Void.Contains(name) && token.Groups["self"].Value != "/")
            {
                open.Push(node);
            }
        }

        return root;
    }

    private static Element? Find(Element element, string name) => element.Name == name
        ? element
        : element.Children.OfType<Element>().Select(child => Find(child, name)).FirstOrDefault(found => found is not null);

    // The components check theirs; this is for an <a> or <img> that an app writes itself.
    private static void Check(Element element)
    {
        if (element["href"] is { } href)
        {
            StilEmailUrl.Link(href);
        }

        if (element["src"] is { } src)
        {
            StilEmailUrl.Image(src);
        }

        foreach (var child in element.Children.OfType<Element>())
        {
            Check(child);
        }
    }

    private static string ToText(IEnumerable<Node> nodes)
    {
        var writer = new Writer();
        foreach (var node in nodes)
        {
            Write(node, writer);
        }

        return writer.ToString();
    }

    private static void Write(Node node, Writer writer)
    {
        if (node is Text text)
        {
            writer.Text(WebUtility.HtmlDecode(text.Value));
            return;
        }

        var element = (Element)node;
        if (Hidden.Contains(element.Name) || element[Marker] == "skip")
        {
            return;
        }

        var space = Paragraphs.Contains(element.Name) && element["role"] != "presentation" ? 2 : Paragraphs.Contains(element.Name) || Lines.Contains(element.Name) ? 1 : 0;
        writer.Break(space);
        switch (element.Name)
        {
            case "br":
                writer.NewLine();
                break;
            case "hr":
            case var _ when element[Marker] == "line":
                writer.Break(2);
                writer.Raw(new string('-', 20));
                writer.Break(2);
                break;
            case "img":
                writer.Text(element["alt"] ?? "");
                break;
            case "a":
                WriteLink(element, writer);
                break;
            case "ul" or "ol":
                WriteList(element, writer);
                break;
            case "table" when element["role"] != "presentation":
                WriteTable(element, writer);
                break;
            default:
                foreach (var child in element.Children)
                {
                    Write(child, writer);
                }

                break;
        }

        writer.Break(space);
    }

    private static void WriteLink(Element link, Writer writer)
    {
        var text = OneLine(ToText(link.Children));
        var url = link["href"]?.Trim() ?? "";
        if (link[Marker] == "button")
        {
            writer.Break(2);
            writer.Raw(text.Length == 0 ? url : $"{text}:\n{url}");
            writer.Break(2);
            return;
        }

        // An address that is its own text is written once; a mail or phone link without its scheme.
        var address = url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ? url[7..].Split('?')[0]
            : url.StartsWith("tel:", StringComparison.OrdinalIgnoreCase) ? url[4..]
            : url;
        // A phone number needs no second one, written for a machine.
        var same = url.StartsWith("tel:", StringComparison.OrdinalIgnoreCase) && text.Any(char.IsDigit)
            || string.Equals(text, address, StringComparison.OrdinalIgnoreCase)
            || address.EndsWith("://" + text.TrimEnd('/'), StringComparison.OrdinalIgnoreCase) && text.Length > 0;
        writer.Text(text.Length == 0 || address.Length == 0 || same ? (text.Length == 0 ? address : text) : $"{text} ({address})");
    }

    private static void WriteList(Element list, Writer writer)
    {
        var number = 1;
        foreach (var item in list.Children.OfType<Element>().Where(child => child.Name == "li"))
        {
            var bullet = list.Name == "ol" ? $"{number++}. " : "- ";
            writer.Break(1);
            writer.Raw(bullet + LineStart().Replace(ToText(item.Children), new string(' ', bullet.Length)));
        }
    }

    // A table of data in columns, or one line for each row when they are too wide.
    private static void WriteTable(Element table, Writer writer)
    {
        var rows = RowsOf(table)
            .Select(row => row.Children.OfType<Element>().Where(cell => cell.Name is "td" or "th")
                .Select(cell => (Text: ToText(cell.Children).Replace("\n\n", "\n", StringComparison.Ordinal).Replace("\n", ", ", StringComparison.Ordinal), Right: cell["align"] == "right"))
                .ToList())
            .Where(row => row.Count > 0)
            .ToList();
        if (rows.Count == 0)
        {
            return;
        }

        var widths = Enumerable.Range(0, rows.Max(row => row.Count)).Select(i => rows.Max(row => i < row.Count ? row[i].Text.Length : 0)).ToList();
        var fits = widths.Sum() + 2 * (widths.Count - 1) <= LineLength;
        foreach (var row in rows)
        {
            writer.Break(1);
            writer.Raw(fits
                ? string.Join("  ", row.Select((cell, i) => cell.Right ? cell.Text.PadLeft(widths[i]) : cell.Text.PadRight(widths[i]))).TrimEnd()
                : string.Join(": ", row.Select(cell => cell.Text)));
        }
    }

    private static IEnumerable<Element> RowsOf(Element table) => table.Children.OfType<Element>()
        .SelectMany(child => child.Name == "tr" ? [child] : child.Name is "thead" or "tbody" or "tfoot" ? RowsOf(child) : []);

    /// <summary>The text on one line. In a subject, a line break could start a header of its own.</summary>
    private static string OneLine(string text) =>
        Whitespace().Replace(string.Concat(text.Select(c => char.IsControl(c) ? ' ' : c)), " ").Trim();

    /// <summary>Writes text as a browser lays it out: spaces collapse, and breaks between blocks do not add up.</summary>
    private sealed class Writer
    {
        private readonly StringBuilder _text = new();
        private int _breaks;
        private bool _space;

        public void Break(int lines)
        {
            _breaks = Math.Max(_breaks, lines);
            _space &= lines == 0;
        }

        public void NewLine()
        {
            _breaks = Math.Min(_breaks + 1, 2);
            _space = false;
        }

        public void Text(string text)
        {
            foreach (var c in text)
            {
                if (char.IsWhiteSpace(c))
                {
                    _space = true;
                }
                else
                {
                    Flush();
                    _text.Append(c);
                }
            }
        }

        public void Raw(string text)
        {
            Flush();
            _text.Append(text);
        }

        private void Flush()
        {
            if (_text.Length > 0)
            {
                _text.Append('\n', _breaks);
                if (_space && _breaks == 0)
                {
                    _text.Append(' ');
                }
            }

            _breaks = 0;
            _space = false;
        }

        public override string ToString() => _text.ToString();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    // Where a line after the first starts, but not an empty one.
    [GeneratedRegex(@"(?<=\n)(?!\n)")]
    private static partial Regex LineStart();

    // A comment (Outlook's conditions are comments), a doctype, a tag or text.
    [GeneratedRegex(@"<!--.*?-->|<![^>]*>|<(?<close>/?)(?<name>[a-zA-Z][\w:-]*)(?<attributes>(?:\s+[^\s=>/""']+(?:\s*=\s*(?:""[^""]*""|'[^']*'|[^\s>""']+))?)*)\s*(?<self>/?)>|(?<text>[^<]+)", RegexOptions.Singleline)]
    private static partial Regex Token();

    [GeneratedRegex(@"(?<name>[^\s=>/""']+)(?:\s*=\s*(?:""(?<value>[^""]*)""|'(?<value>[^']*)'|(?<value>[^\s>""']+)))?")]
    private static partial Regex Attribute();

    [GeneratedRegex(@"\s" + Marker + @"=""[^""]*""")]
    private static partial Regex MarkerAttribute();
}
