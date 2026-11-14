// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Tracks exact framework-owned current writes without changing their public behavior.</summary>
public partial class DependencyObject
{
    /// <summary>The next tracked public call on this thread.</summary>
    [ThreadStatic]
    private static TrackedCurrentWrite? _pendingTrackedCurrentWrite;

    /// <summary>The current lexical public call, if it is tracked.</summary>
    [ThreadStatic]
    private static TrackedCurrentWrite? _activeTrackedCurrentWrite;

    /// <summary>The object and the property a current value is being set on, on this thread.</summary>
    [ThreadStatic]
    private static (DependencyObject? Owner, DependencyProperty? Property) _currentValueWrite;

    /// <summary>Calls the ordinary virtual path while capturing this exact accepted write.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The requested value.</param>
    /// <param name="write">The framework's write identity.</param>
    internal void SetTrackedCurrentValue(DependencyProperty property, object value, TrackedCurrentWrite write)
    {
        var previous = _pendingTrackedCurrentWrite;
        _pendingTrackedCurrentWrite = write;
        try
        {
            SetCurrentValue(property, value);
        }
        finally
        {
            _pendingTrackedCurrentWrite = previous;
        }
    }

    /// <summary>Checks the accepted source without evaluating a property or invoking callbacks.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="write">The tracked write.</param>
    /// <returns>Whether this exact accepted entry remains selected.</returns>
    internal bool OwnsTrackedCurrentValue(DependencyProperty property, TrackedCurrentWrite write) =>
        ReferenceEquals(write.Owner, this) && ReferenceEquals(write.Property, property) &&
        _localValues is CurrentValueStorage storage && storage.AcceptedEntries.TryGetValue(property, out var entry) &&
        ReferenceEquals(entry.CurrentWriteIdentity, write.Identity);

    /// <summary>Finds the lexical tracker before the admitted operation can invoke callbacks.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The tracker for this call, if any.</returns>
    private TrackedCurrentWrite? ClaimTrackedCurrentWrite(DependencyProperty property)
    {
        var write = _activeTrackedCurrentWrite;
        return write is not null && ReferenceEquals(write.Owner, this) && ReferenceEquals(write.Property, property)
            ? write
            : null;
    }

    /// <summary>Identifies one lexical framework write.</summary>
    /// <param name="owner">The target object.</param>
    /// <param name="property">The target property.</param>
    internal sealed class TrackedCurrentWrite(DependencyObject owner, DependencyProperty property)
    {
        /// <summary>Gets the target object.</summary>
        internal DependencyObject Owner { get; } = owner;

        /// <summary>Gets the target property.</summary>
        internal DependencyProperty Property { get; } = property;

        /// <summary>Gets the unique marker retained by an accepted entry.</summary>
        internal object Identity { get; } = new();
    }
}
