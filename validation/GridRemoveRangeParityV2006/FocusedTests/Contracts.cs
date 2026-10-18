using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

public sealed class Contracts
{
    private static void Require(bool condition)
    {
        if (!condition) throw new Exception("Grid definition range contract failed.");
    }

    private static TException Throws<TException>(Action action) where TException : Exception
    {
        try { action(); }
        catch (TException exception) when (exception.GetType() == typeof(TException)) { return exception; }
        throw new Exception("Expected exact exception " + typeof(TException));
    }

    [Test]
    public void Rows()
    {
        var grid = new Grid();
        var other = new Grid();
        Check(grid, grid.RowDefinitions, other.RowDefinitions, grid.RowDefinitions.RemoveRange, () => new RowDefinition(), item => item.Height = new GridLength(23));
    }

    [Test]
    public void Columns()
    {
        var grid = new Grid();
        var other = new Grid();
        Check(grid, grid.ColumnDefinitions, other.ColumnDefinitions, grid.ColumnDefinitions.RemoveRange, () => new ColumnDefinition(), item => item.Width = new GridLength(23));
    }

    private static void Check<T>(Grid grid, Collection<T> items, Collection<T> other, Action<int, int> removeRange, Func<T> create, Action<T> mutate) where T : DefinitionBase
    {
        // Index is validated before count, including the empty and end-index cases.
        Require(Throws<ArgumentOutOfRangeException>(() => removeRange(0, 0)).ParamName == "Index is out of collection's boundary.");
        var original = Enumerable.Range(0, 5).Select(_ => create()).ToArray();
        foreach (var item in original) items.Add(item);
        grid.Measure(new Size(100, 100));
        using var unchangedEnumerator = items.GetEnumerator();
        Require(unchangedEnumerator.MoveNext());
        foreach (var pair in new[] { (-1, -1), (-1, 0), (5, -1), (5, 0), (6, 1), (int.MaxValue, 0) })
            Require(Throws<ArgumentOutOfRangeException>(() => removeRange(pair.Item1, pair.Item2)).ParamName == "Index is out of collection's boundary.");
        Require(Throws<ArgumentOutOfRangeException>(() => removeRange(0, -1)).ParamName == "Count must be zero or positive.");
        Require(Throws<ArgumentOutOfRangeException>(() => removeRange(4, int.MinValue)).ParamName == "Count must be zero or positive.");
        foreach (var pair in new[] { (0, 6), (4, 2), (1, int.MaxValue) })
        {
            var exception = Throws<ArgumentException>(() => removeRange(pair.Item1, pair.Item2));
            Require(exception.ParamName is null && exception.Message == "Requested range is out of collection's boundary.");
        }
        Require(grid.IsMeasureValid && unchangedEnumerator.MoveNext() && items.SequenceEqual(original));
        foreach (var item in original) Require(ReferenceEquals(item.Parent, grid));

        // Both valid zero-count boundaries invalidate layout and enumerators without detaching.
        foreach (var index in new[] { 0, 4 })
        {
            grid.Measure(new Size(100, 100));
            Require(grid.IsMeasureValid);
            using var enumerator = items.GetEnumerator();
            Require(enumerator.MoveNext());
            removeRange(index, 0);
            Require(!grid.IsMeasureValid && items.SequenceEqual(original));
            Throws<InvalidOperationException>(() => enumerator.MoveNext());
            foreach (var item in original) Require(ReferenceEquals(item.Parent, grid));
        }

        grid.Measure(new Size(100, 100));
        removeRange(1, 2);
        Require(!grid.IsMeasureValid && items.SequenceEqual(new[] { original[0], original[3], original[4] }));
        foreach (var item in new[] { original[1], original[2] })
        {
            Require(item.Parent is null);
            other.Add(item);
            Require(ReferenceEquals(item.Parent, other[0].Parent));
        }
        foreach (var item in items) Require(ReferenceEquals(item.Parent, grid));
        Throws<InvalidOperationException>(() => other.Add(original[3]));
        grid.Measure(new Size(100, 100));
        mutate(original[1]); // removed definition now invalidates its new owner only
        Require(grid.IsMeasureValid);
        mutate(original[3]); // surviving definition retains original owner invalidation
        Require(!grid.IsMeasureValid);
        removeRange(2, 1); // tail
        Require(original[4].Parent is null && items.SequenceEqual(new[] { original[0], original[3] }));
        removeRange(0, 1); // first
        Require(original[0].Parent is null && ReferenceEquals(items[0], original[3]));
        removeRange(0, 1); // all remaining
        Require(items.Count == 0 && original[3].Parent is null);
        Require(Throws<ArgumentOutOfRangeException>(() => removeRange(0, 0)).ParamName == "Index is out of collection's boundary.");
        other.Clear();
        foreach (var item in original) items.Add(item);
        removeRange(0, 5); // multiple iterations, whole collection
        Require(items.Count == 0 && original.All(item => item.Parent is null));
    }
}
