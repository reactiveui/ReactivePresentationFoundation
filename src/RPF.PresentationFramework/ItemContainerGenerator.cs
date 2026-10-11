// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Maps items to the containers an <see cref="ItemsControl"/> generates for them.</summary>
public sealed partial class ItemContainerGenerator : IRecyclingItemContainerGenerator
{
    /// <summary>The owning control.</summary>
    private readonly ItemsControl _owner;

    /// <summary>The containers already returned from <see cref="GenerateNext(bool, out bool)"/>.</summary>
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<DependencyObject, object> _handedOut = [];

    /// <summary>The generation status.</summary>
    private GeneratorStatus _status;

    /// <summary>The direction of the active generation pass.</summary>
    private GeneratorDirection _direction;

    /// <summary>The next item index of the active generation pass.</summary>
    private int _next;

    /// <summary>Whether a generation pass is active.</summary>
    private bool _generating;

    /// <summary>Initializes a new instance of the <see cref="ItemContainerGenerator"/> class.</summary>
    /// <param name="owner">The owning control.</param>
    internal ItemContainerGenerator(ItemsControl owner) => _owner = owner;

    /// <summary>Occurs when the generation status changes.</summary>
    public event EventHandler? StatusChanged;

    /// <summary>Occurs when the generator's items change.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the canonical WPF event signature.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the canonical WPF event signature.")]
    public event ItemsChangedEventHandler? ItemsChanged;

    /// <summary>Gets the generation status.</summary>
    public GeneratorStatus Status => _status;

    /// <summary>Gets the container for an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The container, or null when the item is not realized.</returns>
    public DependencyObject? ContainerFromItem(object item)
    {
        _owner.RefreshItemContainersForGenerator();
        return _owner.Containers?.ContainerFromItem(item);
    }

    /// <summary>Gets the container at an item index.</summary>
    /// <param name="index">The item index.</param>
    /// <returns>The container, or null when the item is not realized.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is negative.</exception>
    public DependencyObject? ContainerFromIndex(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        _owner.RefreshItemContainersForGenerator();
        return _owner.Containers?.ContainerFromIndex(index);
    }

    /// <summary>Gets the item a container represents.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The item, or <see cref="DependencyProperty.UnsetValue"/> when the container was not generated here.</returns>
    public object ItemFromContainer(DependencyObject container)
    {
        ArgumentNullException.ThrowIfNull(container);
        return container is UIElement element && _owner.Containers is { } containers && containers.TryGetItem(element, out var item) ? item! : DependencyProperty.UnsetValue;
    }

    /// <summary>Gets the item index of a container.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The index, or -1 when the container was not generated here.</returns>
    public int IndexFromContainer(DependencyObject container)
    {
        ArgumentNullException.ThrowIfNull(container);
        return container is UIElement element ? _owner.Containers?.IndexFromContainer(element) ?? -1 : -1;
    }

    /// <inheritdoc />
    ItemContainerGenerator? IItemContainerGenerator.GetItemContainerGeneratorForPanel(Panel panel)
    {
        ArgumentNullException.ThrowIfNull(panel);
        return _owner.IsRelativeSourceHost(panel) ? this : null;
    }

    /// <inheritdoc />
    IDisposable IItemContainerGenerator.StartAt(GeneratorPosition position, GeneratorDirection direction) => StartAt(position, direction, allowStartAtRealizedItem: false);

    /// <inheritdoc />
    IDisposable IItemContainerGenerator.StartAt(GeneratorPosition position, GeneratorDirection direction, bool allowStartAtRealizedItem) => StartAt(position, direction, allowStartAtRealizedItem);

    /// <inheritdoc />
    DependencyObject? IItemContainerGenerator.GenerateNext() => GenerateNext(true, out _);

    /// <inheritdoc />
    DependencyObject? IItemContainerGenerator.GenerateNext(out bool isNewlyRealized) => GenerateNext(false, out isNewlyRealized);

    /// <inheritdoc />
    void IItemContainerGenerator.PrepareItemContainer(DependencyObject container)
    {
        if (container is not null && PrepareOnDemand(container))
        {
            return;
        }

        _ = IndexFromContainer(container ?? throw new ArgumentNullException(nameof(container))) >= 0 ? 0 : throw new InvalidOperationException("The container was not generated by this generator.");
    }

    /// <inheritdoc />
    void IItemContainerGenerator.RemoveAll()
    {
        _ = ReleaseAllOnDemand();
    }

    /// <inheritdoc />
    void IItemContainerGenerator.Remove(GeneratorPosition position, int count)
    {
        if (ReleaseOnDemand(position, count, false))
        {
            return;
        }

        ValidateRange(position, count);
    }

    /// <inheritdoc />
    void IRecyclingItemContainerGenerator.Recycle(GeneratorPosition position, int count)
    {
        if (ReleaseOnDemand(position, count, true))
        {
            return;
        }

        ((IItemContainerGenerator)this).Remove(position, count);
    }

    /// <inheritdoc />
    GeneratorPosition IItemContainerGenerator.GeneratorPositionFromIndex(int itemIndex)
    {
        _owner.RefreshItemContainersForGenerator();
        if (OnDemandContainers is { } containers)
        {
            return PositionFromIndex(containers, itemIndex);
        }

        var count = _owner.Items.Count;
        return itemIndex < 0 || itemIndex >= count ? new(-1, itemIndex + 1) : new(itemIndex, 0);
    }

    /// <inheritdoc />
    int IItemContainerGenerator.IndexFromGeneratorPosition(GeneratorPosition position)
    {
        if (OnDemandContainers is { } containers)
        {
            return IndexFromPosition(containers, position);
        }

        return position.Index < 0 ? position.Offset - 1 : position.Index + position.Offset;
    }

    /// <summary>Records a source collection change for a host whose containers are all realized.</summary>
    /// <param name="change">The change.</param>
    internal void NotifyItemsChangedEagerly(NotifyCollectionChangedEventArgs change)
    {
        if (IsSingleReplacement(change))
        {
            return;
        }

        var handler = ItemsChanged;
        if (handler is null)
        {
            return;
        }

        var index = change.Action == NotifyCollectionChangedAction.Remove ? change.OldStartingIndex : change.NewStartingIndex;
        var count = change.Action == NotifyCollectionChangedAction.Remove ? change.OldItems?.Count ?? 0 : change.NewItems?.Count ?? 0;
        var position = change.Action == NotifyCollectionChangedAction.Reset ? new GeneratorPosition(-1, 0) : new(index, 0);
        handler(this, new(change.Action, position, count, 0));
    }

    /// <summary>Reports one removal after its visual has been detached.</summary>
    /// <param name="change">The removal change.</param>
    /// <param name="position">The realized generator position, if the removed item was realized.</param>
    internal void NotifyItemRemoved(NotifyCollectionChangedEventArgs change, int? position)
    {
        if (position is int realizedIndex)
        {
            ItemsChanged?.Invoke(this, new(NotifyCollectionChangedAction.Remove, new(realizedIndex, 0), 1, 1));
            return;
        }

        NotifyItemsChanged(change);
    }

    /// <summary>Reports the replacement of one realized visual.</summary>
    /// <param name="position">The realized position, when a visual was replaced.</param>
    internal void NotifyContainerReplacement(int? position)
    {
        if (position is not int realizedIndex)
        {
            return;
        }

        ItemsChanged?.Invoke(this, new(NotifyCollectionChangedAction.Replace, new(realizedIndex, 0), 1, 1));
    }

    /// <summary>Marks the containers as generated.</summary>
    internal void MarkGenerated() => SetStatus(GeneratorStatus.ContainersGenerated);

    /// <summary>Discards the prepared state of realized containers so they are prepared again.</summary>
    internal void Refresh() => _owner.InvalidateItemContainers();

    /// <summary>Checks whether a change describes the WPF single-item replacement.</summary>
    /// <param name="change">The collection change.</param>
    /// <returns>Whether one old item is replaced by one new item.</returns>
    private static bool IsSingleReplacement(NotifyCollectionChangedEventArgs change) =>
        change.Action == NotifyCollectionChangedAction.Replace && change.OldItems?.Count == 1 && change.NewItems?.Count == 1;

    /// <summary>Validates a release range.</summary>
    /// <param name="position">The first position.</param>
    /// <param name="count">The count.</param>
    private static void ValidateRange(GeneratorPosition position, int count) =>
        _ = position.Offset == 0 && count >= 0 ? 0 : throw new ArgumentException("Invalid release range.", nameof(position));

    /// <summary>Ends the active scope.</summary>
    private void EndScope()
    {
        _generating = false;
        SetStatus(GeneratorStatus.ContainersGenerated);
    }

    /// <summary>Updates the status and raises the change event.</summary>
    /// <param name="status">The new status.</param>
    private void SetStatus(GeneratorStatus status)
    {
        if (_status == status)
        {
            return;
        }

        _status = status;
        RaiseStatusChanged();
    }

    /// <summary>Starts a generation scope.</summary>
    /// <param name="position">The start position.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="allowStartAtRealizedItem">Whether a realized start item is produced.</param>
    /// <returns>The scope.</returns>
    private GenerationScope StartAt(GeneratorPosition position, GeneratorDirection direction, bool allowStartAtRealizedItem)
    {
        if (_generating)
        {
            throw new InvalidOperationException("Generation is already in progress.");
        }

        _owner.RefreshItemContainersForGenerator();
        var index = ((IItemContainerGenerator)this).IndexFromGeneratorPosition(position);
        if (position.Index >= 0 && position.Offset == 0 && !allowStartAtRealizedItem)
        {
            index += direction == GeneratorDirection.Forward ? 1 : -1;
        }

        index = StartOnDemand(position, direction, allowStartAtRealizedItem) ?? index;

        SetStatus(GeneratorStatus.GeneratingContainers);
        _generating = true;
        _next = index;
        _direction = direction;
        return new(this);
    }

    /// <summary>Returns the next container of the active scope.</summary>
    /// <param name="stopAtRealized">Whether the pass ends at the first realized item, when the panel realizes the containers itself.</param>
    /// <param name="isNewlyRealized">Whether the container is returned for the first time.</param>
    /// <returns>The container, or null at the end.</returns>
    private UIElement? GenerateNext(bool stopAtRealized, out bool isNewlyRealized)
    {
        isNewlyRealized = false;
        if (!_generating)
        {
            throw new InvalidOperationException("Generation has not been started.");
        }

        var index = _next;
        _next += _direction == GeneratorDirection.Forward ? 1 : -1;
        if (TryGenerateOnDemand(index, stopAtRealized, out var generated, out isNewlyRealized))
        {
            return generated;
        }

        if (index < 0 || index >= _owner.Items.Count)
        {
            return null;
        }

        var container = _owner.Containers?.ContainerFromIndex(index);
        if (container is not null && !_handedOut.TryGetValue(container, out _))
        {
            _handedOut.Add(container, this);
            isNewlyRealized = true;
        }

        return container;
    }

    /// <summary>Ends the generation pass when disposed.</summary>
    /// <param name="generator">The owning generator.</param>
    private sealed class GenerationScope(ItemContainerGenerator generator) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose() => generator.EndScope();
    }
}
