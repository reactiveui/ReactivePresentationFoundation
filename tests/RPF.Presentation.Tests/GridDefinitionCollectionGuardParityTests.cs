// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Checks grid definition collection access while the owning grid performs layout.</summary>
public sealed class GridDefinitionCollectionGuardParityTests
{
    /// <summary>The available and final layout extent.</summary>
    private const double Extent = 100;

    /// <summary>The expected collection count after adding a second definition.</summary>
    private const int TwoDefinitions = 2;

    /// <summary>The WPF definition mutation parameter name.</summary>
    private const string ValueParameter = "value";

    /// <summary>The public guard properties and mutation parameter names match WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicGuardMetadataMatchesWpf()
    {
        (Type Collection, Type Definition)[] types =
        [
            (typeof(ColumnDefinitionCollection), typeof(ColumnDefinition)),
            (typeof(RowDefinitionCollection), typeof(RowDefinition)),
        ];
        const BindingFlags DeclaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        foreach (var (collection, definition) in types)
        {
            var readOnly = collection.GetProperty(nameof(ColumnDefinitionCollection.IsReadOnly), DeclaredPublic);
            var synchronized = collection.GetProperty(nameof(ColumnDefinitionCollection.IsSynchronized), DeclaredPublic);
            var syncRoot = collection.GetProperty(nameof(ColumnDefinitionCollection.SyncRoot), DeclaredPublic);
            var add = collection.GetMethod(nameof(ColumnDefinitionCollection.Add), DeclaredPublic, null, [definition], null);
            var insert = collection.GetMethod(nameof(ColumnDefinitionCollection.Insert), DeclaredPublic, null, [typeof(int), definition], null);
            var remove = collection.GetMethod(nameof(ColumnDefinitionCollection.Remove), DeclaredPublic, null, [definition], null);
            await Assert.That(readOnly!.PropertyType).IsEqualTo(typeof(bool));
            await Assert.That(readOnly.SetMethod).IsNull();
            await Assert.That(synchronized!.PropertyType).IsEqualTo(typeof(bool));
            await Assert.That(synchronized.SetMethod).IsNull();
            await Assert.That(syncRoot!.PropertyType).IsEqualTo(typeof(object));
            await Assert.That(syncRoot.SetMethod).IsNull();
            await Assert.That(add!.GetParameters()[0].Name).IsEqualTo(ValueParameter);
            await Assert.That(insert!.GetParameters()[1].Name).IsEqualTo(ValueParameter);
            await Assert.That(remove!.GetParameters()[0].Name).IsEqualTo(ValueParameter);
            await Assert.That(add.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(insert.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(remove.GetCustomAttributesData().Count).IsEqualTo(0);
        }
    }

    /// <summary>Guarded operations reject writes before validating their arguments.</summary>
    /// <param name="columns">Whether to exercise columns rather than rows.</param>
    /// <param name="arrange">Whether to exercise arrange rather than measure.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task GuardedOperationsAndFlags(bool columns, bool arrange)
    {
        var result = columns
            ? CaptureGuard(static grid => grid.ColumnDefinitions, ColumnWrites, arrange)
            : CaptureGuard(static grid => grid.RowDefinitions, RowWrites, arrange);
        await Assert.That(result.BeforeReadOnly).IsFalse();
        await Assert.That(result.BeforeFixedSize).IsFalse();
        await Assert.That(result.SyncRootIsCollection).IsTrue();
        await Assert.That(result.PublicReadOnly).IsTrue();
        await Assert.That(result.GenericReadOnly).IsTrue();
        await Assert.That(result.ListReadOnly).IsTrue();
        await Assert.That(result.ListFixedSize).IsTrue();
        await Assert.That(result.PublicIsSynchronized).IsFalse();
        await Assert.That(result.Callbacks).IsEqualTo(1);
        await Assert.That(result.Failure).IsSameReferenceAs(result.ExpectedFailure);
        var collectionName = columns ? nameof(ColumnDefinitionCollection) : nameof(RowDefinitionCollection);
        foreach (var failure in result.WriteFailures)
        {
            await Assert.That(failure?.GetType()).IsEqualTo(typeof(InvalidOperationException));
            await Assert.That(failure?.Message).IsEqualTo($"Cannot modify '{collectionName}' in read-only state.");
        }

        await Assert.That(result.NullTypedRemoveFailure?.GetType()).IsEqualTo(typeof(ArgumentNullException));
        await Assert.That((result.NullTypedRemoveFailure as ArgumentException)?.ParamName).IsEqualTo(ValueParameter);
        await Assert.That(result.AbsentTypedRemove).IsFalse();
        await Assert.That(result.AfterReadOnly).IsFalse();
        await Assert.That(result.AfterFixedSize).IsFalse();
        await Assert.That(result.AddAfterExit).IsTrue();
    }

    /// <summary>WPF permits typed and generic removal of a present definition during layout.</summary>
    /// <param name="columns">Whether to exercise columns rather than rows.</param>
    /// <param name="arrange">Whether to exercise arrange rather than measure.</param>
    /// <param name="generic">Whether to call the generic interface instead of the public method.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, false, false)]
    [Arguments(true, false, true)]
    [Arguments(true, true, false)]
    [Arguments(true, true, true)]
    public async Task TypedRemoveSucceedsDuringLayout(bool columns, bool arrange, bool generic)
    {
        var result = columns
            ? CaptureRemoval(static grid => grid.ColumnDefinitions, static (list, item) => ((ColumnDefinitionCollection)list).Remove(item), arrange, generic)
            : CaptureRemoval(static grid => grid.RowDefinitions, static (list, item) => ((RowDefinitionCollection)list).Remove(item), arrange, generic);
        await Assert.That(result.ReadOnly).IsTrue();
        await Assert.That(result.Removed).IsTrue();
        await Assert.That(result.CountAfterRemove).IsEqualTo(0);
        await Assert.That(result.Failure).IsSameReferenceAs(result.ExpectedFailure);
        await Assert.That(result.ReadOnlyAfterExit).IsFalse();
        await Assert.That(result.AddAfterExit).IsTrue();
    }

    /// <summary>Validates WPF exception diagnostics and argument precedence outside layout.</summary>
    /// <param name="columns">Whether to exercise columns rather than rows.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MutationExceptionsMatchWpf(bool columns)
    {
        var failures = columns
            ? CaptureMutationFailures(static grid => grid.ColumnDefinitions, ColumnInvalidWrites)
            : CaptureMutationFailures(static grid => grid.RowDefinitions, RowInvalidWrites);
        var collectionName = columns ? nameof(ColumnDefinitionCollection) : nameof(RowDefinitionCollection);
        var definitionName = columns ? nameof(ColumnDefinition) : nameof(RowDefinition);
        var duplicateMessage = $"'value' already belongs to another '{collectionName}'.";
        var typeMessage = $"'{collectionName}' must be type '{definitionName}'.";
        await AssertNullFailure(failures[0]);
        await AssertNullFailure(failures[1]);
        await AssertIndexFailure(failures[2]);
        await AssertNullFailure(failures[3]);
        await AssertArgumentFailure(failures[4], duplicateMessage);
        await AssertArgumentFailure(failures[5], duplicateMessage);
        await AssertIndexFailure(failures[6]);
        await AssertIndexFailure(failures[7]);
        await AssertArgumentFailure(failures[8], typeMessage);
        await AssertArgumentFailure(failures[9], typeMessage);
        await AssertIndexFailure(failures[10]);
        await AssertArgumentFailure(failures[11], typeMessage);
        await AssertNullFailure(failures[12]);
        await AssertNullFailure(failures[13]);
    }

    /// <summary>Checks a null-value exception.</summary>
    /// <param name="failure">The captured exception.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertNullFailure(Exception? failure)
    {
        await Assert.That(failure?.GetType()).IsEqualTo(typeof(ArgumentNullException));
        await Assert.That((failure as ArgumentException)?.ParamName).IsEqualTo(ValueParameter);
    }

    /// <summary>Checks WPF's index diagnostic passed as the parameter name.</summary>
    /// <param name="failure">The captured exception.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertIndexFailure(Exception? failure)
    {
        await Assert.That(failure?.GetType()).IsEqualTo(typeof(ArgumentOutOfRangeException));
        await Assert.That((failure as ArgumentException)?.ParamName).IsEqualTo("Index is out of collection's boundary.");
    }

    /// <summary>Checks an argument failure with no parameter name.</summary>
    /// <param name="failure">The captured exception.</param>
    /// <param name="message">The expected WPF message.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertArgumentFailure(Exception? failure, string message)
    {
        await Assert.That(failure?.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That((failure as ArgumentException)?.ParamName).IsNull();
        await Assert.That(failure?.Message).IsEqualTo(message);
    }

    /// <summary>Captures invalid mutation failures before any asynchronous assertions.</summary>
    /// <typeparam name="T">The definition type.</typeparam>
    /// <param name="select">Selects the collection from its grid.</param>
    /// <param name="writes">Creates the mutation probes.</param>
    /// <returns>The captured exceptions.</returns>
    private static Exception?[] CaptureMutationFailures<T>(Func<Grid, IList<T>> select, Func<IList<T>, T, Action[]> writes)
        where T : class, new()
    {
        var grid = new Grid();
        var list = select(grid);
        var owned = new T();
        list.Add(owned);
        var actions = writes(list, owned);
        var failures = new Exception?[actions.Length];
        for (var index = 0; index < actions.Length; index++)
        {
            failures[index] = CaptureException(actions[index]);
        }

        return failures;
    }

    /// <summary>Creates column validation probes.</summary>
    /// <param name="list">The column collection.</param>
    /// <param name="owned">A definition already in the collection.</param>
    /// <returns>The mutation probes.</returns>
    private static Action[] ColumnInvalidWrites(IList<ColumnDefinition> list, ColumnDefinition owned)
    {
        var collection = (ColumnDefinitionCollection)list;
        var nonGeneric = (IList)list;
        object invalid = new();
        return [() => collection.Add(null!), () => collection.Remove(null!), () => collection.Insert(-1, null!),
            () => collection[-1] = null!, () => collection[0] = owned, () => collection.Add(owned),
            () => collection.RemoveAt(-1), () => collection.RemoveRange(-1, -1),
            () => nonGeneric.Add(invalid), () => nonGeneric.Remove(invalid),
            () => nonGeneric.Insert(-1, invalid), () => nonGeneric[-1] = invalid,
            () => nonGeneric.Remove(null), () => nonGeneric.Add(null)];
    }

    /// <summary>Creates row validation probes.</summary>
    /// <param name="list">The row collection.</param>
    /// <param name="owned">A definition already in the collection.</param>
    /// <returns>The mutation probes.</returns>
    private static Action[] RowInvalidWrites(IList<RowDefinition> list, RowDefinition owned)
    {
        var collection = (RowDefinitionCollection)list;
        var nonGeneric = (IList)list;
        object invalid = new();
        return [() => collection.Add(null!), () => collection.Remove(null!), () => collection.Insert(-1, null!),
            () => collection[-1] = null!, () => collection[0] = owned, () => collection.Add(owned),
            () => collection.RemoveAt(-1), () => collection.RemoveRange(-1, -1),
            () => nonGeneric.Add(invalid), () => nonGeneric.Remove(invalid),
            () => nonGeneric.Insert(-1, invalid), () => nonGeneric[-1] = invalid,
            () => nonGeneric.Remove(null), () => nonGeneric.Add(null)];
    }

    /// <summary>Captures the guarded writes and flags synchronously on the dispatcher thread.</summary>
    /// <typeparam name="T">The definition type.</typeparam>
    /// <param name="select">Selects the collection from its grid.</param>
    /// <param name="publicWrites">Creates public mutation probes.</param>
    /// <param name="arrange">Whether to probe arrange.</param>
    /// <returns>The captured observations.</returns>
    private static GuardResult CaptureGuard<T>(Func<Grid, IList<T>> select, Func<IList<T>, Action[]> publicWrites, bool arrange)
        where T : class, new()
    {
        var grid = new Grid();
        var list = select(grid);
        var nonGeneric = (IList)list;
        list.Add(new());
        var result = new GuardResult
        {
            BeforeReadOnly = list.IsReadOnly,
            BeforeFixedSize = nonGeneric.IsFixedSize,
            SyncRootIsCollection = ReferenceEquals(((ICollection)list).SyncRoot, list),
        };
        var probe = new Probe();
        _ = grid.Children.Add(probe);
        PrepareArrange(grid, arrange);
        probe.Callback = () => ObserveGuard(list, nonGeneric, publicWrites(list), result);
        result.Failure = RunLayout(grid, arrange);
        probe.Callback = null;
        result.AfterReadOnly = list.IsReadOnly;
        result.AfterFixedSize = nonGeneric.IsFixedSize;
        list.Add(new());
        result.AddAfterExit = list.Count == TwoDefinitions;
        return result;
    }

    /// <summary>Records all observations before terminating the layout pass with a sentinel.</summary>
    /// <typeparam name="T">The definition type.</typeparam>
    /// <param name="list">The generic collection.</param>
    /// <param name="nonGeneric">The non-generic collection.</param>
    /// <param name="publicWrites">The public mutation probes.</param>
    /// <param name="result">Receives the observations.</param>
    private static void ObserveGuard<T>(IList<T> list, IList nonGeneric, Action[] publicWrites, GuardResult result)
        where T : class, new()
    {
        result.Callbacks++;
        result.PublicReadOnly = ReadPublicFlag(list, nameof(IList.IsReadOnly));
        result.PublicIsSynchronized = ReadPublicFlag(list, nameof(ICollection.IsSynchronized));
        result.GenericReadOnly = list.IsReadOnly;
        result.ListReadOnly = nonGeneric.IsReadOnly;
        result.ListFixedSize = nonGeneric.IsFixedSize;
        foreach (var action in publicWrites)
        {
            result.WriteFailures.Add(CaptureException(action));
        }

        object invalid = new();
        Action[] interfaceWrites =
        [
            () => list.Add(null!),
            () => list.Insert(-1, null!),
            () => list[-1] = null!,
            () => list.RemoveAt(-1),
            list.Clear,
            () => nonGeneric.Add(null),
            () => nonGeneric.Insert(-1, null),
            () => nonGeneric[-1] = null,
            () => nonGeneric.RemoveAt(-1),
            nonGeneric.Clear,
            () => nonGeneric.Remove(null),
            () => nonGeneric.Remove(invalid),
        ];
        foreach (var action in interfaceWrites)
        {
            result.WriteFailures.Add(CaptureException(action));
        }

        result.NullTypedRemoveFailure = CaptureException(() => list.Remove(null!));
        result.AbsentTypedRemove = list.Remove(new());
        throw result.ExpectedFailure;
    }

    /// <summary>Creates public column write probes with invalid arguments.</summary>
    /// <param name="list">The column collection.</param>
    /// <returns>Public mutation probes.</returns>
    private static Action[] ColumnWrites(IList<ColumnDefinition> list)
    {
        var collection = (ColumnDefinitionCollection)list;
        return [() => collection.Add(null!), () => collection.Insert(-1, null!), () => collection[-1] = null!,
            () => collection.RemoveAt(-1), collection.Clear, () => collection.RemoveRange(-1, -1)];
    }

    /// <summary>Creates public row write probes with invalid arguments.</summary>
    /// <param name="list">The row collection.</param>
    /// <returns>Public mutation probes.</returns>
    private static Action[] RowWrites(IList<RowDefinition> list)
    {
        var collection = (RowDefinitionCollection)list;
        return [() => collection.Add(null!), () => collection.Insert(-1, null!), () => collection[-1] = null!,
            () => collection.RemoveAt(-1), collection.Clear, () => collection.RemoveRange(-1, -1)];
    }

    /// <summary>Captures a successful typed removal followed by a controlled layout failure.</summary>
    /// <typeparam name="T">The definition type.</typeparam>
    /// <param name="select">Selects the collection from its grid.</param>
    /// <param name="remove">Calls the public typed removal method.</param>
    /// <param name="arrange">Whether to probe arrange.</param>
    /// <param name="generic">Whether to use the generic interface.</param>
    /// <returns>The captured observations.</returns>
    private static RemovalResult CaptureRemoval<T>(Func<Grid, IList<T>> select, Func<IList<T>, T, bool> remove, bool arrange, bool generic)
        where T : class, new()
    {
        var grid = new Grid();
        var list = select(grid);
        var item = new T();
        list.Add(item);
        var result = new RemovalResult();
        var probe = new Probe();
        _ = grid.Children.Add(probe);
        PrepareArrange(grid, arrange);
        probe.Callback = () =>
        {
            result.ReadOnly = list.IsReadOnly;
            result.Removed = generic ? list.Remove(item) : remove(list, item);
            result.CountAfterRemove = list.Count;
            throw result.ExpectedFailure;
        };
        result.Failure = RunLayout(grid, arrange);
        probe.Callback = null;
        result.ReadOnlyAfterExit = list.IsReadOnly;
        list.Add(item);
        result.AddAfterExit = list.Count == 1;
        return result;
    }

    /// <summary>Runs an initial measure for arrange tests before arming the child.</summary>
    /// <param name="grid">The grid under test.</param>
    /// <param name="arrange">Whether to probe arrange.</param>
    private static void PrepareArrange(Grid grid, bool arrange)
    {
        if (!arrange)
        {
            return;
        }

        grid.Measure(new(Extent, Extent));
    }

    /// <summary>Runs layout and captures the thrown exception.</summary>
    /// <param name="grid">The grid under test.</param>
    /// <param name="arrange">Whether to probe arrange.</param>
    /// <returns>The layout failure, if any.</returns>
    private static Exception? RunLayout(Grid grid, bool arrange)
    {
        try
        {
            if (arrange)
            {
                grid.Arrange(new(0, 0, Extent, Extent));
            }
            else
            {
                grid.Measure(new(Extent, Extent));
            }

            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Captures an exception thrown synchronously by an operation.</summary>
    /// <param name="action">The operation to execute.</param>
    /// <returns>The exception, or null if successful.</returns>
    private static Exception? CaptureException(Action action)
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

    /// <summary>Reads the WPF public collection flag, including whether the property exists.</summary>
    /// <param name="collection">The collection under test.</param>
    /// <param name="name">The public property name.</param>
    /// <returns>The public flag value.</returns>
    private static bool ReadPublicFlag(object collection, string name) =>
        (bool)collection.GetType().GetProperty(name)!.GetValue(collection)!;

    /// <summary>Invokes a callback from the grid child during either layout phase.</summary>
    private sealed class Probe : UIElement
    {
        /// <summary>Gets or sets the observation callback.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            Callback?.Invoke();
            return new(1, 1);
        }

        /// <inheritdoc/>
        protected override void ArrangeCore(Size finalSize) => Callback?.Invoke();
    }

    /// <summary>Stores guard and failure observations without later touching the grid.</summary>
    private sealed class GuardResult
    {
        /// <summary>Gets or sets the initial generic read-only flag.</summary>
        internal bool BeforeReadOnly { get; set; }

        /// <summary>Gets or sets the initial non-generic fixed-size flag.</summary>
        internal bool BeforeFixedSize { get; set; }

        /// <summary>Gets or sets whether the sync root is the collection.</summary>
        internal bool SyncRootIsCollection { get; set; }

        /// <summary>Gets or sets the public read-only flag during layout.</summary>
        internal bool PublicReadOnly { get; set; }

        /// <summary>Gets or sets the public synchronized flag during layout.</summary>
        internal bool PublicIsSynchronized { get; set; }

        /// <summary>Gets or sets the generic read-only flag during layout.</summary>
        internal bool GenericReadOnly { get; set; }

        /// <summary>Gets or sets the non-generic read-only flag during layout.</summary>
        internal bool ListReadOnly { get; set; }

        /// <summary>Gets or sets the non-generic fixed-size flag during layout.</summary>
        internal bool ListFixedSize { get; set; }

        /// <summary>Gets or sets the number of observations.</summary>
        internal int Callbacks { get; set; }

        /// <summary>Gets the exceptions for guarded writes.</summary>
        internal List<Exception?> WriteFailures { get; } = [];

        /// <summary>Gets or sets the exception for removal of null.</summary>
        internal Exception? NullTypedRemoveFailure { get; set; }

        /// <summary>Gets or sets whether removal of an absent definition succeeded.</summary>
        internal bool AbsentTypedRemove { get; set; }

        /// <summary>Gets or sets the sentinel exception.</summary>
        internal Exception ExpectedFailure { get; } = new InvalidOperationException("layout sentinel");

        /// <summary>Gets or sets the exception from layout.</summary>
        internal Exception? Failure { get; set; }

        /// <summary>Gets or sets the generic read-only flag after layout.</summary>
        internal bool AfterReadOnly { get; set; }

        /// <summary>Gets or sets the non-generic fixed-size flag after layout.</summary>
        internal bool AfterFixedSize { get; set; }

        /// <summary>Gets or sets whether adding a definition after layout succeeded.</summary>
        internal bool AddAfterExit { get; set; }
    }

    /// <summary>Stores typed removal observations without later touching the grid.</summary>
    private sealed class RemovalResult
    {
        /// <summary>Gets or sets the generic read-only flag during layout.</summary>
        internal bool ReadOnly { get; set; }

        /// <summary>Gets or sets whether removal succeeded.</summary>
        internal bool Removed { get; set; }

        /// <summary>Gets or sets the collection count after removal.</summary>
        internal int CountAfterRemove { get; set; }

        /// <summary>Gets or sets the sentinel exception.</summary>
        internal Exception ExpectedFailure { get; } = new InvalidOperationException("layout sentinel");

        /// <summary>Gets or sets the exception from layout.</summary>
        internal Exception? Failure { get; set; }

        /// <summary>Gets or sets the generic read-only flag after layout.</summary>
        internal bool ReadOnlyAfterExit { get; set; }

        /// <summary>Gets or sets whether adding a definition after layout succeeded.</summary>
        internal bool AddAfterExit { get; set; }
    }
}
