// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ItemContainerGenerator.cs.
namespace System.Windows.Controls;

/// <summary>
/// A run of the items of an items control that one virtualizing panel realizes the containers of: every item of a flat list or
/// of a tree level, or the items of one group. Indices and positions count from the start of the run.
/// </summary>
internal readonly struct ItemContainerRange : IEquatable<ItemContainerRange>
{
    /// <summary>The coordinator that holds the realized containers of all the items of the items control.</summary>
    private readonly ItemContainerCoordinator _coordinator;

    /// <summary>Initializes a new instance of the <see cref="ItemContainerRange"/> struct.</summary>
    /// <param name="coordinator">The coordinator of the items control.</param>
    /// <param name="start">The index of the first item of the run.</param>
    /// <param name="count">The number of items of the run.</param>
    internal ItemContainerRange(ItemContainerCoordinator coordinator, int start, int count)
    {
        _coordinator = coordinator;
        Start = start;
        Count = Math.Clamp(count, 0, Math.Max(0, coordinator.SourceCount - start));
    }

    /// <summary>Gets the index of the first item of the run among all the items of the items control.</summary>
    internal int Start { get; }

    /// <summary>Gets the number of items of the run.</summary>
    internal int Count { get; }

    /// <summary>Gets the number of items of the run; the name the item length helpers use.</summary>
    internal int SourceCount => Count;

    /// <summary>Gets the generator position of the first realized container of the run.</summary>
    internal int FirstPosition => Start == 0 ? 0 : _coordinator.RealizedBefore(Start);

    /// <summary>Gets the number of realized containers of the run.</summary>
    internal int RealizedCount => _coordinator.RealizedBefore(Start + Count) - FirstPosition;

    /// <summary>Gets the coordinator that holds the realized containers.</summary>
    internal ItemContainerCoordinator Coordinator => _coordinator;

    /// <summary>Checks whether two runs are the same run of items of the same coordinator.</summary>
    /// <param name="left">The first run.</param>
    /// <param name="right">The second run.</param>
    /// <returns>Whether the runs are equal.</returns>
    public static bool operator ==(ItemContainerRange left, ItemContainerRange right) => left.Equals(right);

    /// <summary>Checks whether two runs differ.</summary>
    /// <param name="left">The first run.</param>
    /// <param name="right">The second run.</param>
    /// <returns>Whether the runs differ.</returns>
    public static bool operator !=(ItemContainerRange left, ItemContainerRange right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(ItemContainerRange other) => ReferenceEquals(_coordinator, other._coordinator) && Start == other.Start && Count == other.Count;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is ItemContainerRange other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(_coordinator, Start, Count);

    /// <summary>Gets the item at an index of the run.</summary>
    /// <param name="index">The index counted from the start of the run.</param>
    /// <returns>The item.</returns>
    internal object? SourceItemAt(int index) => _coordinator.SourceItemAt(Start + index);

    /// <summary>Gets the index among all the items of the items control for an index of the run.</summary>
    /// <param name="index">The index counted from the start of the run.</param>
    /// <returns>The index among all the items.</returns>
    internal int GlobalIndex(int index) => Start + index;

    /// <summary>Gets the index of the run of the realized container at a position of the run.</summary>
    /// <param name="position">The position counted from the first realized container of the run.</param>
    /// <returns>The index counted from the start of the run.</returns>
    internal int RealizedIndexAt(int position) => _coordinator.RealizedIndexAt(FirstPosition + position) - Start;

    /// <summary>Gets the realized container at a position of the run.</summary>
    /// <param name="position">The position counted from the first realized container of the run.</param>
    /// <returns>The container.</returns>
    internal UIElement RealizedContainerAt(int position) => _coordinator.RealizedContainerAt(FirstPosition + position);

    /// <summary>Counts the realized containers of the run before an index of the run.</summary>
    /// <param name="index">The index counted from the start of the run.</param>
    /// <returns>The number of realized containers before the index.</returns>
    internal int RealizedBefore(int index) => _coordinator.RealizedBefore(Start + index) - FirstPosition;

    /// <summary>Gets the container realized for an index of the run.</summary>
    /// <param name="index">The index counted from the start of the run.</param>
    /// <returns>The container, or null when the item is not realized.</returns>
    internal UIElement? ContainerFromIndex(int index) => _coordinator.ContainerFromIndex(Start + index);

    /// <summary>Gets the index of the run of a realized container.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The index counted from the start of the run, or minus one when the container is not realized for an item of the run.</returns>
    internal int IndexFromContainer(UIElement container)
    {
        var index = _coordinator.IndexFromContainer(container) - Start;
        return index >= 0 && index < Count ? index : -1;
    }

    /// <summary>Checks whether a container is realized for an item of the run.</summary>
    /// <param name="container">The container.</param>
    /// <returns>Whether it is.</returns>
    internal bool Contains(UIElement container) => IndexFromContainer(container) >= 0;
}
