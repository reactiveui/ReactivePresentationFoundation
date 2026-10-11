// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Identifies exact accepted metadata delivery without granting continuation or mutation rights.</summary>
public partial class DependencyObject
{
    /// <summary>Retains only the metadata callback currently executing on this thread.</summary>
    [ThreadStatic]
    private static ValuePublicationPhase? _deliveringFrameworkNotification;

    /// <summary>Observes subsequent effective-value changes.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The property changes.</returns>
    public IObservable<ReactivePropertyChange<object?>> ObserveChanges(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyMutationAccess();
        if (GetReadOnlyValueGetter(property) is null)
        {
            InitializeStorageCore(property);
        }

        return new MutationGuardedObservable<ReactivePropertyChange<object?>>(this, GetPropertyStore().ObserveChanges(property.Storage));
    }

    /// <summary>Observes the current effective value and subsequent changes.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The property values.</returns>
    public IObservable<object?> ObserveValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyMutationAccess();
        if (GetReadOnlyValueGetter(property) is not null)
        {
            var source = GetPropertyStore().ObserveValue(property.Storage, () => GetValue(property));
            return new MutationGuardedObservable<object?>(this, source);
        }

        InitializeStorageCore(property);
        return new MutationGuardedObservable<object?>(this, GetPropertyStore().ObserveValue(property.Storage), property);
    }

    /// <summary>Publishes a computed read-only property's accepted change without storing an assignment.</summary>
    /// <param name="property">The changed property.</param>
    /// <param name="previous">The prior value.</param>
    /// <param name="current">The current value.</param>
    internal void NotifyComputedPropertyChange(DependencyProperty property, object previous, object current)
    {
        VerifyMutationAccess();
        _properties?.PublishMaterializedChange(property.Storage, previous, current, publishEqualValues: true);
        var change = new DependencyPropertyChangedEventArgs(property, previous, current);
        NotifyAcceptedFrameworkMetadata(change, null);
        OnPropertyChanged(change);
    }

    /// <summary>Gets the effective-value reader supplied by the metadata of a computed read-only property.</summary>
    /// <param name="property">The requested property.</param>
    /// <returns>The computed reader, or null for properties that use normal precedence.</returns>
    private Func<DependencyObject, (object Value, BaseValueSourceInternal Source)>? GetReadOnlyValueGetter(DependencyProperty property) =>
        property.ReadOnly ? property.GetMetadata(GetType()).ReadOnlyValueGetter : null;

    /// <summary>Reads mutable property state through the usual precedence and expression paths.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The effective value.</returns>
    private object? ReadMutableEffectiveValue(DependencyProperty property)
    {
        if (this is not Freezable { IsGraphOperationActive: true })
        {
            ReadLocalExpression(property)?.RefreshValueBeforeRead();
        }

        if (TryReadDeferredPreviousValue(property, out var previous))
        {
            return previous;
        }

        if (TryReadInitialPendingExpression(property, out var pending))
        {
            return pending;
        }

        return ReadCurrentValueModifier(property) is { Deferred: { } state } deferred &&
            (state.Factory is not null || state.IsResolvedUnset)
            ? MaterializeDeferredCurrentValue(property, deferred)
            : ReadStoredOrInheritedParentValue(property);
    }

    /// <summary>Preserves historical delivery and restores the enclosing delivery even after callback failure.</summary>
    /// <param name="change">The actual accepted changed value.</param>
    /// <param name="phase">The exact accepting publication, independent of its later validity.</param>
    private void NotifyAcceptedFrameworkMetadata(DependencyPropertyChangedEventArgs change, ValuePublicationPhase? phase)
    {
        var previous = _deliveringFrameworkNotification;
        _deliveringFrameworkNotification = phase;
        try
        {
            change.Property.GetMetadata(GetType()).PropertyChangedCallback?.Invoke(this, change);
        }
        finally
        {
            _deliveringFrameworkNotification = previous;
        }
    }
}
