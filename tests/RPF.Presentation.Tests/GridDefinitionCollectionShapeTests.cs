// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Checks the declaration, editing, enumeration and layout effects of the grid definition collections against WPF.</summary>
public sealed class GridDefinitionCollectionShapeTests
{
    /// <summary>The available layout extent.</summary>
    private const double Extent = 300;

    /// <summary>The width of a fixed track.</summary>
    private const double FixedWidth = 40;

    /// <summary>The width of a replacement fixed track.</summary>
    private const double ReplacementWidth = 70;

    /// <summary>The number of definitions the editing tests start with.</summary>
    private const int StartCount = 5;

    /// <summary>The number of definitions left after a range of two is removed.</summary>
    private const int CountAfterRange = 3;

    /// <summary>The index of the third definition.</summary>
    private const int Third = 2;

    /// <summary>The index of the fourth definition.</summary>
    private const int Fourth = 3;

    /// <summary>The WPF message of an enumerator that has not started.</summary>
    private const string NotStarted = "Enumeration has not started. Call MoveNext.";

    /// <summary>The WPF message of an enumerator past the end.</summary>
    private const string ReachedEnd = "Enumeration already finished.";

    /// <summary>The WPF message of an enumerator whose collection changed.</summary>
    private const string VersionChanged = "Collection was modified; enumeration operation may not execute.";

    /// <summary>The WPF message of a disposed enumerator.</summary>
    private const string Disposed = "Collection was disposed, enumerator operations are not valid.";

    /// <summary>The public instance members WPF 11 declares on the collections, by name and signature text.</summary>
    private static readonly string[] DeclaredPublicMembers =
    [
        "Add(T)", "Clear()", "Contains(T)", "CopyTo(T[],Int32)", "IndexOf(T)", "Insert(Int32,T)", "Remove(T)",
        "RemoveAt(Int32)", "RemoveRange(Int32,Int32)", "get_Count()", "get_IsReadOnly()", "get_IsSynchronized()",
        "get_Item(Int32)", "set_Item(Int32,T)", "get_SyncRoot()",
    ];

    /// <summary>A definition collection seen as a list of objects, with the members the list interface lacks.</summary>
    private interface IDefinitionList : IList<object>
    {
        /// <summary>Gets the collection through its non-generic list interface.</summary>
        IList NonGeneric { get; }

        /// <summary>Removes a range of definitions.</summary>
        /// <param name="index">The first index.</param>
        /// <param name="count">The number to remove.</param>
        void RemoveRange(int index, int count);

        /// <summary>Copies the definitions to a typed array through the public typed copy method.</summary>
        /// <param name="array">The typed array.</param>
        /// <param name="index">The first array index.</param>
        void CopyToTyped(Array array, int index);
    }

    /// <summary>The collections derive from object, are sealed and implement only the WPF interfaces.</summary>
    /// <param name="columns">Whether to check the column collection rather than the row collection.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeclarationMatchesWpf(bool columns)
    {
        var (collection, definition) = Types(columns);
        Type[] expected =
        [
            typeof(IList<>).MakeGenericType(definition), typeof(ICollection<>).MakeGenericType(definition),
            typeof(IEnumerable<>).MakeGenericType(definition), typeof(IEnumerable), typeof(IList), typeof(ICollection),
        ];
        var interfaces = collection.GetInterfaces();

        await Assert.That(collection.BaseType).IsEqualTo(typeof(object));
        await Assert.That(collection.IsSealed).IsTrue();
        await Assert.That(interfaces.Length).IsEqualTo(expected.Length);
        foreach (var type in expected)
        {
            await Assert.That(Array.IndexOf(interfaces, type)).IsGreaterThanOrEqualTo(0);
        }

        await Assert.That(collection.GetConstructors().Length).IsEqualTo(0);
    }

    /// <summary>The public instance members are those WPF declares; the enumerators and the non-generic members are explicit.</summary>
    /// <param name="columns">Whether to check the column collection rather than the row collection.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeclaredMembersMatchWpf(bool columns)
    {
        var (collection, definition) = Types(columns);
        var methods = collection.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var signatures = new List<string>(methods.Length);
        foreach (var method in methods)
        {
            signatures.Add(Signature(method, definition));
        }

        signatures.Sort(StringComparer.Ordinal);
        var expected = new List<string>(DeclaredPublicMembers);
        expected.Sort(StringComparer.Ordinal);
        await Assert.That(string.Join(";", signatures)).IsEqualTo(string.Join(";", expected));

        var map = collection.GetInterfaceMap(typeof(IEnumerable<>).MakeGenericType(definition));
        await Assert.That(map.TargetMethods[0].IsPrivate).IsTrue();
        var listMap = collection.GetInterfaceMap(typeof(IList));
        foreach (var target in listMap.TargetMethods)
        {
            var expectedPublic = target.Name is nameof(IList.RemoveAt) or nameof(IList.Clear) or "get_IsReadOnly";
            await Assert.That(target.IsPublic).IsEqualTo(expectedPublic);
        }
    }

    /// <summary>Inserting, removing a range and replacing keep the order, the indexes and the parents current.</summary>
    /// <param name="columns">Whether to edit columns rather than rows.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EditingKeepsOrderIndexesAndParents(bool columns)
    {
        var grid = new Grid();
        var list = Select(grid, columns);
        var items = Fill(list, columns, StartCount);
        var inserted = Create(columns);
        list.Insert(1, inserted);

        await Assert.That(list.IndexOf(inserted)).IsEqualTo(1);
        await Assert.That(list.IndexOf(items[1])).IsEqualTo(Third);
        await Assert.That(((FrameworkContentElement)inserted).Parent).IsSameReferenceAs(grid);

        list.RemoveRange(Third, Third);

        await Assert.That(list.Count).IsEqualTo(StartCount + 1 - Third);
        await Assert.That(list[Third]).IsSameReferenceAs(items[Fourth]);
        await Assert.That(list.IndexOf(items[Fourth])).IsEqualTo(Third);
        await Assert.That(list.Contains(items[1])).IsFalse();
        await Assert.That(list.IndexOf(items[1])).IsEqualTo(-1);
        await Assert.That(((FrameworkContentElement)items[1]).Parent).IsNull();
        await Assert.That(((FrameworkContentElement)items[Third]).Parent).IsNull();

        var replacement = Create(columns);
        var previous = list[0];
        list[0] = replacement;

        await Assert.That(((FrameworkContentElement)previous).Parent).IsNull();
        await Assert.That(((FrameworkContentElement)replacement).Parent).IsSameReferenceAs(grid);
        await Assert.That(list.IndexOf(replacement)).IsEqualTo(0);
        await Assert.That(list.IndexOf(previous)).IsEqualTo(-1);

        var copy = new object[list.Count];
        list.NonGeneric.CopyTo(copy, 0);
        await Assert.That(copy[0]).IsSameReferenceAs(replacement);
        await Assert.That(copy[^1]).IsSameReferenceAs(items[^1]);

        list.Clear();
        await Assert.That(list.Count).IsEqualTo(0);
        await Assert.That(((FrameworkContentElement)replacement).Parent).IsNull();
        await Assert.That(((FrameworkContentElement)items[^1]).Parent).IsNull();
    }

    /// <summary>A definition of another grid is neither contained nor found, and the non-generic lookups do not throw.</summary>
    /// <param name="columns">Whether to check columns rather than rows.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LookupsIgnoreDefinitionsOfOtherGrids(bool columns)
    {
        var list = Select(new(), columns);
        var other = Select(new(), columns);
        _ = Fill(list, columns, 1);
        var foreign = Fill(other, columns, 1)[0];
        var nonGeneric = list.NonGeneric;

        await Assert.That(list.Contains(foreign)).IsFalse();
        await Assert.That(list.IndexOf(foreign)).IsEqualTo(-1);
        await Assert.That(list.Remove(foreign)).IsFalse();
        await Assert.That(nonGeneric.Contains(new())).IsFalse();
        await Assert.That(nonGeneric.Contains(null)).IsFalse();
        await Assert.That(nonGeneric.IndexOf(new())).IsEqualTo(-1);
        await Assert.That(nonGeneric.IndexOf(null)).IsEqualTo(-1);
        await Assert.That(other.Count).IsEqualTo(1);
    }

    /// <summary>A range of no definitions changes nothing but still counts as a change of the collection, as in WPF.</summary>
    /// <param name="columns">Whether to edit columns rather than rows.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptyRangeRemovalIsAChange(bool columns)
    {
        var grid = new Grid();
        var list = Select(grid, columns);
        _ = Fill(list, columns, Third);
        var enumerator = list.NonGeneric.GetEnumerator();
        _ = enumerator.MoveNext();
        list.RemoveRange(1, 0);
        var failure = Capture(() => enumerator.MoveNext());

        await Assert.That(list.Count).IsEqualTo(Third);
        await Assert.That(failure?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(failure?.Message).IsEqualTo(VersionChanged);
    }

    /// <summary>The enumerator reports WPF's errors before the start and past the end, also after a reset.</summary>
    /// <param name="columns">Whether to enumerate columns rather than rows.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EnumeratorBoundsMatchWpf(bool columns)
    {
        var list = Select(new(), columns);
        var items = Fill(list, columns, Third);
        var enumerator = list.NonGeneric.GetEnumerator();
        var beforeStart = Capture(() => _ = enumerator.Current);
        var firstMoved = enumerator.MoveNext();
        var first = enumerator.Current;
        var secondMoved = enumerator.MoveNext();
        var second = enumerator.Current;
        var pastEnd = enumerator.MoveNext();
        var afterEnd = Capture(() => _ = enumerator.Current);
        enumerator.Reset();
        var resetCurrent = Capture(() => _ = enumerator.Current);

        await Assert.That(beforeStart?.Message).IsEqualTo(NotStarted);
        await Assert.That(firstMoved).IsTrue();
        await Assert.That(first).IsSameReferenceAs(items[0]);
        await Assert.That(secondMoved).IsTrue();
        await Assert.That(second).IsSameReferenceAs(items[1]);
        await Assert.That(pastEnd).IsFalse();
        await Assert.That(afterEnd?.Message).IsEqualTo(ReachedEnd);
        await Assert.That(resetCurrent?.Message).IsEqualTo(NotStarted);
    }

    /// <summary>The enumerator fails as WPF's does after the collection changes and after disposal.</summary>
    /// <param name="columns">Whether to enumerate columns rather than rows.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EnumeratorInvalidationMatchesWpf(bool columns)
    {
        var list = Select(new(), columns);
        _ = Fill(list, columns, Third);
        var enumerator = list.NonGeneric.GetEnumerator();
        _ = enumerator.MoveNext();
        list.Add(Create(columns));
        var changed = Capture(() => enumerator.MoveNext());
        var reset = Capture(enumerator.Reset);
        var disposable = list.GetEnumerator();
        disposable.Dispose();
        var disposed = Capture(() => disposable.MoveNext());

        await Assert.That(changed?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(changed?.Message).IsEqualTo(VersionChanged);
        await Assert.That(reset?.Message).IsEqualTo(VersionChanged);
        await Assert.That(disposed?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(disposed?.Message).IsEqualTo(Disposed);
    }

    /// <summary>Removing during a foreach fails on the next step, as WPF's version check does.</summary>
    /// <param name="columns">Whether to enumerate columns rather than rows.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ModificationDuringForeachFails(bool columns)
    {
        var list = Select(new(), columns);
        _ = Fill(list, columns, Third);
        var failure = Capture(() =>
        {
            foreach (var unused in list.NonGeneric)
            {
                list.RemoveAt(list.Count - 1);
            }
        });

        await Assert.That(failure?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(failure?.Message).IsEqualTo(VersionChanged);
    }

    /// <summary>The copy methods report WPF's argument errors.</summary>
    /// <param name="columns">Whether to copy columns rather than rows.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CopyErrorsMatchWpf(bool columns)
    {
        var list = Select(new(), columns);
        _ = Fill(list, columns, Third);
        var nonGeneric = list.NonGeneric;
        var shortArray = columns ? (Array)new ColumnDefinition[1] : new RowDefinition[1];
        var negative = Capture(() => nonGeneric.CopyTo(new object[Third], -1));
        var tooShort = Capture(() => nonGeneric.CopyTo(shortArray, 0));
        var rank = Capture(() => nonGeneric.CopyTo(Array.CreateInstance(typeof(object), Third, Third), 0));
        var typedNull = Capture(() => list.CopyToTyped(null!, 0));
        var typedShort = Capture(() => list.CopyToTyped(shortArray, 0));

        await Assert.That(negative?.GetType()).IsEqualTo(typeof(ArgumentOutOfRangeException));
        await Assert.That((negative as ArgumentException)?.ParamName).IsEqualTo("'index' is less than the array's lower bound.");
        await Assert.That(tooShort?.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(tooShort?.Message).IsEqualTo("'array' destination not long enough.");
        await Assert.That(rank?.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(rank?.Message).IsEqualTo("'{0}' destination is multidimensional. Expected array of rank 1.");
        await Assert.That(typedNull?.GetType()).IsEqualTo(typeof(ArgumentNullException));
        await Assert.That(typedShort?.Message).IsEqualTo("'array' destination not long enough.");
    }

    /// <summary>Adding, replacing and removing a definition lays the grid out again.</summary>
    /// <param name="columns">Whether to edit columns rather than rows.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EditsLayTheGridOutAgain(bool columns)
    {
        var grid = new Grid();
        var list = Select(grid, columns);
        var child = new Border();
        _ = grid.Children.Add(child);
        Layout(grid);
        var single = TrackExtent(child, columns);

        list.Add(CreateFixed(columns, FixedWidth));
        list.Add(Create(columns));
        var invalidAfterAdd = !grid.IsMeasureValid;
        Layout(grid);
        var afterAdd = TrackExtent(child, columns);

        list[0] = CreateFixed(columns, ReplacementWidth);
        var invalidAfterReplace = !grid.IsMeasureValid;
        Layout(grid);
        var afterReplace = TrackExtent(child, columns);

        list.RemoveAt(0);
        var invalidAfterRemove = !grid.IsMeasureValid;
        Layout(grid);
        var afterRemove = TrackExtent(child, columns);

        await Assert.That(single).IsEqualTo(Extent);
        await Assert.That(invalidAfterAdd).IsTrue();
        await Assert.That(afterAdd).IsEqualTo(FixedWidth);
        await Assert.That(invalidAfterReplace).IsTrue();
        await Assert.That(afterReplace).IsEqualTo(ReplacementWidth);
        await Assert.That(invalidAfterRemove).IsTrue();
        await Assert.That(afterRemove).IsEqualTo(Extent);
    }

    /// <summary>Markup adds definitions to the collections through the collection interfaces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkupLoadsDefinitions()
    {
        const string Markup = "<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>"
            + "<Grid.ColumnDefinitions><ColumnDefinition Width='40'/><ColumnDefinition/></Grid.ColumnDefinitions>"
            + "<Grid.RowDefinitions><RowDefinition Height='Auto'/><RowDefinition/><RowDefinition/></Grid.RowDefinitions>"
            + "</Grid>";
        var grid = (Grid)System.Windows.Markup.XamlReader.Parse(Markup);
        var width = new GridLength(FixedWidth);

        await Assert.That(grid.ColumnDefinitions.Count).IsEqualTo(Third);
        await Assert.That(grid.ColumnDefinitions[0].Width).IsEqualTo(width);
        await Assert.That(grid.ColumnDefinitions[1].Parent).IsSameReferenceAs(grid);
        await Assert.That(grid.RowDefinitions.Count).IsEqualTo(CountAfterRange);
        await Assert.That(grid.RowDefinitions[0].Height).IsEqualTo(GridLength.Auto);
    }

    /// <summary>Gets the collection and definition types.</summary>
    /// <param name="columns">Whether to use columns.</param>
    /// <returns>The types.</returns>
    private static (Type Collection, Type Definition) Types(bool columns) => columns
        ? (typeof(ColumnDefinitionCollection), typeof(ColumnDefinition))
        : (typeof(RowDefinitionCollection), typeof(RowDefinition));

    /// <summary>Formats a method signature with the definition type written as T.</summary>
    /// <param name="method">The method.</param>
    /// <param name="definition">The definition type.</param>
    /// <returns>The signature text.</returns>
    private static string Signature(MethodInfo method, Type definition)
    {
        var parameters = method.GetParameters();
        var names = new string[parameters.Length];
        for (var index = 0; index < parameters.Length; index++)
        {
            var type = parameters[index].ParameterType;
            names[index] = type.Name;
            if (type == definition)
            {
                names[index] = "T";
            }
            else if (type == definition.MakeArrayType())
            {
                names[index] = "T[]";
            }
        }

        return $"{method.Name}({string.Join(",", names)})";
    }

    /// <summary>Selects a definition collection of a grid as a list of objects.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="columns">Whether to select the columns.</param>
    /// <returns>The collection.</returns>
    private static IDefinitionList Select(Grid grid, bool columns) => columns
        ? new ListView<ColumnDefinition>(grid.ColumnDefinitions)
        : new ListView<RowDefinition>(grid.RowDefinitions);

    /// <summary>Creates a definition.</summary>
    /// <param name="columns">Whether to create a column.</param>
    /// <returns>The definition.</returns>
    private static object Create(bool columns) => columns ? new ColumnDefinition() : new RowDefinition();

    /// <summary>Creates a fixed definition.</summary>
    /// <param name="columns">Whether to create a column.</param>
    /// <param name="size">The fixed size.</param>
    /// <returns>The definition.</returns>
    private static object CreateFixed(bool columns, double size) => columns
        ? new ColumnDefinition { Width = new(size) }
        : new RowDefinition { Height = new(size) };

    /// <summary>Adds new definitions to a collection.</summary>
    /// <param name="list">The collection.</param>
    /// <param name="columns">Whether to add columns.</param>
    /// <param name="count">The number to add.</param>
    /// <returns>The added definitions.</returns>
    private static object[] Fill(IDefinitionList list, bool columns, int count)
    {
        var items = new object[count];
        for (var index = 0; index < count; index++)
        {
            items[index] = Create(columns);
            list.Add(items[index]);
        }

        return items;
    }

    /// <summary>Measures and arranges a grid in the test extent.</summary>
    /// <param name="grid">The grid.</param>
    private static void Layout(Grid grid)
    {
        grid.Measure(new(Extent, Extent));
        grid.Arrange(new(0, 0, Extent, Extent));
    }

    /// <summary>Gets the arranged extent of a child along the edited axis.</summary>
    /// <param name="child">The child.</param>
    /// <param name="columns">Whether to read the width.</param>
    /// <returns>The extent.</returns>
    private static double TrackExtent(FrameworkElement child, bool columns) => columns ? child.ActualWidth : child.ActualHeight;

    /// <summary>Captures an exception thrown by an operation.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The exception, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Views a typed definition collection as a list of objects and forwards every call.</summary>
    /// <typeparam name="T">The definition type.</typeparam>
    /// <param name="inner">The typed collection.</param>
    private sealed class ListView<T>(IList<T> inner) : IDefinitionList
        where T : class
    {
        /// <inheritdoc/>
        public int Count => inner.Count;

        /// <inheritdoc/>
        public bool IsReadOnly => inner.IsReadOnly;

        /// <inheritdoc/>
        public IList NonGeneric => (IList)inner;

        /// <inheritdoc/>
        public object this[int index]
        {
            get => inner[index];
            set => inner[index] = (T)value;
        }

        /// <inheritdoc/>
        public void RemoveRange(int index, int count)
        {
            if ((object)inner is ColumnDefinitionCollection columns)
            {
                columns.RemoveRange(index, count);
                return;
            }

            ((RowDefinitionCollection)(object)inner).RemoveRange(index, count);
        }

        /// <inheritdoc/>
        public void CopyToTyped(Array array, int index) => inner.CopyTo((T[])array, index);

        /// <inheritdoc/>
        public void Add(object item) => inner.Add((T)item);

        /// <inheritdoc/>
        public void Clear() => inner.Clear();

        /// <inheritdoc/>
        public bool Contains(object item) => inner.Contains((T)item);

        /// <inheritdoc/>
        public void CopyTo(object[] array, int arrayIndex) => NonGeneric.CopyTo(array, arrayIndex);

        /// <inheritdoc/>
        public IEnumerator<object> GetEnumerator() => inner.GetEnumerator();

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)inner).GetEnumerator();

        /// <inheritdoc/>
        public int IndexOf(object item) => inner.IndexOf((T)item);

        /// <inheritdoc/>
        public void Insert(int index, object item) => inner.Insert(index, (T)item);

        /// <inheritdoc/>
        public bool Remove(object item) => inner.Remove((T)item);

        /// <inheritdoc/>
        public void RemoveAt(int index) => inner.RemoveAt(index);
    }
}
