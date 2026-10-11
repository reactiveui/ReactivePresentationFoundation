// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks assigned collection origins without materializing guarded fallback values during graph capture.</summary>
[NotInParallel]
public sealed class FreezableAssignedFallbackTests
{
    /// <summary>Names a base-value copy.</summary>
    private const string BaseCopy = "base";

    /// <summary>Names a current-value copy.</summary>
    private const string CurrentCopy = "current";

    /// <summary>Names a frozen base-value copy.</summary>
    private const string FrozenBaseCopy = "frozenBase";

    /// <summary>Names a frozen current-value copy.</summary>
    private const string FrozenCurrentCopy = "frozenCurrent";

    /// <summary>Names freezing the source graph in place.</summary>
    private const string FreezeSource = "freeze";

    /// <summary>Stores a value that distinguishes an edited collection from an empty default.</summary>
    private const int EditedValue = 42;

    /// <summary>Promoted values copy independently per property; freezing in place retains their shared identity.</summary>
    /// <param name="kind">The public graph operation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BaseCopy)]
    [Arguments(CurrentCopy)]
    [Arguments(FrozenBaseCopy)]
    [Arguments(FrozenCurrentCopy)]
    [Arguments(FreezeSource)]
    public async Task PromotedCollectionDoesNotMaterializeFallbackDuringGraphCapture(string kind)
    {
        var source = new CollectionOwner();
        var original = source.Children;
        original.Add(EditedValue);
        source.Shared = original;
        var promoted = ReferenceEquals(source.ReadLocalValue(CollectionOwner.ChildrenProperty), original);
        var forgotten = !source.HasCachedDefault;
        var factoryCalls = source.DefaultFactoryCalls;
        var result = Operate(source, kind);
        var child = result.Children;
        var snapshot = (
            ReferenceEquals(result.ReadLocalValue(CollectionOwner.ChildrenProperty), child),
            ReferenceEquals(child, result.Shared),
            ReferenceEquals(child, original),
            child.Count,
            child.First,
            result.IsFrozen,
            child.IsFrozen,
            source.DefaultFactoryCalls);
        await Assert.That(promoted).IsTrue();
        await Assert.That(forgotten).IsTrue();
        await Assert.That(snapshot.Item1).IsTrue();
        await Assert.That(snapshot.Item2).IsEqualTo(kind == FreezeSource);
        await Assert.That(snapshot.Item3).IsEqualTo(kind == FreezeSource);
        await Assert.That(snapshot.Count).IsEqualTo(1);
        await Assert.That(snapshot.First).IsEqualTo(EditedValue);
        await Assert.That(snapshot.Item6).IsEqualTo(IsFrozenOperation(kind));
        await Assert.That(snapshot.Item7).IsEqualTo(IsFrozenOperation(kind));
        await Assert.That(snapshot.DefaultFactoryCalls).IsEqualTo(factoryCalls);
        await Assert.That(RejectsFrozenEdit(child)).IsEqualTo(IsFrozenOperation(kind));
    }

    /// <summary>Observed defaults remain defaults and copy separately from assigned children; freezing in place retains identity.</summary>
    /// <param name="kind">The public graph operation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BaseCopy)]
    [Arguments(CurrentCopy)]
    [Arguments(FrozenBaseCopy)]
    [Arguments(FrozenCurrentCopy)]
    [Arguments(FreezeSource)]
    public async Task ObservedCollectionRetainsDefaultOriginAndSharedIdentity(string kind)
    {
        var source = new CollectionOwner();
        var original = source.Children;
        source.Shared = original;
        var factoryCalls = source.DefaultFactoryCalls;
        var result = Operate(source, kind);
        var child = result.Children;
        var snapshot = (
            ReferenceEquals(source.ReadLocalValue(CollectionOwner.ChildrenProperty), DependencyProperty.UnsetValue),
            ReferenceEquals(result.ReadLocalValue(CollectionOwner.ChildrenProperty), DependencyProperty.UnsetValue),
            ReferenceEquals(child, result.Shared),
            ReferenceEquals(child, original),
            child.Count,
            result.IsFrozen,
            child.IsFrozen,
            source.DefaultFactoryCalls);
        await Assert.That(snapshot.Item1).IsTrue();
        await Assert.That(snapshot.Item2).IsTrue();
        await Assert.That(snapshot.Item3).IsEqualTo(kind == FreezeSource);
        await Assert.That(snapshot.Item4).IsEqualTo(kind == FreezeSource);
        await Assert.That(snapshot.Count).IsEqualTo(0);
        await Assert.That(snapshot.Item6).IsEqualTo(IsFrozenOperation(kind));
        await Assert.That(snapshot.Item7).IsEqualTo(IsFrozenOperation(kind));
        await Assert.That(snapshot.DefaultFactoryCalls).IsEqualTo(factoryCalls);
        await Assert.That(RejectsFrozenEdit(child)).IsEqualTo(IsFrozenOperation(kind));
    }

    /// <summary>Runs one public operation without inspecting graph-capture implementation.</summary>
    /// <param name="source">The collection owner.</param>
    /// <param name="kind">The operation variant.</param>
    /// <returns>The copied or frozen owner.</returns>
    private static CollectionOwner Operate(CollectionOwner source, string kind)
    {
        if (kind == FreezeSource)
        {
            source.Freeze();
            return source;
        }

        return (CollectionOwner)Copy(source, kind);
    }

    /// <summary>Copies a node through the active public graph operation.</summary>
    /// <param name="source">The original node.</param>
    /// <param name="kind">The copy variant.</param>
    /// <returns>The graph copy.</returns>
    private static Freezable Copy(Freezable source, string kind) => kind switch
    {
        BaseCopy => source.Clone(),
        CurrentCopy => source.CloneCurrentValue(),
        FrozenBaseCopy => source.GetAsFrozen(),
        FrozenCurrentCopy => source.GetCurrentValueAsFrozen(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>Identifies operations that publish immutable state.</summary>
    /// <param name="kind">The operation variant.</param>
    /// <returns>Whether the result must be frozen.</returns>
    private static bool IsFrozenOperation(string kind) => kind is FrozenBaseCopy or FrozenCurrentCopy or FreezeSource;

    /// <summary>Checks the write guard only when the completed collection is frozen.</summary>
    /// <param name="child">The completed collection.</param>
    /// <returns>Whether an edit is rejected.</returns>
    private static bool RejectsFrozenEdit(CollectionNode child)
    {
        if (!child.IsFrozen)
        {
            return false;
        }

        try
        {
            child.Add(EditedValue);
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Models an observed per-owner default promoted to local storage on its first edit.</summary>
    private sealed class CollectionOwner : Freezable
    {
        /// <summary>Identifies the promoted collection property.</summary>
        internal static readonly DependencyProperty ChildrenProperty = DependencyProperty.Register(
            nameof(Children),
            typeof(CollectionNode),
            typeof(CollectionOwner));

        /// <summary>Identifies a second assignment sharing the collection.</summary>
        private static readonly DependencyProperty SharedProperty = DependencyProperty.Register(
            nameof(Shared),
            typeof(CollectionNode),
            typeof(CollectionOwner));

        /// <summary>Stores an observed default only until its first edit.</summary>
        private CollectionNode? _default;

        /// <summary>Initializes a new instance of the <see cref="CollectionOwner"/> class.</summary>
        internal CollectionOwner() => _ = Children;

        /// <summary>Gets the effective collection.</summary>
        internal CollectionNode Children => (CollectionNode)GetValue(ChildrenProperty)!;

        /// <summary>Gets or sets another property referencing the same collection.</summary>
        internal CollectionNode? Shared { get => (CollectionNode?)GetValue(SharedProperty); set => SetValue(SharedProperty, value); }

        /// <summary>Gets the number of materialized defaults.</summary>
        internal int DefaultFactoryCalls { get; private set; }

        /// <summary>Gets whether the default has not yet been promoted.</summary>
        internal bool HasCachedDefault => _default is not null;

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CollectionOwner();

        /// <inheritdoc/>
        protected override object? ResolveFallbackValue(DependencyProperty dependencyProperty)
        {
            if (!ReferenceEquals(dependencyProperty, ChildrenProperty))
            {
                return base.ResolveFallbackValue(dependencyProperty);
            }

            if (_default is null)
            {
                WritePreamble();
                DefaultFactoryCalls++;
                _default = new();
                OnFreezablePropertyChanged(null, _default);
                _default.Changed += PromoteDefault;
            }

            return _default;
        }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (!ReferenceEquals(e.Property, ChildrenProperty) || _default is null || ReferenceEquals(e.NewValue, _default))
            {
                return;
            }

            DetachDefault();
        }

        /// <inheritdoc/>
        protected override void CloneCore(Freezable sourceFreezable)
        {
            base.CloneCore(sourceFreezable);
            CopyDefault((CollectionOwner)sourceFreezable, BaseCopy);
        }

        /// <inheritdoc/>
        protected override void CloneCurrentValueCore(Freezable sourceFreezable)
        {
            base.CloneCurrentValueCore(sourceFreezable);
            CopyDefault((CollectionOwner)sourceFreezable, CurrentCopy);
        }

        /// <inheritdoc/>
        protected override void GetAsFrozenCore(Freezable sourceFreezable)
        {
            base.GetAsFrozenCore(sourceFreezable);
            CopyDefault((CollectionOwner)sourceFreezable, FrozenBaseCopy);
        }

        /// <inheritdoc/>
        protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
        {
            base.GetCurrentValueAsFrozenCore(sourceFreezable);
            CopyDefault((CollectionOwner)sourceFreezable, FrozenCurrentCopy);
        }

        /// <summary>Moves a first edit into local storage and forgets its previous fallback cache.</summary>
        /// <param name="sender">The edited collection.</param>
        /// <param name="args">The collection notification.</param>
        private void PromoteDefault(object? sender, EventArgs args)
        {
            _ = args;
            if (_default is null || !ReferenceEquals(sender, _default))
            {
                return;
            }

            SetValue(ChildrenProperty, _default);
            DetachDefault();
        }

        /// <summary>Releases only the manually owned fallback edge and its promotion subscription.</summary>
        private void DetachDefault()
        {
            if (_default is { IsFrozen: false } value)
            {
                value.Changed -= PromoteDefault;
            }

            OnFreezablePropertyChanged(_default, null);
            _default = null;
        }

        /// <summary>Copies observed defaults independently of the copies made for assigned properties.</summary>
        /// <param name="source">The original owner.</param>
        /// <param name="kind">The copy variant.</param>
        private void CopyDefault(CollectionOwner source, string kind)
        {
            if (HasLocalValue(ChildrenProperty) || source._default is not { } original)
            {
                return;
            }

            var copy = (CollectionNode)Copy(original, kind);
            DetachDefault();
            _default = copy;
            OnFreezablePropertyChanged(null, copy);
            if (!copy.IsFrozen)
            {
                copy.Changed += PromoteDefault;
            }

            _ = Children;
        }
    }

    /// <summary>Provides a guarded mutable collection backed by CLR values and copied through Freezable hooks.</summary>
    private sealed class CollectionNode : Freezable
    {
        /// <summary>Stores the collection's values.</summary>
        private readonly List<int> _items = [];

        /// <summary>Gets the number of values.</summary>
        internal int Count
        {
            get
            {
                ReadPreamble();
                return _items.Count;
            }
        }

        /// <summary>Gets the first value of an edited collection.</summary>
        internal int First
        {
            get
            {
                ReadPreamble();
                return _items[0];
            }
        }

        /// <summary>Publishes an edit through the collection's actual ownership graph.</summary>
        /// <param name="value">The value to add.</param>
        internal void Add(int value)
        {
            WritePreamble();
            _items.Add(value);
            WritePostscript();
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CollectionNode();

        /// <inheritdoc/>
        protected override void CloneCore(Freezable sourceFreezable)
        {
            base.CloneCore(sourceFreezable);
            CopyItems(sourceFreezable);
        }

        /// <inheritdoc/>
        protected override void CloneCurrentValueCore(Freezable sourceFreezable)
        {
            base.CloneCurrentValueCore(sourceFreezable);
            CopyItems(sourceFreezable);
        }

        /// <inheritdoc/>
        protected override void GetAsFrozenCore(Freezable sourceFreezable)
        {
            base.GetAsFrozenCore(sourceFreezable);
            CopyItems(sourceFreezable);
        }

        /// <inheritdoc/>
        protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
        {
            base.GetCurrentValueAsFrozenCore(sourceFreezable);
            CopyItems(sourceFreezable);
        }

        /// <summary>Copies CLR values without publishing edits during the graph copy.</summary>
        /// <param name="source">The source collection.</param>
        private void CopyItems(Freezable source) => _items.AddRange(((CollectionNode)source)._items);
    }
}
