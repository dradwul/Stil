namespace Stil.Blazor.Diff;

/// <summary>
/// The shortest list of changes between two sequences: Myers' algorithm ("An O(ND) Difference Algorithm
/// and Its Variations", 1986) in its variant with linear memory, which looks for the middle of the
/// path from both ends and then does each half.
/// </summary>
internal static class StilDiffAlgorithm
{
    // How far one search goes before it settles for the best point so far. The result is then still
    // right, but may not be the shortest. It keeps the time in hand for long, very different texts.
    private const int DefaultMaxCost = 1000;

    private const int Unreached = int.MinValue / 2;

    /// <summary>
    /// Which items were removed from <paramref name="before"/> and added in <paramref name="after"/>.
    /// The others are equal, in the same order on both sides.
    /// </summary>
    public static (bool[] Removed, bool[] Added) Compare<T>(IReadOnlyList<T> before, IReadOnlyList<T> after, int maxCost = DefaultMaxCost)
        where T : notnull
    {
        var removed = new bool[before.Count];
        var added = new bool[after.Count];

        // Numbers compare faster than text. An item that the other side does not have can only be a
        // change, so it is left out of the search.
        var ids = new Dictionary<T, int>();
        var inAfter = new HashSet<int>();
        var afterIds = new int[after.Count];
        for (var i = 0; i < after.Count; i++)
        {
            ids.TryAdd(after[i], ids.Count);
            inAfter.Add(afterIds[i] = ids[after[i]]);
        }

        var inBefore = new HashSet<int>();
        var beforeIds = new int[before.Count];
        for (var i = 0; i < before.Count; i++)
        {
            ids.TryAdd(before[i], ids.Count);
            inBefore.Add(beforeIds[i] = ids[before[i]]);
        }

        var a = Keep(beforeIds, inAfter, removed);
        var b = Keep(afterIds, inBefore, added);
        var size = ((a.Ids.Length + b.Ids.Length + 1) / 2) + 2;
        var search = new Search(a, b, removed, added, new int[(2 * size) + 1], new int[(2 * size) + 1], size, Math.Max(1, maxCost));
        search.Run(0, a.Ids.Length, 0, b.Ids.Length);
        return (removed, added);
    }

    private static Side Keep(int[] ids, HashSet<int> other, bool[] changed)
    {
        var kept = new List<int>(ids.Length);
        for (var i = 0; i < ids.Length; i++)
        {
            if (other.Contains(ids[i]))
            {
                kept.Add(i);
            }
            else
            {
                changed[i] = true;
            }
        }

        return new Side([.. kept.Select(i => ids[i])], [.. kept]);
    }

    // The items to search, and the place of each in the whole sequence.
    private readonly record struct Side(int[] Ids, int[] Places);

    private sealed class Search(Side a, Side b, bool[] removed, bool[] added, int[] forward, int[] backward, int zero, int maxCost)
    {
        public void Run(int aStart, int aEnd, int bStart, int bEnd)
        {
            while (true)
            {
                while (aStart < aEnd && bStart < bEnd && a.Ids[aStart] == b.Ids[bStart])
                {
                    aStart++;
                    bStart++;
                }

                while (aStart < aEnd && bStart < bEnd && a.Ids[aEnd - 1] == b.Ids[bEnd - 1])
                {
                    aEnd--;
                    bEnd--;
                }

                if (aStart == aEnd || bStart == bEnd)
                {
                    for (; aStart < aEnd; aStart++)
                    {
                        removed[a.Places[aStart]] = true;
                    }

                    for (; bStart < bEnd; bStart++)
                    {
                        added[b.Places[bStart]] = true;
                    }

                    return;
                }

                var (x, y) = Split(a.Ids.AsSpan(aStart, aEnd - aStart), b.Ids.AsSpan(bStart, bEnd - bStart));
                Run(aStart, aStart + x, bStart, bStart + y);
                aStart += x;
                bStart += y;
            }
        }

        // A point on a shortest path, about half way. forward[k] is how far (in a) a path with so many
        // changes gets on the diagonal k = x - y; backward is the same from the other end.
        private (int X, int Y) Split(ReadOnlySpan<int> a, ReadOnlySpan<int> b)
        {
            int n = a.Length, m = b.Length, delta = n - m;
            var odd = (delta & 1) != 0;
            for (var cost = 0; ; cost++)
            {
                forward[zero - cost - 1] = forward[zero + cost + 1] = backward[zero - cost - 1] = backward[zero + cost + 1] = Unreached;
                if (cost == 0)
                {
                    forward[zero + 1] = backward[zero + 1] = 0;
                }

                for (var k = -cost; k <= cost; k += 2)
                {
                    var x = Step(forward, k);
                    if (x < 0 || x > n || x - k > m)
                    {
                        forward[zero + k] = Unreached;
                        continue;
                    }

                    while (x < n && x - k < m && a[x] == b[x - k])
                    {
                        x++;
                    }

                    forward[zero + k] = x;
                    if (odd && Math.Abs(delta - k) < cost && backward[zero + delta - k] is >= 0 and var met && x + met >= n)
                    {
                        return (x, x - k);
                    }
                }

                for (var k = -cost; k <= cost; k += 2)
                {
                    var x = Step(backward, k);
                    if (x < 0 || x > n || x - k > m)
                    {
                        backward[zero + k] = Unreached;
                        continue;
                    }

                    while (x < n && x - k < m && a[n - x - 1] == b[m - x + k - 1])
                    {
                        x++;
                    }

                    backward[zero + k] = x;
                    if (!odd && Math.Abs(delta - k) <= cost && forward[zero + delta - k] is >= 0 and var met && x + met >= n)
                    {
                        return (n - x, m - x + k);
                    }
                }

                if (cost >= maxCost)
                {
                    return Furthest(cost);
                }
            }
        }

        // One change further: down from the diagonal above (an added item), or right from the one below (a removed one).
        private int Step(int[] reach, int k) => Math.Max(reach[zero + k - 1] + 1, reach[zero + k + 1]);

        private (int X, int Y) Furthest(int cost)
        {
            var best = (X: 0, Y: 0);
            for (var k = -cost; k <= cost; k += 2)
            {
                var x = forward[zero + k];
                if (x >= 0 && (2 * x) - k > best.X + best.Y)
                {
                    best = (x, x - k);
                }
            }

            return best;
        }
    }
}
