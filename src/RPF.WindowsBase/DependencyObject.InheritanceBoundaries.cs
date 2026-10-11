// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Preserves accepted inherited entries when initialization introduces a boundary.</summary>
public partial class DependencyObject
{
    /// <summary>Retains an already synchronized child edge before its parent introduces a SkipNow boundary.</summary>
    /// <param name="parent">The parent whose initialization behavior is changing.</param>
    internal void CaptureRetainedChildBoundary(DependencyObject parent)
    {
        VerifyMutationAccess();
        if (!ReferenceEquals(ValueSourceInheritanceParent, parent) || _inheritedParentState is not { } state ||
            (state.DirectBoundary & InheritanceBoundaryFlags.SkipNow) != 0 || state.RetainedChildBoundary is not null)
        {
            return;
        }

        state.RetainedChildBoundary = new(parent, state.Parent, state.Route) { IsCapturing = true };
        CaptureInheritedBoundaryValues();
        state.RetainedChildBoundary = state.RetainedChildBoundary with { IsCapturing = false };
    }

    /// <summary>Checks whether retained child inheritance needs its descendants' compressed routes refreshed.</summary>
    /// <returns>Whether a frozen preexisting child edge owns retained inheritance.</returns>
    internal bool HasFrozenChildBoundary() => _inheritedParentState?.RetainedChildBoundary is { IsFrozen: true };

    /// <summary>Preserves a detached boundary's original direct alias without publishing a descendant change.</summary>
    /// <param name="property">The inherited property being refreshed.</param>
    /// <returns>Whether this property continues to borrow its original direct owner silently.</returns>
    internal bool PreservesUnnotifiedInheritedBoundaryValue(DependencyProperty property)
    {
        CaptureDetachedChildBoundary();
        return _inheritedParentState?.RetainedChildBoundary is { IsSilent: true } retained &&
            UsesIndirectInheritedStorage(property) &&
            !AllowsCapturedInheritanceBoundary(property, retained.Parent.GetType(), CaptureInheritanceBoundary(retained.Parent));
    }

    /// <summary>Captures accepted inheritance before a framework boundary changes, without invoking providers.</summary>
    internal void CaptureInheritedBoundaryValues()
    {
        VerifyMutationAccess();
        if (ValueSourceInheritanceParent is not { } structuralParent)
        {
            return;
        }

        var properties = new HashSet<DependencyProperty>();
        AddInheritedSnapshotProperties(this, properties);
        var parent = _inheritedParentState?.Parent;
        if (parent is not null)
        {
            AddInheritedSnapshotProperties(parent, properties);
        }

        Dictionary<DependencyProperty, InheritedParentSnapshot>? snapshots = null;
        foreach (var property in properties)
        {
            if (TryCaptureBoundarySnapshot(property, structuralParent, parent, out var snapshot))
            {
                (snapshots ??= [])[property] = snapshot;
            }
        }

        (_inheritedParentState ??= new()).ReplaceBoundaryValues(snapshots);
    }

    /// <summary>Checks whether a newly blocked edge retains this property's accepted inherited entry.</summary>
    /// <param name="property">The inherited property identity.</param>
    /// <returns>Whether framework refresh must preserve the entry.</returns>
    internal bool HasRetainedBoundaryValue(DependencyProperty property) => TryReadRetainedBoundarySnapshot(property, out _);

    /// <summary>Checks whether this owner's own boundary preserves an inherited entry after detachment.</summary>
    /// <param name="property">The inherited property identity.</param>
    /// <returns>Whether the owner independently blocks ancestor inheritance for this identity.</returns>
    internal virtual bool RetainsInheritedBoundaryValueWithoutParent(DependencyProperty property) => false;

    /// <summary>Checks whether an owner provides a stable compressed inheritance endpoint.</summary>
    /// <param name="parent">The proposed endpoint.</param>
    /// <returns>Whether the owner has independent accepted inheritance.</returns>
    private static bool IsInheritedRouteOwner(DependencyObject parent) =>
        parent._localValues is CurrentValueStorage { IsSelfInheritanceParent: true } || parent._inheritedParentState?.RetainedChildBoundary is not null;

    /// <summary>Checks whether the boundary still borrows its original accepted ancestor.</summary>
    /// <param name="parent">The current boundary owner.</param>
    /// <param name="retained">The original route.</param>
    /// <returns>Whether the compressed ancestor remains authoritative.</returns>
    private static bool RetainsOriginalAncestor(DependencyObject parent, RetainedChildBoundary retained) =>
        parent._localValues is not CurrentValueStorage { IsSelfInheritanceParent: true } &&
        ReferenceEquals(parent._inheritedParentState?.Parent, retained.Ancestor);

    /// <summary>Checks whether a self-owned boundary still publishes an unmodified inherited identity.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="parent">The original direct ancestor.</param>
    /// <returns>Whether the property's accepted source still comes from above the boundary.</returns>
    private static bool RetainsDirectInheritedProperty(DependencyProperty property, DependencyObject parent) =>
        parent.ReadStoredBaseValueSource(property) is BaseValueSourceInternal.Default or BaseValueSourceInternal.Inherited &&
        !parent.HasValueAboveInheritance(property) && !parent.HasAcceptedInheritanceModifier(property);

    /// <summary>Allows an original alias to continue while its parent still borrows the same accepted ancestor.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="parent">The actual direct parent.</param>
    /// <returns>Whether the original unblocked edge still supplies this property.</returns>
    private bool CanReadRetainedChildBoundary(DependencyProperty property, DependencyObject parent) =>
        _inheritedParentState?.RetainedChildBoundary is { IsFrozen: false, IsSilent: false } retained && ReferenceEquals(retained.Parent, parent) &&
        !retained.IsPropertyRetired(property) &&
        (retained.IsCapturing || !ReferenceEquals(retained.Ancestor, parent) || RetainsDirectInheritedProperty(property, parent)) &&
        AllowsCapturedInheritanceBoundary(property, parent.GetType(), CaptureInheritanceBoundary(parent) & ~InheritanceBoundaryFlags.SkipNow);

    /// <summary>Checks whether a current modifier belongs to an identity retained across a blocked child edge.</summary>
    /// <param name="property">The current identity.</param>
    /// <returns>Whether native retained inheritance must preserve the accepted child modifier.</returns>
    private bool PreservesRetainedChildModifier(DependencyProperty property) =>
        _inheritedParentState?.RetainedChildBoundary is { IsSilent: false } retained && !retained.IsPropertyRetired(property) &&
        !AllowsCapturedInheritanceBoundary(property, retained.Parent.GetType(), CaptureInheritanceBoundary(retained.Parent));

    /// <summary>Freezes the last original ancestor contribution when an initialization boundary stops borrowing it.</summary>
    /// <param name="parent">The current immediate parent.</param>
    /// <param name="boundary">The currently observed direct edge restrictions.</param>
    private void SynchronizeRetainedChildBoundary(DependencyObject parent, InheritanceBoundaryFlags boundary)
    {
        if (_inheritedParentState?.RetainedChildBoundary is not { } retained)
        {
            return;
        }

        if (!ReferenceEquals(retained.Parent, parent) || (boundary & InheritanceBoundaryFlags.SkipNow) == 0)
        {
            _inheritedParentState.RetainedChildBoundary = null;
            return;
        }

        if (retained.IsFrozen || retained.IsSilent || ReferenceEquals(retained.Ancestor, parent) || RetainsOriginalAncestor(parent, retained))
        {
            return;
        }

        FreezeRetainedChildBoundary(retained, boundary);
        _inheritedParentState.RetainedChildBoundary = retained with { IsFrozen = true };
    }

    /// <summary>Clears retained edge ownership after the actual child is detached.</summary>
    private void ClearRetainedChildBoundary()
    {
        if (_inheritedParentState?.RetainedChildBoundary is null)
        {
            return;
        }

        _inheritedParentState.RetainedChildBoundary = null;
        _inheritedParentState.ReplaceBoundaryValues(null);
    }

    /// <summary>Recognizes an original direct alias left intact by a detached owner's initialization change.</summary>
    private void CaptureDetachedChildBoundary()
    {
        if (_inheritedParentState is not { RetainedChildBoundary: null, Parent: { } ancestor } state ||
            ValueSourceInheritanceParent is not { } parent || !ReferenceEquals(ancestor, parent) ||
            (state.DirectBoundary & InheritanceBoundaryFlags.SkipNow) != 0 ||
            (CaptureInheritanceBoundary(parent) & InheritanceBoundaryFlags.SkipNow) == 0 || parent.HasFrameworkInheritanceParent)
        {
            return;
        }

        var preservesCache = UsesCachedDetachedBoundaryInheritance;
        if (preservesCache)
        {
            CaptureDetachedBoundarySnapshots();
        }

        state.RetainedChildBoundary = new(parent, ancestor, state.Route) { IsSilent = !preservesCache, IsFrozen = preservesCache };
    }

    /// <summary>Captures a detached child edge before a mutation selects an inherited base.</summary>
    /// <param name="property">The mutation identity.</param>
    private void CaptureDetachedInheritedChildBoundary(DependencyProperty property)
    {
        if (!property.GetMetadata(GetType()).IsInherited)
        {
            return;
        }

        CaptureDetachedChildBoundary();
    }

    /// <summary>Freezes a content owner's previously accepted inherited cache without reading its changed parent.</summary>
    private void CaptureDetachedBoundarySnapshots()
    {
        var properties = new HashSet<DependencyProperty>();
        AddInheritedSnapshotProperties(this, properties);
        Dictionary<DependencyProperty, InheritedParentSnapshot>? snapshots = null;
        foreach (var property in properties)
        {
            var snapshot = CaptureDetachedBoundaryBaseSnapshot(property);
            if (snapshot.Contribution == InheritanceContribution.Absent)
            {
                continue;
            }

            (snapshots ??= [])[property] = snapshot;
        }

        _inheritedParentState!.ReplaceBoundaryValues(snapshots);
    }

    /// <summary>Retains an inherited coercion base independently of its owner's accepted effective modifier.</summary>
    /// <param name="property">The inherited identity being detached from its live alias.</param>
    /// <returns>The accepted raw inherited base, or ordinary accepted inherited history.</returns>
    private InheritedParentSnapshot CaptureDetachedBoundaryBaseSnapshot(DependencyProperty property) =>
        ReadStoredBaseValueSource(property) == BaseValueSourceInternal.Inherited &&
        ReadCurrentValueModifier(property) is { Coerced.BaseReference: null, Entry: { HasCurrent: false } entry }
            ? new(InheritanceContribution.Present, entry.RawBase)
            : CaptureAcceptedInheritedSnapshot(property);

    /// <summary>Restores the original compressed alias while its boundary continues to borrow it.</summary>
    /// <param name="parent">The actual direct parent.</param>
    /// <returns>Whether the retained route was restored.</returns>
    private bool RestoreRetainedChildBoundaryRoute(DependencyObject parent)
    {
        if (_inheritedParentState?.RetainedChildBoundary is not { IsFrozen: false } retained || !ReferenceEquals(retained.Parent, parent))
        {
            return false;
        }

        _inheritedParentState.DirectBoundary &= ~InheritanceBoundaryFlags.SkipNow;
        _inheritedParentState.Parent = retained.Ancestor;
        _inheritedParentState.Route = retained.Route;
        return true;
    }

    /// <summary>Copies accepted original ancestor entries without invoking application value providers.</summary>
    /// <param name="retained">The original accepted route.</param>
    /// <param name="boundary">The current direct edge restrictions.</param>
    private void FreezeRetainedChildBoundary(RetainedChildBoundary retained, InheritanceBoundaryFlags boundary)
    {
        if (retained.Ancestor is not { } ancestor)
        {
            return;
        }

        var properties = new HashSet<DependencyProperty>();
        AddInheritedSnapshotProperties(this, properties);
        AddInheritedSnapshotProperties(ancestor, properties);
        Dictionary<DependencyProperty, InheritedParentSnapshot>? snapshots = null;
        foreach (var property in properties)
        {
            if (AllowsCapturedInheritanceBoundary(property, retained.Parent.GetType(), boundary) || !AllowsInheritedRoute(property, retained.Route))
            {
                continue;
            }

            var snapshot = ancestor.CaptureAcceptedInheritedSnapshot(property);
            if (snapshot.Contribution == InheritanceContribution.Absent)
            {
                continue;
            }

            (snapshots ??= [])[property] = snapshot;
        }

        _inheritedParentState!.ReplaceBoundaryValues(snapshots);
    }

    /// <summary>Checks attached edge restrictions or the detached owner's independent boundary.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>Whether inheritance remains blocked.</returns>
    private bool IsRetainedBoundaryBlocked(DependencyProperty property) => ValueSourceInheritanceParent is { } parent
        ? !CanInheritFromParent(property, parent)
        : RetainsInheritedBoundaryValueWithoutParent(property);

    /// <summary>Captures one accepted entry without entering an application value provider.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="structuralParent">The immediate inheritance parent.</param>
    /// <param name="parent">The compressed accepted ancestor.</param>
    /// <param name="snapshot">The accepted entry.</param>
    /// <returns>Whether an inherited entry needs preservation.</returns>
    private bool TryCaptureBoundarySnapshot(DependencyProperty property, DependencyObject structuralParent, DependencyObject? parent, out InheritedParentSnapshot snapshot)
    {
        if (TryReadRetainedBoundarySnapshot(property, out snapshot))
        {
            return true;
        }

        if (!CanInheritFromParent(property, structuralParent) || HasValueAboveInheritance(property) || HasAcceptedInheritanceModifier(property))
        {
            return false;
        }

        snapshot = UsesIndirectInheritedStorage(property) && parent is not null && AllowsInheritedRoute(property, _inheritedParentState!.Route)
            ? parent.CaptureAcceptedInheritedSnapshot(property)
            : CaptureAcceptedInheritedSnapshot(property);
        return snapshot.Contribution != InheritanceContribution.Absent;
    }

    /// <summary>Retires cached inherited identities only after an effective value is accepted.</summary>
    /// <param name="property">The accepted identity.</param>
    private void RetireInheritedSnapshots(DependencyProperty property)
    {
        RetireBlockedChildBoundaryValue(property);
        if (HasBoundarySnapshotIdentity(property) && IsRetainedBoundaryBlocked(property) && !HasIndependentRetainedChildSource(property))
        {
            return;
        }

        _ = _inheritedParentState?.BoundaryValues?.Remove(property);
        _ = _inheritedParentState?.PromotedValues?.Remove(property);
        UpdateRetainedDirectBoundarySnapshot(property);
    }

    /// <summary>Refreshes a direct self-owned boundary's cached inherited identity after actual child acceptance.</summary>
    /// <param name="property">The accepted inherited identity.</param>
    private void UpdateRetainedDirectBoundarySnapshot(DependencyProperty property)
    {
        if (_inheritedParentState?.RetainedChildBoundary is not { IsFrozen: false, IsSilent: false } retained ||
            retained.IsPropertyRetired(property) || !ReferenceEquals(retained.Ancestor, retained.Parent) ||
            !RetainsDirectInheritedProperty(property, retained.Parent))
        {
            return;
        }

        var snapshot = CaptureAcceptedInheritedSnapshot(property);
        _inheritedParentState.SetBoundaryValue(property, snapshot);
    }

    /// <summary>Retires one blocked direct alias after its child accepts an independent source.</summary>
    /// <param name="property">The accepted identity.</param>
    private void RetireBlockedChildBoundaryValue(DependencyProperty property)
    {
        if (property.GetMetadata(GetType()).IsInherited)
        {
            CaptureDetachedChildBoundary();
        }

        if (_inheritedParentState?.RetainedChildBoundary is not { } retained || !HasIndependentRetainedChildSource(property) ||
            AllowsCapturedInheritanceBoundary(property, retained.Parent.GetType(), CaptureInheritanceBoundary(retained.Parent)))
        {
            return;
        }

        retained.RetireProperty(property);
        _ = _inheritedValues?.Remove(property);
    }

    /// <summary>Checks accepted child precedence and explicit current modifiers without treating inherited coercion as a new source.</summary>
    /// <param name="property">The accepted identity.</param>
    /// <returns>Whether an independent child source supersedes the original retained alias.</returns>
    private bool HasIndependentRetainedChildSource(DependencyProperty property) =>
        HasValueAboveInheritance(property) ||
        (_localValues is CurrentValueStorage storage && ReadSnapshotCurrentValueModifier(property, storage) is { } modifier &&
            (UsesCurrentBaseInput(modifier) || modifier.Entry is { HasCurrent: true }));

    /// <summary>Projects an opaque retained reference only on demand and preserves a reentrant successor.</summary>
    /// <param name="property">The retained identity.</param>
    /// <param name="snapshot">The previously accepted entry.</param>
    /// <param name="rawBase">Whether resolution is selecting the raw base below accepted metadata coercion.</param>
    /// <returns>The retained value or its authoritative successor.</returns>
    private object? ResolveRetainedBoundaryValue(DependencyProperty property, InheritedParentSnapshot snapshot, bool rawBase = false)
    {
        if (snapshot.Contribution == InheritanceContribution.Absent)
        {
            return property.GetMetadata(GetType()).ResolveDefault(this, property);
        }

        if (snapshot.Value is not DeferredPropertyValue reference)
        {
            return snapshot.Value;
        }

        var value = ResolveImportedInheritedValue(property, reference);
        var retained = rawBase
            ? TryReadRetainedBoundaryBaseSnapshot(property, out var current)
            : TryReadRetainedBoundarySnapshot(property, out current);
        if (!retained || !ReferenceEquals(current.Value, reference))
        {
            return rawBase ? ResolveValue(property) : GetValue(property);
        }

        _inheritedParentState!.BoundaryValues![property] = new(current.Contribution, value);
        return value;
    }

    /// <summary>Reads accepted history without demanding an opaque inherited producer.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="snapshot">The accepted retained history.</param>
    /// <returns>The metadata default for accepted absence, or the opaque accepted value.</returns>
    private object? ReadRetainedBoundaryPreviousValue(DependencyProperty property, InheritedParentSnapshot snapshot) =>
        snapshot.Contribution == InheritanceContribution.Absent
            ? property.GetMetadata(GetType()).ResolveDefault(this, property)
            : snapshot.Value;

    /// <summary>Reads retained inheritance only while ordinary higher precedence sources remain absent.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="snapshot">The accepted inherited identity.</param>
    /// <returns>Whether a blocked immediate edge preserves this identity.</returns>
    private bool TryReadRetainedBoundarySnapshot(DependencyProperty property, out InheritedParentSnapshot snapshot)
    {
        if (TryReadBoundarySnapshot(property, out snapshot) && IsRetainedBoundaryBlocked(property))
        {
            return true;
        }

        snapshot = default;
        return false;
    }

    /// <summary>Reads the retained raw inherited base even when metadata coercion modifies its effective entry.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="snapshot">The retained raw base.</param>
    /// <returns>Whether a blocked edge still owns this unretired inherited base.</returns>
    private bool TryReadRetainedBoundaryBaseSnapshot(DependencyProperty property, out InheritedParentSnapshot snapshot)
    {
        snapshot = default;
        return !HasIndependentRetainedChildSource(property) &&
            _inheritedParentState?.RetainedChildBoundary?.IsPropertyRetired(property) != true &&
            _inheritedParentState?.BoundaryValues?.TryGetValue(property, out snapshot) == true &&
            IsRetainedBoundaryBlocked(property);
    }

    /// <summary>Reads a boundary snapshot's accepted history even while the boundary is being reopened.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="snapshot">The prior accepted inherited identity.</param>
    /// <returns>Whether higher precedence acceptance has left this snapshot authoritative.</returns>
    private bool TryReadBoundarySnapshot(DependencyProperty property, out InheritedParentSnapshot snapshot)
    {
        snapshot = default;
        if (!HasBoundarySnapshotIdentity(property) || !HasUnmodifiedInheritedBoundarySource(property))
        {
            return false;
        }

        if (_inheritedParentState?.BoundaryValues?.TryGetValue(property, out snapshot) == true)
        {
            return true;
        }

        snapshot = default;
        return _inheritedParentState?.RetainedChildBoundary?.IsPropertyRetired(property) == true;
    }

    /// <summary>Rejects owners without retained history before inspecting precedence or framework ancestry.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>Whether a retained value or explicit absence exists for this identity.</returns>
    private bool HasBoundarySnapshotIdentity(DependencyProperty property) =>
        _inheritedParentState?.BoundaryValues?.ContainsKey(property) == true ||
        _inheritedParentState?.RetainedChildBoundary?.IsPropertyRetired(property) == true;

    /// <summary>Checks whether higher accepted sources leave a retained inherited entry authoritative.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>Whether inherited or default storage remains unmodified.</returns>
    private bool HasUnmodifiedInheritedBoundarySource(DependencyProperty property) =>
        !HasValueAboveInheritance(property) && !HasAcceptedInheritanceModifier(property) &&
        ReadStoredBaseValueSource(property) is BaseValueSourceInternal.Default or BaseValueSourceInternal.Inherited;

    /// <summary>Invalidates a boundary's cached inherited entry through the ordinary effective publication pipeline.</summary>
    /// <param name="property">The cleared identity.</param>
    /// <returns>Whether a retained inherited entry handled this clear.</returns>
    private bool TryClearRetainedBoundaryValue(DependencyProperty property)
    {
        CaptureDetachedChildBoundary();
        if (TryClearSilentRetainedBoundaryValue(property))
        {
            return true;
        }

        if (TryClearRetainedCurrentBoundaryValue(property))
        {
            return true;
        }

        if (!TryReadRetainedBoundarySnapshot(property, out var snapshot))
        {
            return false;
        }

        if (snapshot.Contribution == InheritanceContribution.Absent)
        {
            return true;
        }

        using var phase = BeginValuePublication(property);
        InvalidateInheritedValueRequest(property);
        InvalidateOlderValuePublications(property, phase);
        PromoteClearedBoundaryOwner(property);
        _inheritedParentState!.RetainedChildBoundary?.RetireProperty(property);
        _ = _inheritedParentState!.BoundaryValues!.Remove(property);
        _ = _inheritedParentState.PromotedValues?.Remove(property);
        _ = _inheritedValues?.Remove(property);
        var value = ResolveValue(property, phase);
        UpdateEffectiveValue(property, value, snapshot.Value, new(Phase: phase));
        return true;
    }

    /// <summary>Publishes a silent alias's clear transition while leaving its borrowed getter identity intact.</summary>
    /// <param name="property">The cleared inherited identity.</param>
    /// <returns>Whether an unretired silent child edge handled the clear.</returns>
    private bool TryClearSilentRetainedBoundaryValue(DependencyProperty property)
    {
        if (_inheritedParentState?.RetainedChildBoundary is not { IsSilent: true } retained ||
            retained.IsPropertyRetired(property) || HasIndependentRetainedChildSource(property) ||
            !IsRetainedBoundaryBlocked(property))
        {
            return false;
        }

        using var phase = BeginValuePublication(property);
        var previous = GetValue(property);
        InvalidateInheritedValueRequest(property);
        InvalidateOlderValuePublications(property, phase);
        phase.ResolvedSource = new(BaseValueSourceInternal.Default, false);
        var cleared = property.GetMetadata(GetType()).ResolveDefault(this, property);
        UpdateEffectiveValue(property, cleared, previous, new(Phase: phase));
        return true;
    }

    /// <summary>Preserves an accepted inherited current value as the old notification identity before clearing its modifier.</summary>
    /// <param name="property">The cleared inherited identity.</param>
    /// <returns>Whether an inherited modifier on a retained child edge handled this clear.</returns>
    private bool TryClearRetainedCurrentBoundaryValue(DependencyProperty property)
    {
        if (_inheritedParentState?.RetainedChildBoundary?.IsPropertyRetired(property) != true ||
            ReadStoredBaseValueSource(property) != BaseValueSourceInternal.Inherited ||
            ReadCurrentValueModifier(property) is not { } modifier)
        {
            return false;
        }

        using var phase = BeginValuePublication(property);
        var previous = modifier.Deferred is { Factory: not null } deferred
            ? deferred.Reference
            : ReadCurrentPublicationPreviousValue(property);
        var source = CaptureCurrentValueSource();
        RetireCurrentValueSource(property, ExpressionValuePriority.Local, source);
        InvalidateOlderValuePublications(property, phase);
        InvalidateExpressionValueRequest(property, ExpressionValuePriority.Local);
        InvalidateInheritedValueRequest(property);
        var value = ResolveValue(property, phase);
        UpdateEffectiveValue(property, value, previous, new(Phase: phase));
        return true;
    }

    /// <summary>Owns the cleared inherited entry independently of its formerly compressed ancestor.</summary>
    /// <param name="property">The cleared inherited identity.</param>
    private void PromoteClearedBoundaryOwner(DependencyProperty property)
    {
        var storage = CreateAcceptanceStorage(IsSealed);
        if (storage.IsSelfInheritanceParent)
        {
            return;
        }

        ImportInheritedParentSnapshot(property);
        storage.IsSelfInheritanceParent = true;
        Volatile.Write(ref _localValues, storage);
    }

    /// <summary>Preserves the original compressed alias on an edge established before a SkipNow boundary.</summary>
    /// <param name="Parent">The actual direct parent at admission.</param>
    /// <param name="Ancestor">The original compressed accepted ancestor.</param>
    /// <param name="Route">The original boundary route to that ancestor.</param>
    private sealed record RetainedChildBoundary(DependencyObject Parent, DependencyObject? Ancestor, InheritedParentRoute? Route)
    {
        /// <summary>Stores only identities superseded by an independent child acceptance.</summary>
        private HashSet<DependencyProperty>? _retiredProperties;

        /// <summary>Gets whether an ancestor transition retired the live alias.</summary>
        internal bool IsFrozen { get; init; }

        /// <summary>Gets whether the direct alias follows a detached owner without descendant publication.</summary>
        internal bool IsSilent { get; init; }

        /// <summary>Gets whether the original unblocked edge is undergoing its callback-free accepted-entry capture.</summary>
        internal bool IsCapturing { get; init; }

        /// <summary>Checks whether an independent child source retired the original alias for this identity.</summary>
        /// <param name="property">The inherited identity.</param>
        /// <returns>Whether this identity can no longer use the original edge.</returns>
        internal bool IsPropertyRetired(DependencyProperty property) => _retiredProperties?.Contains(property) == true;

        /// <summary>Retires one original inherited alias after an independent child source is accepted.</summary>
        /// <param name="property">The accepted identity.</param>
        internal void RetireProperty(DependencyProperty property) => _ = (_retiredProperties ??= []).Add(property);
    }
}
