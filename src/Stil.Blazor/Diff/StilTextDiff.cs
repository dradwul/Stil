using System.Text;

namespace Stil.Blazor.Diff;

internal enum StilDiffKind
{
    /// <summary>The same line on both sides.</summary>
    Same,

    /// <summary>A line that was removed, added, or both: an old line beside the new one.</summary>
    Changed,
}

/// <summary>A part of a line, and whether it changed.</summary>
internal readonly record struct StilDiffPiece(string Text, bool Changed);

/// <summary>A line on one side: its number, starting at 1, and its text in pieces.</summary>
internal sealed record StilDiffLine(int Number, IReadOnlyList<StilDiffPiece> Pieces);

/// <summary>A row of the comparison. One of the sides is null when a line has nothing beside it.</summary>
internal sealed record StilDiffRow(StilDiffKind Kind, StilDiffLine? Before, StilDiffLine? After);

/// <summary>Rows that belong together: changes with the lines around them, or unchanged lines to fold.</summary>
internal sealed record StilDiffSection(bool Folded, IReadOnlyList<StilDiffRow> Rows);

/// <summary>Compares two texts line by line, and the lines that changed word by word.</summary>
internal static class StilTextDiff
{
    // Lines that have less than this in common are not compared word by word: nearly all would be marked.
    private const double Similar = 0.5;

    // Beyond these, a change is paired in order, and a line is not compared word by word.
    private const int MaxPairs = 2500;
    private const int MaxTokens = 10_000;

    public static IReadOnlyList<StilDiffRow> Compare(string? before, string? after)
    {
        var a = Lines(before);
        var b = Lines(after);
        var (removed, added) = StilDiffAlgorithm.Compare(a, b);
        var rows = new List<StilDiffRow>();
        int i = 0, j = 0;
        while (i < a.Length || j < b.Length)
        {
            int aStart = i, bStart = j;
            while (i < a.Length && removed[i])
            {
                i++;
            }

            while (j < b.Length && added[j])
            {
                j++;
            }

            if (i > aStart || j > bStart)
            {
                AddChange(rows, a, aStart, i, b, bStart, j);
                continue;
            }

            rows.Add(new StilDiffRow(StilDiffKind.Same, Whole(a, i++), Whole(b, j++)));
        }

        return rows;
    }

    /// <summary>
    /// Folds the unchanged lines that are more than <paramref name="context"/> lines from a change.
    /// With null, nothing is folded.
    /// </summary>
    public static IReadOnlyList<StilDiffSection> Fold(IReadOnlyList<StilDiffRow> rows, int? context)
    {
        if (context is not { } around)
        {
            return [new StilDiffSection(false, rows)];
        }

        around = Math.Max(0, around);
        var near = new bool[rows.Count];
        var last = -1;
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i].Kind == StilDiffKind.Same)
            {
                continue;
            }

            for (var k = Math.Max(last + 1, i - around); k <= Math.Min(rows.Count - 1, i + around); k++)
            {
                near[k] = true;
                last = k;
            }
        }

        var sections = new List<StilDiffSection>();
        var shown = new List<StilDiffRow>();
        for (var i = 0; i < rows.Count;)
        {
            var start = i;
            while (i < rows.Count && !near[i])
            {
                i++;
            }

            // A single line takes no more room than the row that would fold it.
            if (i - start > 1)
            {
                Flush();
                sections.Add(new StilDiffSection(true, [.. rows.Skip(start).Take(i - start)]));
            }
            else
            {
                shown.AddRange(rows.Skip(start).Take(i - start));
            }

            while (i < rows.Count && near[i])
            {
                shown.Add(rows[i++]);
            }
        }

        Flush();
        return sections;

        void Flush()
        {
            if (shown.Count > 0)
            {
                sections.Add(new StilDiffSection(false, shown));
                shown = [];
            }
        }
    }

    // How a line ends (Windows or Unix), and whether the last one ends, is not a change of the text.
    private static string[] Lines(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }

        text = text.ReplaceLineEndings("\n");
        return (text.EndsWith('\n') ? text[..^1] : text).Split('\n');
    }

    private static StilDiffLine Whole(string[] lines, int index) => new(index + 1, [new StilDiffPiece(lines[index], false)]);

    // The removed lines a[aStart..aEnd] and the added b[bStart..bEnd] in the same place. Lines that are
    // alike go side by side and are compared word by word; what is left between them is paired in order.
    private static void AddChange(List<StilDiffRow> rows, string[] a, int aStart, int aEnd, string[] b, int bStart, int bEnd)
    {
        var before = Enumerable.Range(aStart, aEnd - aStart).Select(i => Tokens(a[i])).ToArray();
        var after = Enumerable.Range(bStart, bEnd - bStart).Select(i => Tokens(b[i])).ToArray();
        int i = 0, j = 0;
        foreach (var (x, y) in Pairs(before, after))
        {
            AddRest(x, y);
            var (left, right) = Words(before[x], after[y]);
            rows.Add(new StilDiffRow(StilDiffKind.Changed, new StilDiffLine(aStart + x + 1, left), new StilDiffLine(bStart + y + 1, right)));
            (i, j) = (x + 1, y + 1);
        }

        AddRest(before.Length, after.Length);

        void AddRest(int x, int y)
        {
            while (i < x || j < y)
            {
                rows.Add(new StilDiffRow(
                    StilDiffKind.Changed,
                    i < x ? Whole(a, aStart + i++) : null,
                    j < y ? Whole(b, bStart + j++) : null));
            }
        }
    }

    // The pairs of lines, in order on both sides, that together are the most alike.
    private static IEnumerable<(int Before, int After)> Pairs(List<string>[] before, List<string>[] after)
    {
        int n = before.Length, m = after.Length;
        if (n == 0 || m == 0)
        {
            return [];
        }

        if ((long)n * m > MaxPairs)
        {
            return Enumerable.Range(0, Math.Min(n, m)).Where(i => Likeness(before[i], after[i]) >= Similar).Select(i => (i, i));
        }

        var best = new double[n + 1, m + 1];
        var alike = new double[n, m];
        for (var i = n - 1; i >= 0; i--)
        {
            for (var j = m - 1; j >= 0; j--)
            {
                alike[i, j] = Likeness(before[i], after[j]);
                best[i, j] = Math.Max(best[i + 1, j], best[i, j + 1]);
                if (alike[i, j] >= Similar)
                {
                    best[i, j] = Math.Max(best[i, j], alike[i, j] + best[i + 1, j + 1]);
                }
            }
        }

        var pairs = new List<(int, int)>();
        for (int i = 0, j = 0; i < n && j < m;)
        {
            if (alike[i, j] >= Similar && best[i, j] <= alike[i, j] + best[i + 1, j + 1])
            {
                pairs.Add((i++, j++));
            }
            else if (best[i + 1, j] >= best[i, j + 1])
            {
                i++;
            }
            else
            {
                j++;
            }
        }

        return pairs;
    }

    // From 0 (nothing in common) to 1: how much of the two lines is the same words, whatever their order.
    private static double Likeness(List<string> before, List<string> after)
    {
        var counts = new Dictionary<string, int>();
        var total = 0;
        foreach (var token in before.Where(t => !string.IsNullOrWhiteSpace(t)))
        {
            counts[token] = counts.GetValueOrDefault(token) + 1;
            total += token.Length;
        }

        var common = 0;
        foreach (var token in after.Where(t => !string.IsNullOrWhiteSpace(t)))
        {
            total += token.Length;
            if (counts.GetValueOrDefault(token) > 0)
            {
                counts[token]--;
                common += token.Length;
            }
        }

        return total == 0 ? 0 : 2d * common / total;
    }

    private static (IReadOnlyList<StilDiffPiece> Before, IReadOnlyList<StilDiffPiece> After) Words(List<string> before, List<string> after)
    {
        if (before.Count + after.Count > MaxTokens)
        {
            return ([new StilDiffPiece(string.Concat(before), false)], [new StilDiffPiece(string.Concat(after), false)]);
        }

        var (removed, added) = StilDiffAlgorithm.Compare(before, after);

        // A space between two changed words is marked with them, so a changed phrase is one mark.
        int i = 0, j = 0;
        while (i < before.Count && j < after.Count)
        {
            if (removed[i])
            {
                i++;
            }
            else if (added[j])
            {
                j++;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(before[i]) && ChangedAt(i, j, -1) && ChangedAt(i, j, 1))
                {
                    removed[i] = added[j] = true;
                }

                i++;
                j++;
            }
        }

        // What both versions of a changed phrase start or end with, such as that space, is not a change.
        for (i = 0, j = 0; i < before.Count || j < after.Count; i++, j++)
        {
            int x = i, y = j;
            while (i < before.Count && removed[i])
            {
                i++;
            }

            while (j < after.Count && added[j])
            {
                j++;
            }

            for (int left = x, right = y; left < i && right < j && before[left] == after[right]; left++, right++)
            {
                removed[left] = added[right] = false;
                (x, y) = (left + 1, right + 1);
            }

            for (int left = i - 1, right = j - 1; left >= x && right >= y && before[left] == after[right]; left--, right--)
            {
                removed[left] = added[right] = false;
            }
        }

        return (Pieces(before, removed), Pieces(after, added));

        bool ChangedAt(int x, int y, int step) =>
            (x + step >= 0 && x + step < removed.Length && removed[x + step]) || (y + step >= 0 && y + step < added.Length && added[y + step]);
    }

    private static List<StilDiffPiece> Pieces(List<string> tokens, bool[] changed)
    {
        var pieces = new List<StilDiffPiece>();
        var text = new StringBuilder();
        for (var i = 0; i < tokens.Count; i++)
        {
            text.Append(tokens[i]);
            if (i == tokens.Count - 1 || changed[i + 1] != changed[i])
            {
                pieces.Add(new StilDiffPiece(text.ToString(), changed[i]));
                text.Clear();
            }
        }

        return pieces;
    }

    // Words and numbers, runs of space, and every other character by itself.
    private static List<string> Tokens(string line)
    {
        var tokens = new List<string>();
        for (var i = 0; i < line.Length;)
        {
            var start = i;
            var kind = KindOf(line, i);
            i += char.IsSurrogatePair(line, i) ? 2 : 1;
            while (kind != 0 && i < line.Length && KindOf(line, i) == kind)
            {
                i++;
            }

            tokens.Add(line[start..i]);
        }

        return tokens;
    }

    private static int KindOf(string line, int index) =>
        char.IsLetterOrDigit(line[index]) || char.GetUnicodeCategory(line[index]) is System.Globalization.UnicodeCategory.NonSpacingMark or System.Globalization.UnicodeCategory.ConnectorPunctuation ? 1
        : char.IsWhiteSpace(line[index]) ? 2
        : 0;
}
