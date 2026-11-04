// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides the owner boundary between effective storage acceptance and reactive delivery.</summary>
public partial class DependencyObject
{
    /// <summary>Gets whether this framework owner currently delegates inherited values to an actual parent.</summary>
    internal virtual bool HasFrameworkInheritanceParent => false;

    /// <summary>Gets whether native content ownership preserves modifiers applied to inherited bases.</summary>
    internal virtual bool PreservesInheritedModifiers => false;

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
                RecordAcceptedPropertyState(property, phase);
                UpdateCloneEntry(property);
                AcceptInheritedPublicationState(property, phase);
                phase.InheritedSourceChanged = phase.ResolvedSource is { } source && source.Source != phase.PreviousBaseSource && property.GetMetadata(GetType()).IsInherited;
                phase.FrameworkCoercion?.RecordAcceptance();
                break;
            }
        }

        OnPropertyStorageAccepted(storage, previous, current);
    }

    /// <summary>Retains accepted constraints and source certificates without manufacturing raw local assignments.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="phase">The actual accepting preparation and selected source.</param>
    private void RecordAcceptedPropertyState(DependencyProperty property, ValuePublicationPhase phase)
    {
        var coerced = phase.HasMetadataCoercion;
        var source = phase.ResolvedSource;
        if (!coerced && source is null && (_localValues is not CurrentValueStorage existing ||
            (!existing.HasMetadataCoercion(property) && !existing.TryReadAcceptedSource(property, out _))))
        {
            return;
        }

        var storage = CreateAcceptanceStorage(IsSealed);
        storage.SetMetadataCoercion(property, coerced);
        storage.SetAcceptedSource(property, source);
        RetainStyleBase(property, phase, storage);
        if (!storage.IsSelfInheritanceParent && ShouldOwnInheritedStorage(property, phase, storage))
        {
            ImportInheritedParentSnapshot(property);
            storage.IsSelfInheritanceParent = true;
        }

        Volatile.Write(ref _localValues, storage);
    }

    /// <summary>Matches native sticky inherited-storage promotion using only actual accepted source and modifier state.</summary>
    /// <param name="property">The accepted property.</param>
    /// <param name="phase">The accepting source certificate.</param>
    /// <param name="storage">The exclusively owned accepted storage.</param>
    /// <returns>Whether this acceptance establishes self-owned inherited storage.</returns>
    private bool ShouldOwnInheritedStorage(DependencyProperty property, ValuePublicationPhase phase, CurrentValueStorage storage)
    {
        if (!property.GetMetadata(GetType()).IsInherited || phase.ResolvedSource is not { } source)
        {
            return false;
        }

        var modified = phase.HasMetadataCoercion || ReadSnapshotCurrentValueModifier(property, storage) is not null || TryReadAnimationOutput(property, out _);
        return source.Source == BaseValueSourceInternal.Inherited
            ? OwnsInheritedModifier(property, phase) && modified
            : source.Source != BaseValueSourceInternal.Default || modified;
    }

    /// <summary>Checks native content ownership or a retained child edge before promoting an inherited modifier.</summary>
    /// <param name="property">The accepting inherited identity.</param>
    /// <param name="phase">The exact accepting publication.</param>
    /// <returns>Whether a modifier must establish self-owned inherited storage.</returns>
    private bool OwnsInheritedModifier(DependencyProperty property, ValuePublicationPhase phase) =>
        phase.AcceptedRawPriority == ExpressionValuePriority.Inherited || PreservesInheritedModifier(property, phase);

    /// <summary>Checks whether content ownership or retained ancestry preserves an inherited candidate's modifier.</summary>
    /// <param name="property">The inherited candidate identity.</param>
    /// <param name="phase">The exact accepting publication and prepared modifier composition.</param>
    /// <returns>Whether native storage must preserve the prepared modifier.</returns>
    private bool PreservesInheritedModifier(DependencyProperty property, ValuePublicationPhase phase) =>
        PreservesRetainedChildModifier(property) ||
        (PreservesInheritedModifiers && phase.HasMetadataCoercion && phase.Candidate is { HasCurrent: false, BaseReference: null });

    /// <summary>Preserves native inherited reads independently of a prepared current-value notification.</summary>
    /// <param name="property">The accepting property.</param>
    /// <param name="value">The prepared notification value.</param>
    /// <param name="phase">The exact accepting attempt.</param>
    /// <returns>The actual value stored by this owner, which can remain its inherited base.</returns>
    private object? SelectAcceptedStorageValue(DependencyProperty property, object? value, ValuePublicationPhase? phase)
    {
        if (phase?.Candidate is not { IsCurrent: true } candidate ||
            phase.ResolvedSource is not { Source: BaseValueSourceInternal.Inherited } ||
            !property.GetMetadata(GetType()).IsInherited || !HasFrameworkInheritanceParent ||
            PreservesInheritedModifier(property, phase) ||
            (_localValues is CurrentValueStorage storage && storage.IsSelfInheritanceParent))
        {
            return value;
        }

        candidate.HasCurrent = false;
        candidate.Coerced = false;
        phase.HasMetadataCoercion = false;
        return candidate.RawBase;
    }
}
