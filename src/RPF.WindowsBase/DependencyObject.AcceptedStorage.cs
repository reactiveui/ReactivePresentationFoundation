// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides the owner boundary between effective storage acceptance and reactive delivery.</summary>
public partial class DependencyObject
{
    /// <summary>Receives an actual write to this owner's effective store before post-storage Core equality or reactive delivery.</summary>
    /// <param name="storage">The exact Core property key; compare by reference with the dependency property's Storage.</param>
    /// <param name="previous">The actual stored value immediately before acceptance, or the Core default when storage was absent.</param>
    /// <param name="current">The accepted value, which is already readable from the store.</param>
    /// <remarks>
    /// This trusted hook must not throw, reenter, or invoke application code. It runs for equal assignments and initialization too;
    /// it is not a property-change notification or a certificate of changed logical content. Initialization's previous value is
    /// the Core default, not a reevaluated dependency-property value. No callback runs merely because the store is constructed.
    /// Dependency-property preparation can invoke application equality before storage acceptance.
    /// </remarks>
    internal virtual void OnPropertyStorageAccepted(object storage, object? previous, object? current)
    {
    }

    /// <summary>Records only a prepared effective write at Core's actual acceptance boundary.</summary>
    /// <param name="storage">The sealed Core property identity.</param>
    /// <param name="previous">The previous stored value.</param>
    /// <param name="current">The newly accepted stored value.</param>
    private void AcceptPropertyStorage(object storage, object? previous, object? current)
    {
        for (var phase = _activePublicationPhase; phase is not null; phase = phase.Previous)
        {
            if (phase.AcceptsMetadataCoercion && ReferenceEquals(phase.Owner, this) &&
                phase.Property is { } property && ReferenceEquals(property.Storage, storage))
            {
                phase.AcceptsMetadataCoercion = false;
                RecordAcceptedPropertyState(property, phase.HasMetadataCoercion, phase.ExpressionKind == LocalExpressionPublication);
                break;
            }
        }

        OnPropertyStorageAccepted(storage, previous, current);
    }

    /// <summary>Retains accepted constraints and source certificates without manufacturing raw local assignments.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="coerced">Whether the actual accepted preparation constrained its input.</param>
    /// <param name="localExpression">Whether this actual write belongs to a local expression publication.</param>
    private void RecordAcceptedPropertyState(DependencyProperty property, bool coerced, bool localExpression)
    {
        if (!coerced && !localExpression && (_localValues is not CurrentValueStorage existing ||
            (!existing.HasMetadataCoercion(property) && !existing.HasAcceptedLocalExpression(property))))
        {
            return;
        }

        var storage = CreateAcceptanceStorage(IsSealed);
        storage.SetMetadataCoercion(property, coerced);
        storage.SetAcceptedLocalExpression(property, localExpression);
        Volatile.Write(ref _localValues, storage);
    }
}
