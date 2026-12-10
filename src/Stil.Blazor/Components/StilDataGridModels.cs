namespace Stil.Blazor.Components;

/// <summary>The sort order of a data grid column.</summary>
public enum StilSortDirection
{
    None,
    Ascending,
    Descending
}

/// <summary>How rows in a data grid can be selected.</summary>
public enum StilSelectionMode
{
    None,

    /// <summary>Clicking a row (or Enter on it) selects it. Bind SelectedItem.</summary>
    Single,

    /// <summary>A checkbox column, with a checkbox in the header for the current page. Bind SelectedItems.</summary>
    Multiple
}

/// <summary>
/// What a data grid asks an ItemsProvider for: a range of rows with the current sorting, filters
/// and grouping. For an IQueryable source (for example an EF Core DbSet), apply them with
/// <see cref="ApplyFiltersAndSorting"/> and <see cref="ApplyPaging"/>.
/// </summary>
public sealed class StilDataGridRequest<TItem>
{
    private readonly Func<IQueryable<TItem>, IQueryable<TItem>> _apply;
    private readonly Func<IQueryable<TItem>, IReadOnlyDictionary<string, object?>> _aggregate;
    private readonly Func<IQueryable<TItem>, IReadOnlyList<StilDataGridGroup>> _group;
    private readonly bool _includeGroups;

    internal StilDataGridRequest(
        int startIndex,
        int? count,
        string? sortBy,
        StilSortDirection sortDirection,
        IReadOnlyDictionary<string, string> filters,
        Func<IQueryable<TItem>, IQueryable<TItem>> apply,
        CancellationToken cancellationToken,
        IReadOnlyList<string>? aggregates = null,
        Func<IQueryable<TItem>, IReadOnlyDictionary<string, object?>>? aggregate = null,
        IReadOnlyList<string>? groupBy = null,
        Func<IQueryable<TItem>, IReadOnlyList<StilDataGridGroup>>? group = null,
        bool includeGroups = false,
        StilFilter? filter = null,
        IReadOnlyList<StilSort>? sorts = null)
    {
        StartIndex = startIndex;
        Count = count;
        SortBy = sortBy;
        SortDirection = sortDirection;
        Filters = filters;
        _apply = apply;
        CancellationToken = cancellationToken;
        Aggregates = aggregates ?? [];
        _aggregate = aggregate ?? (_ => new Dictionary<string, object?>());
        GroupBy = groupBy ?? [];
        _group = group ?? (_ => []);
        _includeGroups = includeGroups;
        Filter = filter;
        Sorts = sorts ?? (sortBy is null || sortDirection == StilSortDirection.None ? [] : [new StilSort(sortBy, sortDirection)]);
    }

    /// <summary>The index of the first row to return.</summary>
    public int StartIndex { get; }

    /// <summary>The number of rows to return, or null for all remaining rows.</summary>
    public int? Count { get; }

    /// <summary>The Key of the sorted column (the first of Sorts), or null when the grid is not sorted.</summary>
    public string? SortBy { get; }

    public StilSortDirection SortDirection { get; }

    /// <summary>
    /// Every step of the sort, the first step first: SortBy and SortDirection are the first.
    /// ApplyFiltersAndSorting applies them all.
    /// </summary>
    public IReadOnlyList<StilSort> Sorts { get; }

    /// <summary>
    /// The grid's filter of rules and groups (StilDataGrid.Filter), or null when it has none.
    /// ApplyFiltersAndSorting applies it with the column filters.
    /// </summary>
    public StilFilter? Filter { get; }

    /// <summary>The filter text per column Key, for columns that have a filter.</summary>
    public IReadOnlyDictionary<string, string> Filters { get; }

    /// <summary>
    /// The Keys of the columns that show a total (Aggregate). Return their values in
    /// StilDataGridResult.Aggregates, for example with <see cref="ComputeAggregates"/>. Empty when
    /// the grid only needs rows, as during an export.
    /// </summary>
    public IReadOnlyList<string> Aggregates { get; }

    /// <summary>
    /// The Keys of the columns the rows are grouped by, outermost first. ApplyFiltersAndSorting
    /// sorts by them first, so each group's rows come together.
    /// </summary>
    public IReadOnlyList<string> GroupBy { get; }

    /// <summary>Cancelled when the grid asks again before this request has finished.</summary>
    public CancellationToken CancellationToken { get; }

    /// <summary>Applies the grid's filters and sorting to a query, using the columns' Property expressions.</summary>
    public IQueryable<TItem> ApplyFiltersAndSorting(IQueryable<TItem> query) => _apply(query);

    /// <summary>
    /// Computes the columns' totals (Sum, Average, Count, Min, Max) on a filtered query, using the
    /// columns' Property expressions, so EF Core runs them in the database. Pass the query after
    /// ApplyFiltersAndSorting and before paging.
    /// </summary>
    public IReadOnlyDictionary<string, object?> ComputeAggregates(IQueryable<TItem> query) =>
        Aggregates.Count == 0 ? new Dictionary<string, object?>() : _aggregate(query);

    /// <summary>
    /// Computes the groups (StilDataGridResult.Groups) on a filtered query: each group's values,
    /// row count and totals, using the columns' Property expressions, so EF Core runs them in the
    /// database (a few queries per group). Pass the query after ApplyFiltersAndSorting and before
    /// paging. Empty when the rows are not grouped, or when the grid only needs rows.
    /// </summary>
    public IReadOnlyList<StilDataGridGroup> ComputeGroups(IQueryable<TItem> query) =>
        GroupBy.Count == 0 || !_includeGroups ? [] : _group(query);

    /// <summary>Applies StartIndex and Count (Skip and Take).</summary>
    public IQueryable<TItem> ApplyPaging(IQueryable<TItem> query)
    {
        query = query.Skip(StartIndex);
        return Count is { } count ? query.Take(count) : query;
    }
}

/// <summary>
/// The rows for one data grid request, the total number of rows after filtering, the totals of
/// the columns with an Aggregate (by column Key), and, when the rows are grouped, the groups.
/// </summary>
public sealed record StilDataGridResult<TItem>(
    IReadOnlyList<TItem> Items,
    int TotalCount,
    IReadOnlyDictionary<string, object?>? Aggregates = null,
    IReadOnlyList<StilDataGridGroup>? Groups = null);

/// <summary>
/// One group of a grouped data grid. Path holds the group's values, from the outermost grouped
/// column to this group's, so its level is Path.Count - 1. A grid's groups are listed depth first
/// (each group before its subgroups) in the order of the rows, with the number of rows in the
/// group and its totals by column Key.
/// </summary>
public sealed record StilDataGridGroup(IReadOnlyList<object?> Path, int Count, IReadOnlyDictionary<string, object?>? Aggregates = null);

/// <summary>How a data grid column is totalled in the footer row.</summary>
public enum StilAggregate
{
    None,
    Sum,
    Average,
    Count,
    Min,
    Max
}

/// <summary>How the rows of a data grid are edited in place.</summary>
public enum StilDataGridEditMode
{
    None,

    /// <summary>A whole row at a time: an edit button (StilDataGridEditColumn), a double click, Enter or F2, with Save and Cancel.</summary>
    Row,

    /// <summary>One cell at a time: click a cell to edit it; leaving it or Enter saves, Escape cancels.</summary>
    Cell
}

/// <summary>
/// The row being saved or cancelled: the item (edited in place), whether it is new (AddRowAsync),
/// and in cell editing the Key of the edited column.
/// </summary>
public sealed record StilDataGridEditArgs<TItem>(TItem Item, bool IsNew, string? ColumnKey = null);

/// <summary>Where a data grid column is frozen, so it stays in view while the grid scrolls sideways.</summary>
public enum StilFrozen
{
    None,
    Start,
    End
}

/// <summary>
/// A data grid's column layout as the user left it: the order of the columns (by Key), their widths
/// (CSS lengths), the hidden columns, the sort and the filter. Save it (it serializes to JSON) and
/// give it back with @bind-Layout to restore it.
/// </summary>
public sealed record StilDataGridLayout(
    IReadOnlyList<string> Order,
    IReadOnlyDictionary<string, string> Widths,
    IReadOnlyList<string> Hidden,
    string? SortBy = null,
    StilSortDirection SortDirection = StilSortDirection.None)
{
    /// <summary>
    /// Every step of the sort; SortBy and SortDirection are the first. Null in a layout saved
    /// before there were several steps, which then restores SortBy alone.
    /// </summary>
    public IReadOnlyList<StilSort>? Sorts { get; init; }

    /// <summary>The filter of rules and groups (StilDataGrid.Filter), or null to leave the grid's filter as it is.</summary>
    public StilFilter? Filter { get; init; }
}
