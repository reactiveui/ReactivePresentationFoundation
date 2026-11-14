// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using InheritedValueContext = (ulong ParentVersion, ulong RequestVersion, ulong SourceVersion);

namespace System.Windows;

/// <summary>Retains native inherited-parent aliases separately from effective value publication.</summary>
public partial class DependencyObject
{
    /// <summary>Limits inherited old-value snapshots to the exact child currently being refreshed.</summary>
    [ThreadStatic]
    private static InheritedChildRefresh? _inheritedChildRefresh;

    /// <summary>Retains the original inherited route throughout one complete framework context refresh.</summary>
    [ThreadStatic]
    private static InheritedRouteSynchronization? _inheritedRouteSynchronization;

    /// <summary>Rejects recursion through the exact imported deferred reference currently being demanded.</summary>
    [ThreadStatic]
    private static InheritedDeferredRead? _inheritedDeferredRead;

    /// <summary>Retains accepted identities throughout explicit framework subtree refreshes.</summary>
    [ThreadStatic]
    private static InheritedPropagationScope? _inheritedPropagationScope;

    /// <summary>Allocates native inherited-route state only for owners which actually synchronize a framework context.</summary>
    private InheritedParentState? _inheritedParentState;

    /// <summary>Captures accepted publication history independently of pooled publication frames.</summary>
    /// <returns>The lexical framework refresh scope.</returns>
    internal InheritedPropagationScope BeginInheritedPropagationScope()
    {
        var scope = new InheritedPropagationScope(this, _inheritedPropagationScope);
        _inheritedPropagationScope = scope;
        return scope;
    }

    /// <summary>Rejects an inherited refresh whose parent stopped during native notification.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>Whether the parent still permits this explicit descendant refresh.</returns>
    internal bool CanRefreshInheritedProperty(DependencyProperty property) =>
        _inheritedChildRefresh is not { } refresh || !ReferenceEquals(refresh.Child, this) || refresh.CanRefresh(property);

    /// <summary>Checks imported accepted inheritance without requiring a Core storage entry or resolving its value.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>Whether sticky self inheritance owns an imported accepted snapshot.</returns>
    internal bool HasPromotedInheritedValue(DependencyProperty property) => TryReadPromotedInheritedSnapshot(property, out _);

    /// <summary>Checks whether an explicit refresh will propagate this owner's source transition itself.</summary>
    /// <returns>Whether this owner has an enclosing explicit inherited refresh.</returns>
    internal bool HasInheritedPropagationScope()
    {
        for (var scope = _inheritedPropagationScope; scope is not null; scope = scope.Previous)
        {
            if (ReferenceEquals(scope.Owner, this))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a current accepted publication may continue into document children.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>Whether native notification has not failed or been superseded.</returns>
    internal bool CanPropagateCurrentInheritedValue(DependencyProperty property)
    {
        for (var phase = _activePublicationPhase; phase is not null; phase = phase.Previous)
        {
            if (phase.IsOwnedBy(this, property))
            {
                return phase.IsCurrent(this, property) &&
                    phase.InheritedPropagation is not { NativeCallbacksFailed: true };
            }
        }

        return true;
    }

    /// <summary>Captures the old native inheritance route before framework context properties are refreshed.</summary>
    /// <returns>The lexical context refresh scope.</returns>
    internal IDisposable BeginInheritedParentContextRefresh()
    {
        var scope = new InheritedRouteSynchronization(this);
        SynchronizeInheritedParentRoute();
        _inheritedRouteSynchronization = scope;
        return scope;
    }

    /// <summary>Synchronizes the native ancestor link during an actual framework inheritance refresh.</summary>
    internal void SynchronizeInheritedParentRoute()
    {
        CaptureDetachedChildBoundary();
        var parent = ValueSourceInheritanceParent;
        var state = _inheritedParentState ??= new();
        if (parent is null)
        {
            ClearRetainedChildBoundary();
            state.Parent = null;
            state.Route = null;
            state.DirectParentType = null;
            state.DirectBoundary = InheritanceBoundaryFlags.None;
            return;
        }

        var boundary = CaptureInheritanceBoundary(parent);
        SynchronizeRetainedChildBoundary(parent, boundary);
        var parentType = parent.GetType();
        state.DirectParentType = parentType;
        state.DirectBoundary = boundary;
        if (RestoreRetainedChildBoundaryRoute(parent))
        {
            return;
        }

        var isSelfParent = IsInheritedRouteOwner(parent);
        state.Parent = isSelfParent ? parent : parent._inheritedParentState?.Parent;
        var next = isSelfParent ? null : parent._inheritedParentState?.Route;
        if (state.Parent is null)
        {
            state.Route = null;
        }
        else
        {
            state.Route = boundary == InheritanceBoundaryFlags.None ? next : new(this, parentType, boundary, next);
        }
    }

    /// <summary>Captures a parent's genuine prior accepted source for this specific child invalidation.</summary>
    /// <param name="child">The actual still-owned child.</param>
    /// <param name="property">The inherited identity being invalidated.</param>
    /// <returns>The lexical child refresh scope, or null for owned or uncertified storage.</returns>
    internal IDisposable? BeginInheritedChildRefresh(DependencyObject child, DependencyProperty? property)
    {
        if (!ReferenceEquals(child.ValueSourceInheritanceParent, this))
        {
            return null;
        }

        for (var phase = _activePublicationPhase; property is not null && phase is not null; phase = phase.Previous)
        {
            if (phase.IsCurrent(this, property) && phase.HasAcceptedInheritedChange &&
                phase.InheritedPropagation is not { NativeCallbacksFailed: true } &&
                phase.PreviousInheritanceContribution != InheritanceContribution.Unknown)
            {
                var scope = new InheritedChildRefresh(this, child, property, phase);
                _inheritedChildRefresh = scope;
                return scope;
            }
        }

        for (var scope = _inheritedPropagationScope; scope is not null; scope = scope.Previous)
        {
            if (ReferenceEquals(scope.Owner, this))
            {
                var refresh = new InheritedChildRefresh(this, child, property, scope);
                _inheritedChildRefresh = refresh;
                return refresh;
            }
        }

        return null;
    }

    /// <summary>Resolves framework fallback through an accepted native route, excluding unsynchronized structural parents.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="value">The actual borrowed ancestor value.</param>
    /// <returns>Whether a synchronized native ancestor contributes this identity.</returns>
    internal bool TryReadFrameworkInheritedFallback(DependencyProperty property, out object? value)
    {
        if (_inheritedParentState is not null)
        {
            value = null;
            return _localValues is not CurrentValueStorage { IsSelfInheritanceParent: true } &&
                _inheritedParentState.Parent is { } inheritedParent && AllowsInheritedRoute(property, _inheritedParentState.Route) &&
                inheritedParent.TryReadInheritedValue(property, out value);
        }

        value = null;
        return ValueSourceInheritanceParent is { } structuralParent && CanInheritFromParent(property, structuralParent) &&
            structuralParent.TryReadInheritedValue(property, out value);
    }

    /// <summary>Checks the captured boundary edges retained by a synchronized compressed ancestor route.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="route">The boundary edges represented by the ancestor.</param>
    /// <returns>Whether every edge permits inheritance.</returns>
    private static bool AllowsInheritedRoute(DependencyProperty property, InheritedParentRoute? route)
    {
        for (var edge = route; edge is not null; edge = edge.Next)
        {
            if (!edge.Child.AllowsCapturedInheritanceBoundary(property, edge.ParentType, edge.Boundary))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Collects inherited identities already owned by an actual accepted store or import.</summary>
    /// <param name="owner">The actual value owner.</param>
    /// <param name="properties">The identity-only snapshot under construction.</param>
    private static void AddInheritedSnapshotProperties(DependencyObject owner, HashSet<DependencyProperty> properties)
    {
        if (owner._storedProperties is { } stored)
        {
            foreach (var property in stored)
            {
                if (property.GetMetadata(owner.GetType()).IsInherited)
                {
                    _ = properties.Add(property);
                }
            }
        }

        if (owner._inheritedParentState?.PromotedValues is { } imported)
        {
            foreach (var property in imported.Keys)
            {
                _ = properties.Add(property);
            }
        }

        if (owner._inheritedParentState?.BoundaryValues is { } retained)
        {
            foreach (var property in retained.Keys)
            {
                _ = properties.Add(property);
            }
        }
    }

    /// <summary>Checks accepted inherited ownership without evaluating an application provider.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>Whether reads delegate to the previously synchronized native ancestor.</returns>
    private bool UsesIndirectInheritedStorage(DependencyProperty property) =>
        _inheritedParentState is not null && _localValues is not CurrentValueStorage { IsSelfInheritanceParent: true } &&
        property.GetMetadata(GetType()).IsInherited &&
        ReadStoredBaseValueSource(property) is BaseValueSourceInternal.Default or BaseValueSourceInternal.Inherited;

    /// <summary>Reads a borrowed inherited value or an imported promotion snapshot without publishing a change.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="value">The current borrowed or imported effective identity.</param>
    /// <returns>Whether a native inherited route supplied the read.</returns>
    private bool TryReadInheritedParentValue(DependencyProperty property, out object? value)
    {
        if (TryReadRetainedBoundarySnapshot(property, out var retained))
        {
            value = ResolveRetainedBoundaryValue(property, retained);
            return true;
        }

        if (UsesIndirectInheritedStorage(property))
        {
            value = _inheritedParentState?.Parent is { } parent && AllowsInheritedRoute(property, _inheritedParentState.Route) &&
                parent.TryReadInheritedValue(property, out var inherited)
                ? inherited
                : property.GetMetadata(GetType()).ResolveDefault(this, property);
            return true;
        }

        if (TryReadPromotedInheritedSnapshot(property, out var snapshot))
        {
            value = snapshot.Contribution == InheritanceContribution.Absent
                ? property.GetMetadata(GetType()).ResolveDefault(this, property)
                : ResolveImportedInheritedValue(property, snapshot.Value, true);
            return true;
        }

        value = null;
        return false;
    }

    /// <summary>Reads native inherited source identity without accepting a new child source certificate.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="source">The borrowed or imported source.</param>
    /// <returns>Whether this owner currently uses an indirect or imported source.</returns>
    private bool TryReadInheritedParentSource(DependencyProperty property, out BaseValueSourceInternal source)
    {
        InheritanceContribution contribution;
        if (TryReadRetainedBoundarySnapshot(property, out var retained))
        {
            contribution = retained.Contribution;
        }
        else if (UsesIndirectInheritedStorage(property))
        {
            contribution = _inheritedParentState?.Parent is { } parent && AllowsInheritedRoute(property, _inheritedParentState.Route)
                ? parent.ReadInheritanceContribution(property)
                : InheritanceContribution.Absent;
        }
        else if (TryReadPromotedInheritedSnapshot(property, out var snapshot))
        {
            contribution = snapshot.Contribution;
        }
        else
        {
            source = default;
            return false;
        }

        source = contribution switch
        {
            InheritanceContribution.Present => BaseValueSourceInternal.Inherited,
            InheritanceContribution.Absent => BaseValueSourceInternal.Default,
            _ => BaseValueSourceInternal.Unknown,
        };
        return true;
    }

    /// <summary>Reads native aliases before initialized effective storage or ordinary fallback providers.</summary>
    /// <param name="property">The requested identity.</param>
    /// <returns>The current effective identity.</returns>
    private object? ReadStoredOrInheritedParentValue(DependencyProperty property)
    {
        if (TryReadInheritedParentValue(property, out var inherited))
        {
            return inherited;
        }

        if (HasStoredValue(property))
        {
            return _properties!.GetValue(property.Storage);
        }

        return TryGetDefaultStyleValue(property, out var value) ? value : ResolveFallbackValue(property);
    }

    /// <summary>Resolves an actual indirect inherited source in the current lexical producer.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="value">The actual borrowed value or metadata default.</param>
    /// <returns>Whether native indirect inheritance resolved this base.</returns>
    private bool TryResolveIndirectInheritedValue(DependencyProperty property, out object? value)
    {
        value = null;
        if (TryReadRetainedBoundaryBaseSnapshot(property, out var retained))
        {
            value = ResolveRetainedBoundaryValue(property, retained, rawBase: true);
            StageResolvedValueSource(property, retained.Contribution switch
            {
                InheritanceContribution.Unknown => BaseValueSourceInternal.Unknown,
                InheritanceContribution.Absent => BaseValueSourceInternal.Default,
                _ => BaseValueSourceInternal.Inherited,
            });
            return true;
        }

        if (!UsesIndirectInheritedStorage(property))
        {
            return false;
        }

        if (TryReadInheritedChildRefresh(property, out var refresh) && refresh.TryReadNext(property, out var contribution, out value))
        {
            if (contribution == InheritanceContribution.Absent)
            {
                value = property.GetMetadata(GetType()).ResolveDefault(this, property);
            }

            StageResolvedValueSource(property, contribution == InheritanceContribution.Present ? BaseValueSourceInternal.Inherited : BaseValueSourceInternal.Default);
            return true;
        }

        if (!TryReadInheritedParentValue(property, out value))
        {
            return false;
        }

        _ = TryReadInheritedParentSource(property, out var source);
        StageResolvedValueSource(property, source);
        return true;
    }

    /// <summary>Invalidates an old indirect contribution whose interrupted introduction never created a raw inherited layer.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="guardParentContext">Whether this is an actual parent-dependent clear.</param>
    /// <param name="context">The caller's exact inherited request authority.</param>
    private void RefreshMissingInheritedLayer(DependencyProperty property, bool guardParentContext, InheritedValueContext context)
    {
        if (!guardParentContext || !UsesIndirectInheritedStorage(property) ||
            !TryReadInheritedChildRefresh(property, out var refresh) ||
            !refresh.TryReadPrevious(property, out var contribution, out _) || contribution != InheritanceContribution.Present)
        {
            return;
        }

        using var phase = BeginValuePublication(property);
        var publication = new ValuePublication(GuardParentContext: true, Context: context, Phase: phase);
        var value = ResolveValue(property, phase);
        if (!CanPublishValue(property, publication) || !refresh.TryReadPrevious(property, out _, out var previous))
        {
            return;
        }

        UpdateEffectiveValue(property, value, previous, publication);
    }

    /// <summary>Retains an imported accepted deferred reference as an opaque previous value.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>The actual imported reference or null for an ordinary accepted scalar.</returns>
    private DeferredPropertyValue? ReadImportedDeferredReference(DependencyProperty property) =>
        TryReadPromotedInheritedSnapshot(property, out var snapshot) ? snapshot.Value as DeferredPropertyValue : null;

    /// <summary>Begins a demanded imported projection without allowing recursive resolution of itself.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="reference">The exact retained producer reference.</param>
    /// <returns>The lexical imported projection scope.</returns>
    private InheritedDeferredRead BeginImportedDeferredRead(DependencyProperty property, DeferredPropertyValue reference)
    {
        for (var current = _inheritedDeferredRead; current is not null; current = current.Previous)
        {
            if (ReferenceEquals(current.Owner, this) && ReferenceEquals(current.Property, property) && ReferenceEquals(current.Reference, reference))
            {
                throw new InvalidOperationException("A deferred current value cannot recursively evaluate itself.");
            }
        }

        var scope = new InheritedDeferredRead(this, property, reference);
        _inheritedDeferredRead = scope;
        return scope;
    }

    /// <summary>Retires imported opaque provenance only after a real inherited raw admission.</summary>
    /// <param name="property">The actually recorded inherited identity.</param>
    /// <param name="priority">The actually accepted raw layer priority.</param>
    private void RecordInheritedLayerSource(DependencyProperty property, ExpressionValuePriority priority)
    {
        if (priority != ExpressionValuePriority.Inherited)
        {
            return;
        }

        _ = _inheritedParentState?.UnknownImportedValues?.Remove(property);
    }

    /// <summary>Reads the retained opaque source identity of an imported raw inherited entry.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>The actual inherited source certificate or opaque imported status.</returns>
    private BaseValueSourceInternal ReadInheritedLayerSource(DependencyProperty property) =>
        _inheritedParentState?.UnknownImportedValues?.Contains(property) == true
            ? BaseValueSourceInternal.Unknown
            : BaseValueSourceInternal.Inherited;

    /// <summary>Projects an imported deferred reference only during a demanded effective or base read.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="value">The accepted scalar or opaque inherited reference.</param>
    /// <param name="effectiveRead">Whether this read must recheck the effective imported entry after callbacks.</param>
    /// <returns>The demanded effective value or a reentrant successor.</returns>
    private object? ResolveImportedInheritedValue(DependencyProperty property, object? value, bool effectiveRead = false)
    {
        if (value is not DeferredPropertyValue reference)
        {
            return value;
        }

        using var read = BeginImportedDeferredRead(property, reference);
        var projected = reference.Read();
        ValidateDeferredValueType(property, projected);
        ValidateChildAccess(projected);
        if (_inheritedValues?.TryGetValue(property, out var raw) == true && ReferenceEquals(raw, reference))
        {
            _inheritedValues[property] = projected;
        }

        if (!effectiveRead)
        {
            return projected;
        }

        if (!TryReadPromotedInheritedSnapshot(property, out var imported) || !ReferenceEquals(imported.Value, reference))
        {
            return GetValue(property);
        }

        _inheritedParentState!.PromotedValues![property] = new(imported.Contribution, projected);
        return projected;
    }

    /// <summary>Records inherited publication state after actual storage acceptance.</summary>
    /// <param name="property">The accepted identity.</param>
    /// <param name="phase">The actual accepting lexical publication.</param>
    private void AcceptInheritedPublicationState(DependencyProperty property, ValuePublicationPhase phase)
    {
        RetireInheritedSnapshots(property);
        phase.HasAcceptedInheritedChange = !phase.IsStorageInitialization && property.GetMetadata(GetType()).IsInherited;
        if (!property.GetMetadata(GetType()).IsInherited)
        {
            return;
        }

        if (_inheritedParentState?.AcceptedRevisions is { } revisions && revisions.TryGetValue(property, out var revision))
        {
            revisions[property] = unchecked(revision + 1);
        }

        if (!phase.HasAcceptedInheritedChange)
        {
            return;
        }

        phase.InheritedPropagation = CaptureInheritedPropagationCertificate(property, phase, 0);

        CaptureInheritedPropagationScope(property, phase);
    }

    /// <summary>Copies actual acceptance history into the nearest matching explicit framework scope.</summary>
    /// <param name="property">The actual accepted identity.</param>
    /// <param name="phase">The live accepting publication.</param>
    private void CaptureInheritedPropagationScope(DependencyProperty property, ValuePublicationPhase phase)
    {
        for (var scope = _inheritedPropagationScope; scope is not null; scope = scope.Previous)
        {
            if (ReferenceEquals(scope.Owner, this))
            {
                var versions = (_inheritedParentState ??= new()).AcceptedRevisions ??= [];
                _ = versions.TryGetValue(property, out var acceptedRevision);
                versions[property] = acceptedRevision;
                var certificate = CaptureInheritedPropagationCertificate(property, phase, acceptedRevision);
                scope.Record(property, certificate);
                phase.InheritedPropagation = certificate;
                break;
            }
        }
    }

    /// <summary>Copies accepted old and new identities without resolving an application value provider.</summary>
    /// <param name="property">The actual inherited identity.</param>
    /// <param name="phase">The actual accepting publication.</param>
    /// <param name="revision">The exact accepted generation.</param>
    /// <returns>The accepted notification delta independent of its publication frame.</returns>
    private InheritedPropagationCertificate CaptureInheritedPropagationCertificate(DependencyProperty property, ValuePublicationPhase phase, ulong revision) =>
        new(
            revision,
            phase.PreviousInheritanceContribution,
            phase.InheritedPreviousValue,
            ReadAcceptedInheritanceContribution(property),
            phase.InheritedNextValue,
            phase.InheritedContext,
            phase.InheritedStructuralParent);

    /// <summary>Captures the accepted old contribution immediately before an actual Core write.</summary>
    /// <param name="change">The exact pending effective identities.</param>
    /// <param name="phase">The exact owning lexical publication.</param>
    private void CaptureInheritedPublicationPrevious(DependencyPropertyChangedEventArgs change, ValuePublicationPhase? phase)
    {
        if (phase is null || !change.Property.GetMetadata(GetType()).IsInherited)
        {
            return;
        }

        phase.PreviousInheritanceContribution = ReadPreviousInheritanceContribution(change.Property);
        phase.InheritedPreviousValue = change.OldValueIdentity;
        phase.InheritedNextValue = change.NewValue;
        phase.InheritedContext = ReadInheritedValueContext(change.Property);
        phase.InheritedStructuralParent = ValueSourceInheritanceParent;
    }

    /// <summary>Finds only the exact still-current explicit inherited child invalidation.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="refresh">The exact parent-owned refresh.</param>
    /// <returns>Whether this target and its current framework parent still match the lexical snapshot.</returns>
    private bool TryReadInheritedChildRefresh(DependencyProperty property, out InheritedChildRefresh refresh)
    {
        refresh = _inheritedChildRefresh!;
        return refresh is not null && ReferenceEquals(refresh.Child, this) &&
            (refresh.Property is null || ReferenceEquals(refresh.Property, property)) && ReferenceEquals(ValueSourceInheritanceParent, refresh.Parent) &&
            refresh.TryReadPrevious(property, out _, out _);
    }

    /// <summary>Preserves the original route when an earlier attachment callback promotes inherited storage.</summary>
    /// <param name="property">The inherited identity whose previous value is being published.</param>
    /// <returns>Whether prior history still belongs to the captured route rather than a newly imported snapshot.</returns>
    private bool UsesPreviousInheritedRoute(DependencyProperty property)
    {
        if (UsesIndirectInheritedStorage(property))
        {
            return true;
        }

        if (_localValues is not CurrentValueStorage { IsSelfInheritanceParent: true } ||
            !property.GetMetadata(GetType()).IsInherited ||
            ReadStoredBaseValueSource(property) is not (BaseValueSourceInternal.Default or BaseValueSourceInternal.Inherited) ||
            HasAcceptedInheritanceModifier(property))
        {
            return false;
        }

        for (var route = _inheritedRouteSynchronization; route is not null; route = route.Previous)
        {
            if (ReferenceEquals(route.Owner, this))
            {
                return !route.WasSelfInheritanceParent;
            }
        }

        return false;
    }

    /// <summary>Reads the old native alias value only for this target's explicit parent refresh.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="reported">The ordinary previously reported identity.</param>
    /// <returns>The parent's genuine prior contribution or the child's own metadata default.</returns>
    private object? ReadInheritedRefreshPreviousValue(DependencyProperty property, object? reported)
    {
        if (TryReadBoundarySnapshot(property, out var retained))
        {
            return ReadRetainedBoundaryPreviousValue(property, retained);
        }

        if (!UsesPreviousInheritedRoute(property))
        {
            return reported;
        }

        if (TryReadInheritedChildRefresh(property, out var refresh))
        {
            _ = refresh.TryReadPrevious(property, out var contribution, out var previous);
            return contribution == InheritanceContribution.Present
                ? previous
                : property.GetMetadata(GetType()).ResolveDefault(this, property);
        }

        for (var route = _inheritedRouteSynchronization; route is not null; route = route.Previous)
        {
            if (ReferenceEquals(route.Owner, this))
            {
                return route.Parent is { } parent && AllowsInheritedRoute(property, route.Route) && parent.TryReadInheritedValue(property, out var previous)
                    ? previous
                    : property.GetMetadata(GetType()).ResolveDefault(this, property);
            }
        }

        return reported;
    }

    /// <summary>Reads the original accepted contribution during an explicit child or context refresh.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>The contribution before this owner's pending Core write.</returns>
    private InheritanceContribution ReadPreviousInheritanceContribution(DependencyProperty property)
    {
        if (TryReadBoundarySnapshot(property, out var retained))
        {
            return retained.Contribution;
        }

        if (UsesPreviousInheritedRoute(property))
        {
            if (TryReadInheritedChildRefresh(property, out var refresh))
            {
                _ = refresh.TryReadPrevious(property, out var contribution, out _);
                return contribution;
            }

            for (var route = _inheritedRouteSynchronization; route is not null; route = route.Previous)
            {
                if (ReferenceEquals(route.Owner, this))
                {
                    return route.Parent is { } parent && AllowsInheritedRoute(property, route.Route)
                        ? parent.ReadInheritanceContribution(property)
                        : InheritanceContribution.Absent;
                }
            }
        }

        return ReadAcceptedInheritanceContribution(property);
    }

    /// <summary>Projects an imported effective entry only while its accepted source remains unmodified inheritance or default.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="snapshot">The imported accepted parent entry.</param>
    /// <returns>Whether promotion still owns this effective snapshot.</returns>
    private bool TryReadPromotedInheritedSnapshot(DependencyProperty property, out InheritedParentSnapshot snapshot)
    {
        if (_inheritedParentState?.PromotedValues is { } promotedValues && promotedValues.TryGetValue(property, out snapshot) &&
            ReadStoredBaseValueSource(property) is BaseValueSourceInternal.Default or BaseValueSourceInternal.Inherited &&
            !HasAcceptedInheritanceModifier(property))
        {
            return true;
        }

        snapshot = default;
        return false;
    }

    /// <summary>Captures only actual accepted producer state, excluding raw layers awaiting effective acceptance.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>The accepted contribution before the next actual Core write.</returns>
    private InheritanceContribution ReadAcceptedInheritanceContribution(DependencyProperty property)
    {
        if (TryReadInheritedParentSource(property, out var borrowed))
        {
            return borrowed switch
            {
                BaseValueSourceInternal.Default => InheritanceContribution.Absent,
                BaseValueSourceInternal.Unknown => InheritanceContribution.Unknown,
                _ => InheritanceContribution.Present,
            };
        }

        var source = ReadStoredBaseValueSource(property);
        if (source == BaseValueSourceInternal.Unknown)
        {
            return InheritanceContribution.Unknown;
        }

        return source != BaseValueSourceInternal.Default || HasAcceptedInheritanceModifier(property)
            ? InheritanceContribution.Present
            : InheritanceContribution.Absent;
    }

    /// <summary>Checks only actually accepted modifiers without invoking an extension hook.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>Whether the accepted effective entry has an owner-local modifier.</returns>
    private bool HasAcceptedInheritanceModifier(DependencyProperty property) =>
        (_localValues is CurrentValueStorage storage &&
            (storage.HasMetadataCoercion(property) || ReadSnapshotCurrentValueModifier(property, storage) is not null)) ||
        TryReadAnimationOutput(property, out _);

    /// <summary>Imports accepted ancestor identities at the actual transition to sticky self inheritance ownership.</summary>
    /// <param name="acceptingProperty">The property whose actual acceptance promotes this owner.</param>
    private void ImportInheritedParentSnapshot(DependencyProperty acceptingProperty)
    {
        if (_inheritedParentState is null)
        {
            return;
        }

        var properties = new HashSet<DependencyProperty>();
        AddInheritedSnapshotProperties(this, properties);
        if (_inheritedParentState.Parent is { } parent)
        {
            AddInheritedSnapshotProperties(parent, properties);
        }

        _inheritedParentState.UnknownImportedValues = null;
        Dictionary<DependencyProperty, object?>? inherited = null;
        Dictionary<DependencyProperty, InheritedParentSnapshot>? promoted = null;
        foreach (var property in properties)
        {
            var snapshot = _inheritedParentState.Parent is { } inheritedParent && AllowsInheritedRoute(property, _inheritedParentState.Route)
                ? inheritedParent.CaptureAcceptedInheritedSnapshot(property)
                : new InheritedParentSnapshot(InheritanceContribution.Absent, null);
            RecordImportedInheritedSnapshot(property, acceptingProperty, snapshot, ref inherited, ref promoted);
        }

        _inheritedValues = inherited;
        _inheritedParentState.PromotedValues = promoted;
    }

    /// <summary>Retains one imported accepted ancestry identity without changing effective storage.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="acceptingProperty">The property currently being accepted.</param>
    /// <param name="snapshot">The actual accepted ancestor contribution.</param>
    /// <param name="inherited">The imported raw ancestry snapshot.</param>
    /// <param name="promoted">The imported effective identities whose prior stores remain obsolete.</param>
    private void RecordImportedInheritedSnapshot(
        DependencyProperty property,
        DependencyProperty acceptingProperty,
        InheritedParentSnapshot snapshot,
        ref Dictionary<DependencyProperty, object?>? inherited,
        ref Dictionary<DependencyProperty, InheritedParentSnapshot>? promoted)
    {
        if (snapshot.Contribution == InheritanceContribution.Unknown)
        {
            _ = (_inheritedParentState!.UnknownImportedValues ??= []).Add(property);
        }

        if (snapshot.Contribution != InheritanceContribution.Absent)
        {
            (inherited ??= [])[property] = snapshot.Value;
        }

        if (ReferenceEquals(property, acceptingProperty) ||
            ReadStoredBaseValueSource(property) is not (BaseValueSourceInternal.Default or BaseValueSourceInternal.Inherited))
        {
            return;
        }

        (promoted ??= [])[property] = snapshot;
    }

    /// <summary>Copies actual inherited entry identities without getters, coercion, equality or application callbacks.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>The accepted effective parent contribution.</returns>
    private InheritedParentSnapshot CaptureAcceptedInheritedSnapshot(DependencyProperty property)
    {
        if (TryReadRetainedBoundarySnapshot(property, out var retained))
        {
            return retained;
        }

        if (TryReadPromotedInheritedSnapshot(property, out var imported))
        {
            return imported;
        }

        var contribution = ReadAcceptedInheritanceContribution(property);
        if (_localValues is CurrentValueStorage storage &&
            ReadSnapshotCurrentValueModifier(property, storage)?.Deferred is { Factory: not null, Reference: { } reference })
        {
            return new(contribution, reference);
        }

        return new(contribution, contribution != InheritanceContribution.Absent && HasStoredValue(property)
            ? _properties!.GetValue(property.Storage)
            : null);
    }

    /// <summary>Contains a borrowed accepted source and its exact effective identity.</summary>
    /// <param name="Contribution">Whether the ancestor actually contributes this identity.</param>
    /// <param name="Value">The accepted effective identity, never a fresh provider evaluation.</param>
    private readonly record struct InheritedParentSnapshot(InheritanceContribution Contribution, object? Value);

    /// <summary>Owns independent accepted history during one explicit framework subtree refresh.</summary>
    internal sealed class InheritedPropagationScope : IDisposable
    {
        /// <summary>Stores only actual accepted identities from this lexical refresh.</summary>
        private readonly Dictionary<DependencyProperty, InheritedPropagationCertificate> _accepted = [];

        /// <summary>Stores whether an unaccepted identity was interrupted before effective acceptance.</summary>
        private bool _stoppedUnacceptedValues;

        /// <summary>Initializes a new instance of the <see cref="InheritedPropagationScope"/> class.</summary>
        /// <param name="owner">The refreshed framework owner.</param>
        /// <param name="previous">The enclosing scope.</param>
        internal InheritedPropagationScope(DependencyObject owner, InheritedPropagationScope? previous)
        {
            Owner = owner;
            Previous = previous;
        }

        /// <summary>Gets the exact refreshed owner.</summary>
        internal DependencyObject Owner { get; }

        /// <summary>Gets the enclosing scope.</summary>
        internal InheritedPropagationScope? Previous { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (!ReferenceEquals(_inheritedPropagationScope, this))
            {
                return;
            }

            _inheritedPropagationScope = Previous;
        }

        /// <summary>Stops unaccepted identities after a failed source provider or coercer.</summary>
        internal void StopUnacceptedValues() => _stoppedUnacceptedValues = true;

        /// <summary>Checks an accepted revision without invoking application code.</summary>
        /// <param name="property">The inherited identity.</param>
        /// <returns>Whether this identity may still propagate.</returns>
        internal bool CanPropagate(DependencyProperty property) =>
            _accepted.ContainsKey(property) ? TryReadNotification(property, out _) : !_stoppedUnacceptedValues;

        /// <summary>Records an actual accepted identity.</summary>
        /// <param name="property">The inherited identity.</param>
        /// <param name="certificate">The actual accepted certificate.</param>
        internal void Record(DependencyProperty property, InheritedPropagationCertificate certificate) => _ = _accepted.TryAdd(property, certificate);

        /// <summary>Validates accepted history against the exact owner's current per-property revision.</summary>
        /// <param name="property">The inherited identity.</param>
        /// <param name="certificate">The still-current accepted history.</param>
        /// <returns>Whether the accepted history remains authoritative.</returns>
        internal bool TryRead(DependencyProperty property, out InheritedPropagationCertificate certificate)
        {
            certificate = null!;
            return _accepted.TryGetValue(property, out certificate!) &&
                Owner._inheritedParentState?.AcceptedRevisions?.TryGetValue(property, out var revision) == true &&
                revision == certificate.Revision && certificate.Context == Owner.ReadInheritedValueContext(property) &&
                ReferenceEquals(certificate.Parent, Owner.ValueSourceInheritanceParent) && !certificate.NativeCallbacksFailed;
        }

        /// <summary>Preserves an accepted historical notification independently of later same-property acceptance.</summary>
        /// <param name="property">The inherited identity.</param>
        /// <param name="certificate">The original accepted notification delta.</param>
        /// <returns>Whether the original actual route and native notification still permit delivery.</returns>
        internal bool TryReadNotification(DependencyProperty property, out InheritedPropagationCertificate certificate) =>
            TryRead(property, out certificate) ||
            (_accepted.TryGetValue(property, out certificate!) && !certificate.NativeCallbacksFailed &&
                certificate.Context.ParentVersion == Owner.ReadInheritedValueContext(property).ParentVersion &&
                ReferenceEquals(certificate.Parent, Owner.ValueSourceInheritanceParent));
    }

    /// <summary>Composes sparse native alias and imported-entry ownership state.</summary>
    private sealed class InheritedParentState
    {
        /// <summary>Stores accepted inherited entries retained by initialization boundary changes.</summary>
        private Dictionary<DependencyProperty, InheritedParentSnapshot>? _boundaryValues;

        /// <summary>Gets or sets the last synchronized self inheritance ancestor.</summary>
        internal DependencyObject? Parent { get; set; }

        /// <summary>Gets or sets the immediate parent's type at synchronization.</summary>
        internal Type? DirectParentType { get; set; }

        /// <summary>Gets or sets the immediate edge's captured boundary.</summary>
        internal InheritanceBoundaryFlags DirectBoundary { get; set; }

        /// <summary>Gets or sets a preexisting edge retained when its parent introduces a SkipNow boundary.</summary>
        internal RetainedChildBoundary? RetainedChildBoundary { get; set; }

        /// <summary>Gets or sets the boundary edges represented by the compressed ancestor.</summary>
        internal InheritedParentRoute? Route { get; set; }

        /// <summary>Gets or sets actual accepted identities imported by sticky self promotion.</summary>
        internal Dictionary<DependencyProperty, InheritedParentSnapshot>? PromotedValues { get; set; }

        /// <summary>Gets or sets opaque imported sources which have not undergone a real inherited raw admission.</summary>
        internal HashSet<DependencyProperty>? UnknownImportedValues { get; set; }

        /// <summary>Gets or sets per-identity acceptance revisions requested by explicit refresh scopes.</summary>
        internal Dictionary<DependencyProperty, ulong>? AcceptedRevisions { get; set; }

        /// <summary>Gets accepted inherited entries retained by initialization boundary changes.</summary>
        internal Dictionary<DependencyProperty, InheritedParentSnapshot>? BoundaryValues => _boundaryValues;

        /// <summary>Replaces the lazily allocated boundary snapshot after a complete callback-free capture.</summary>
        /// <param name="values">The captured accepted entries, or null when none exist.</param>
        internal void ReplaceBoundaryValues(Dictionary<DependencyProperty, InheritedParentSnapshot>? values) => _boundaryValues = values;

        /// <summary>Retains a direct boundary identity after its inherited child value is actually accepted.</summary>
        /// <param name="property">The accepted inherited identity.</param>
        /// <param name="snapshot">The actual accepted child entry.</param>
        internal void SetBoundaryValue(DependencyProperty property, InheritedParentSnapshot snapshot) => (_boundaryValues ??= [])[property] = snapshot;
    }

    /// <summary>Owns a demanded projection of one exact imported deferred reference.</summary>
    private sealed class InheritedDeferredRead : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="InheritedDeferredRead"/> class.</summary>
        /// <param name="owner">The actual inherited value owner.</param>
        /// <param name="property">The demanded inherited identity.</param>
        /// <param name="reference">The retained accepted producer.</param>
        internal InheritedDeferredRead(DependencyObject owner, DependencyProperty property, DeferredPropertyValue reference)
        {
            Owner = owner;
            Property = property;
            Reference = reference;
            Previous = _inheritedDeferredRead;
        }

        /// <summary>Gets the exact demanding owner.</summary>
        internal DependencyObject Owner { get; }

        /// <summary>Gets the exact inherited identity.</summary>
        internal DependencyProperty Property { get; }

        /// <summary>Gets the exact accepted producer.</summary>
        internal DeferredPropertyValue Reference { get; }

        /// <summary>Gets the enclosing demanded imported projection.</summary>
        internal InheritedDeferredRead? Previous { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (!ReferenceEquals(_inheritedDeferredRead, this))
            {
                return;
            }

            _inheritedDeferredRead = Previous;
        }
    }

    /// <summary>Preserves an original native route for all identities in one framework context transition.</summary>
    private sealed class InheritedRouteSynchronization : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="InheritedRouteSynchronization"/> class.</summary>
        /// <param name="owner">The actual framework owner being refreshed.</param>
        internal InheritedRouteSynchronization(DependencyObject owner)
        {
            Owner = owner;
            WasSelfInheritanceParent = owner._localValues is CurrentValueStorage { IsSelfInheritanceParent: true };
            Parent = owner._inheritedParentState?.Parent;
            Route = owner._inheritedParentState?.Route;
            Previous = _inheritedRouteSynchronization;
        }

        /// <summary>Gets the exact framework target.</summary>
        internal DependencyObject Owner { get; }

        /// <summary>Gets whether the owner already retained inherited storage before this context transition.</summary>
        internal bool WasSelfInheritanceParent { get; }

        /// <summary>Gets the originally synchronized ancestor.</summary>
        internal DependencyObject? Parent { get; }

        /// <summary>Gets the original structural edges represented by the ancestor.</summary>
        internal InheritedParentRoute? Route { get; }

        /// <summary>Gets the enclosing lexical context refresh.</summary>
        internal InheritedRouteSynchronization? Previous { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (!ReferenceEquals(_inheritedRouteSynchronization, this))
            {
                return;
            }

            _inheritedRouteSynchronization = Previous;
        }
    }

    /// <summary>Owns one exact inherited child invalidation and restores its enclosing scope.</summary>
    private sealed class InheritedChildRefresh : IDisposable
    {
        /// <summary>Retains the enclosing synchronous refresh.</summary>
        private readonly InheritedChildRefresh? _previous;

        /// <summary>Initializes a new instance of the <see cref="InheritedChildRefresh"/> class.</summary>
        /// <param name="parent">The publishing parent.</param>
        /// <param name="child">The still-owned target.</param>
        /// <param name="property">The inherited identity.</param>
        /// <param name="phase">The parent's live accepted publication.</param>
        internal InheritedChildRefresh(DependencyObject parent, DependencyObject child, DependencyProperty? property, ValuePublicationPhase phase)
        {
            Parent = parent;
            Child = child;
            Property = property;
            Phase = phase;
            PreviousParentType = child._inheritedParentState?.DirectParentType ?? parent.GetType();
            PreviousBoundary = child._inheritedParentState?.DirectBoundary ?? InheritanceBoundaryFlags.None;
            _previous = _inheritedChildRefresh;
        }

        /// <summary>Initializes a new instance of the <see cref="InheritedChildRefresh"/> class.</summary>
        /// <param name="parent">The publishing parent.</param>
        /// <param name="child">The actual child.</param>
        /// <param name="property">The optional single identity.</param>
        /// <param name="scope">The enclosing explicit parent refresh.</param>
        internal InheritedChildRefresh(DependencyObject parent, DependencyObject child, DependencyProperty? property, InheritedPropagationScope scope)
        {
            Parent = parent;
            Child = child;
            Property = property;
            Scope = scope;
            PreviousParentType = child._inheritedParentState?.DirectParentType ?? parent.GetType();
            PreviousBoundary = child._inheritedParentState?.DirectBoundary ?? InheritanceBoundaryFlags.None;
            _previous = _inheritedChildRefresh;
        }

        /// <summary>Gets the exact publishing parent.</summary>
        internal DependencyObject Parent { get; }

        /// <summary>Gets the exact target.</summary>
        internal DependencyObject Child { get; }

        /// <summary>Gets the exact inherited identity.</summary>
        internal DependencyProperty? Property { get; }

        /// <summary>Gets the live actual parent publication.</summary>
        internal ValuePublicationPhase? Phase { get; }

        /// <summary>Gets the immediate parent's type captured by the prior synchronization.</summary>
        private Type PreviousParentType { get; }

        /// <summary>Gets the immediate edge boundary captured by the prior synchronization.</summary>
        private InheritanceBoundaryFlags PreviousBoundary { get; }

        /// <summary>Gets independent accepted history for an explicit batch refresh.</summary>
        private InheritedPropagationScope? Scope { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (!ReferenceEquals(_inheritedChildRefresh, this))
            {
                return;
            }

            _inheritedChildRefresh = _previous;
        }

        /// <summary>Checks the parent's accepted revision and native notification outcome.</summary>
        /// <param name="property">The inherited identity.</param>
        /// <returns>Whether this identity may still reach the child.</returns>
        internal bool CanRefresh(DependencyProperty property) => Scope?.CanPropagate(property) ?? true;

        /// <summary>Reads genuine prior accepted history without entering any value provider.</summary>
        /// <param name="property">The inherited identity.</param>
        /// <param name="contribution">The prior accepted source.</param>
        /// <param name="value">The prior accepted value identity.</param>
        /// <returns>Whether the exact parent history remains current.</returns>
        internal bool TryReadPrevious(DependencyProperty property, out InheritanceContribution contribution, out object? value)
        {
            if (Phase is { } phase && phase.IsCurrent(Parent, property))
            {
                var allowed = Child.AllowsCapturedInheritanceBoundary(property, PreviousParentType, PreviousBoundary);
                contribution = allowed ? phase.PreviousInheritanceContribution : InheritanceContribution.Absent;
                value = allowed ? phase.InheritedPreviousValue : null;
                return true;
            }

            if (Scope is { } scope && scope.TryReadNotification(property, out var certificate))
            {
                var allowed = Child.AllowsCapturedInheritanceBoundary(property, PreviousParentType, PreviousBoundary);
                contribution = allowed ? certificate.Contribution : InheritanceContribution.Absent;
                value = allowed ? certificate.Value : null;
                return certificate.Contribution != InheritanceContribution.Unknown;
            }

            contribution = default;
            value = null;
            return false;
        }

        /// <summary>Reads the accepted inherited base for this exact historical or current notification.</summary>
        /// <param name="property">The inherited identity.</param>
        /// <param name="contribution">The actual accepted new contribution.</param>
        /// <param name="value">The accepted new value before any child coercion.</param>
        /// <returns>Whether a known accepted delta supplies the inherited base.</returns>
        internal bool TryReadNext(DependencyProperty property, out InheritanceContribution contribution, out object? value)
        {
            var certificate = Phase is { } phase && phase.IsCurrent(Parent, property) ? phase.InheritedPropagation : null;
            if (certificate is null && Scope is { } scope)
            {
                _ = scope.TryReadNotification(property, out certificate);
            }

            if (certificate is null)
            {
                contribution = InheritanceContribution.Unknown;
                value = null;
                return false;
            }

            var allowed = Child.CanInheritFromParent(property, Parent);
            contribution = allowed ? certificate.NextContribution : InheritanceContribution.Absent;
            value = allowed ? certificate.NextValue : null;
            return certificate.NextContribution != InheritanceContribution.Unknown;
        }
    }

    /// <summary>Contains accepted history without retaining a publication frame or invoking providers.</summary>
    /// <param name="Revision">The exact accepted revision of this identity.</param>
    /// <param name="Contribution">The actual previous contribution.</param>
    /// <param name="Value">The genuine previous effective value identity.</param>
    /// <param name="NextContribution">The actual accepted new contribution.</param>
    /// <param name="NextValue">The accepted new effective identity before child coercion.</param>
    /// <param name="Context">The exact inherited request and source revisions before acceptance.</param>
    /// <param name="Parent">The actual framework route before acceptance.</param>
    internal sealed record InheritedPropagationCertificate(
        ulong Revision,
        InheritanceContribution Contribution,
        object? Value,
        InheritanceContribution NextContribution,
        object? NextValue,
        InheritedValueContext Context,
        DependencyObject? Parent)
    {
        /// <summary>Stores whether native notification failed before descendant completion.</summary>
        private bool _nativeCallbacksFailed;

        /// <summary>Gets whether native notification failed before descendant completion.</summary>
        internal bool NativeCallbacksFailed => _nativeCallbacksFailed;

        /// <summary>Records a real native notification exception after actual storage acceptance.</summary>
        internal void RecordNativeFailure() => _nativeCallbacksFailed = true;
    }

    /// <summary>Preserves one boundary edge in a synchronized ancestor route.</summary>
    /// <param name="Child">The child whose edge is represented.</param>
    /// <param name="ParentType">The captured immediate inheritance parent's type.</param>
    /// <param name="Boundary">The immutable boundary flags for this edge.</param>
    /// <param name="Next">The next boundary edge toward the compressed ancestor.</param>
    private sealed record InheritedParentRoute(DependencyObject Child, Type ParentType, InheritanceBoundaryFlags Boundary, InheritedParentRoute? Next);
}
