using System.Diagnostics;
using Stil.Blazor.Diff;

namespace Stil.Blazor.Tests;

public class StilTextDiffTests
{
    private static string Side(IEnumerable<StilDiffPiece> pieces) =>
        string.Concat(pieces.Select(p => p.Changed ? $"[{p.Text}]" : p.Text));

    // "=" the same, "-" removed, "+" added, "~" both.
    private static string[] Show(string? before, string? after) =>
        [.. StilTextDiff.Compare(before, after).Select(row => row switch
        {
            { Kind: StilDiffKind.Same } => $"= {Side(row.Before!.Pieces)}",
            { After: null } => $"- {Side(row.Before!.Pieces)}",
            { Before: null } => $"+ {Side(row.After!.Pieces)}",
            _ => $"~ {Side(row.Before!.Pieces)} | {Side(row.After!.Pieces)}",
        })];

    private static int LongestCommon(int[] a, int[] b)
    {
        var length = new int[a.Length + 1, b.Length + 1];
        for (var i = 1; i <= a.Length; i++)
        {
            for (var j = 1; j <= b.Length; j++)
            {
                length[i, j] = a[i - 1] == b[j - 1] ? length[i - 1, j - 1] + 1 : Math.Max(length[i - 1, j], length[i, j - 1]);
            }
        }

        return length[a.Length, b.Length];
    }

    [Fact]
    public void TheChangesAreRightAndTheShortestForRandomSequences()
    {
        var random = new Random(27);
        for (var round = 0; round < 4000; round++)
        {
            var values = random.Next(1, 8);
            var a = Enumerable.Range(0, random.Next(0, 25)).Select(_ => random.Next(values)).ToArray();
            var b = Enumerable.Range(0, random.Next(0, 25)).Select(_ => random.Next(values)).ToArray();

            var (removed, added) = StilDiffAlgorithm.Compare(a, b);

            var keptA = a.Where((_, i) => !removed[i]).ToArray();
            Assert.Equal(keptA, b.Where((_, i) => !added[i]).ToArray());
            Assert.Equal(LongestCommon(a, b), keptA.Length);
        }
    }

    [Fact]
    public void TheChangesAreStillRightWhenTheSearchGivesUp()
    {
        var random = new Random(271);
        for (var round = 0; round < 1000; round++)
        {
            var a = Enumerable.Range(0, random.Next(0, 60)).Select(_ => random.Next(6)).ToArray();
            var b = Enumerable.Range(0, random.Next(0, 60)).Select(_ => random.Next(6)).ToArray();

            var (removed, added) = StilDiffAlgorithm.Compare(a, b, maxCost: random.Next(1, 5));

            Assert.Equal(a.Where((_, i) => !removed[i]).ToArray(), b.Where((_, i) => !added[i]).ToArray());
        }
    }

    [Fact]
    public void LongTextsThatDifferInEveryWayAreComparedInReasonableTime()
    {
        // The same lines in another order, so none can be left out of the search: the hardest case.
        var random = new Random(3);
        var lines = Enumerable.Range(0, 10_000).Select(i => $"line {i}").ToArray();
        var before = string.Join('\n', lines);
        random.Shuffle(lines);
        var watch = Stopwatch.StartNew();

        var rows = StilTextDiff.Compare(before, string.Join('\n', lines));

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), $"It took {watch.Elapsed}.");
        Assert.Equal(10_000, rows.Count(r => r.Before is not null));
        Assert.Equal(10_000, rows.Count(r => r.After is not null));
    }

    [Fact]
    public void ALineThatChangedIsComparedWordByWord() =>
        Assert.Equal(
            ["= Hello", "~ The meeting is on [Monday] at [10]. | The meeting is on [Tuesday] at [11].", "= Bye"],
            Show("Hello\nThe meeting is on Monday at 10.\nBye", "Hello\nThe meeting is on Tuesday at 11.\nBye"));

    [Fact]
    public void AChangedPhraseIsOneMark() =>
        Assert.Equal(
            ["~ We sail to [Ven on Friday], weather permitting. | We sail to [Bornholm next week], weather permitting."],
            Show("We sail to Ven on Friday, weather permitting.", "We sail to Bornholm next week, weather permitting."));

    [Theory]
    [InlineData("Return the key to the harbor office before 18.", "Return the key to the locker by the gate before 20.", "~ Return the key to the [harbor office] before [18]. | Return the key to the [locker by the gate] before [20].")]
    [InlineData("the sender is Harbor", "the sender is Harbor boat club", "~ the sender is Harbor | the sender is Harbor[ boat club]")]
    public void AMarkDoesNotTakeInTheSpaceAroundThePhrase(string before, string after, string expected) =>
        Assert.Equal([expected], Show(before, after));

    [Fact]
    public void TheWordsOfALineAreAllThereWhateverIsMarked()
    {
        var random = new Random(28);
        string[] words = ["a", "bb", " ", "  ", ",", "ccc", "d"];
        for (var round = 0; round < 2000; round++)
        {
            string Line() => "the same long beginning " + string.Concat(Enumerable.Range(0, random.Next(0, 12)).Select(_ => words[random.Next(words.Length)]));
            string before = Line(), after = Line();
            foreach (var row in StilTextDiff.Compare(before, after))
            {
                Assert.Equal(before, string.Concat(row.Before!.Pieces.Select(p => p.Text)));
                Assert.Equal(after, string.Concat(row.After!.Pieces.Select(p => p.Text)));
                Assert.Equal(
                    string.Concat(row.Before.Pieces.Where(p => !p.Changed).Select(p => p.Text)),
                    string.Concat(row.After.Pieces.Where(p => !p.Changed).Select(p => p.Text)));
            }
        }
    }

    [Fact]
    public void LinesWithLittleInCommonAreNotComparedWordByWord() =>
        Assert.Equal(["~ Bring warm clothes | Lunch is at noon"], Show("Bring warm clothes", "Lunch is at noon"));

    [Fact]
    public void AnAddedLineIsNotTakenForAChangeOfTheOneBelow() =>
        Assert.Equal(
            ["= first", "+ a whole new line", "~ price: [10] euro | price: [12] euro", "= last"],
            Show("first\nprice: 10 euro\nlast", "first\na whole new line\nprice: 12 euro\nlast"));

    [Fact]
    public void LinesAreNumberedOnEachSide()
    {
        var rows = StilTextDiff.Compare("a\nb\nc", "a\nc\nd");

        Assert.Equal([(1, 1), (2, null), (3, 2), (null, 3)], rows.Select(r => (r.Before?.Number, r.After?.Number)));
    }

    [Theory]
    [InlineData("a\r\nb\r\n", "a\nb")]
    [InlineData(null, "")]
    [InlineData("same", "same")]
    public void LineEndingsAreNotAChange(string? before, string? after) =>
        Assert.All(StilTextDiff.Compare(before, after), row => Assert.Equal(StilDiffKind.Same, row.Kind));

    [Theory]
    [InlineData(null, "a\nb", "+ a,+ b")]
    [InlineData("a\nb", "", "- a,- b")]
    [InlineData("a\n\nb", "a\nb", "= a,- ,= b")]
    [InlineData("👍 ok then", "👎 ok then", "~ [👍] ok then | [👎] ok then")]
    public void EdgesAreHandled(string? before, string? after, string expected) =>
        Assert.Equal(expected.Split(','), Show(before, after));

    [Fact]
    public void UnchangedLinesFarFromAChangeAreFolded()
    {
        var before = string.Join('\n', Enumerable.Range(1, 40));
        var after = before.Replace("\n20\n", "\ntwenty\n");
        var rows = StilTextDiff.Compare(before, after);

        var sections = StilTextDiff.Fold(rows, 3);
        Assert.Equal([(true, 16), (false, 7), (true, 17)], sections.Select(s => (s.Folded, s.Rows.Count)));

        // Never a fold of a single line, and nothing lost.
        Assert.Equal([false], StilTextDiff.Fold(rows, 18).Select(s => s.Folded).Take(1));
        Assert.All(new int?[] { null, 0, 1, 3, 18, 100 }, context => Assert.Equal(rows, StilTextDiff.Fold(rows, context).SelectMany(s => s.Rows)));
        Assert.DoesNotContain(StilTextDiff.Fold(rows, 18), s => s.Folded && s.Rows.Count < 2);
    }
}
