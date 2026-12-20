// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using InheritedValueContext = (ulong ParentVersion, ulong RequestVersion, ulong SourceVersion);

namespace System.Windows;

/// <summary>Owns synchronous effective-value attempts without persistent target state.</summary>
public partial class DependencyObject
{
    /// <summary>Marks ordinary refreshes and initialization, which never receive source-priority exemptions.</summary>
    private const byte NoExpressionPublication = 0;

    /// <summary>Marks a main local expression attempt.</summary>
    private const byte LocalExpressionPublication = 1;

    /// <summary>Marks a main template expression attempt.</summary>
    private const byte TemplateExpressionPublication = 2;

    /// <summary>Retains only live synchronous publication frames on the executing thread.</summary>
    [ThreadStatic]
    private static ValuePublicationPhase? _activePublicationPhase;

    /// <summary>Retains an explicitly armed initial expression history during its final publication.</summary>
    [ThreadStatic]
    private static ExpressionPublicationHistory? _activeExpressionPublicationHistory;

    /// <summary>Captures the effective value before an initial expression's application validation.</summary>
    /// <param name="property">The target property.</param>
    /// <returns>The effective identity at the capture boundary.</returns>
    internal object? CaptureExpressionPublicationPrevious(DependencyProperty property) => ReadCurrentPublicationPreviousValue(property);

    /// <summary>Arms one captured history for an exact expression request.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="expression">The expression owner.</param>
    /// <param name="request">The final proposal request.</param>
    /// <param name="previous">The captured previous effective identity.</param>
    /// <returns>The lexical history scope.</returns>
    internal IDisposable BeginExpressionPublicationHistory(DependencyProperty property, Expression expression, ulong request, object? previous)
    {
        var history = new ExpressionPublicationHistory(this, property, expression, request, previous, _activeExpressionPublicationHistory);
        _activeExpressionPublicationHistory = history;
        return history;
    }

    /// <summary>Caches a projected expression base without publishing an effective value change.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The expression's cached raw value.</param>
    /// <param name="expression">The current projected local expression.</param>
    /// <param name="request">The request authorizing this cache.</param>
    /// <param name="initialDefault">Whether to silently install the target's metadata default.</param>
    /// <returns>Whether the expression still owned the cache after installation.</returns>
    internal bool CachePendingExpressionValue(DependencyProperty property, object? value, Expression expression, ulong request, bool initialDefault)
    {
        if (IsSealed || !expression.IsValuePublicationCurrent(request) || !ReferenceEquals(ReadProjectedLocalExpression(property), expression))
        {
            return false;
        }

        var defaultValue = initialDefault ? property.GetMetadata(GetType()).ResolveDefault(this, property) : null;
        if (IsSealed || !expression.IsValuePublicationCurrent(request) || !ReferenceEquals(ReadProjectedLocalExpression(property), expression))
        {
            return false;
        }

        var source = CaptureCurrentValueSource();
        CommitExpressionBase(property, value, expression, false, source);
        if (initialDefault)
        {
            UpdateAcceptedEntryCache(property, defaultValue);
            GetPropertyStore().MaterializeValue(property.Storage, defaultValue);
        }

        return expression.IsValueRequestCurrent(request) && ReferenceEquals(ReadProjectedLocalExpression(property), expression);
    }

    /// <summary>Finds the live publication delivering a target property notification.</summary>
    /// <param name="property">The target property.</param>
    /// <returns>The innermost matching publication identity, or null.</returns>
    internal object? GetTargetPublicationIdentity(DependencyProperty property)
    {
        for (var phase = _activePublicationPhase; phase is not null; phase = phase.Previous)
        {
            if (phase.IsOwnedBy(this, property))
            {
                // The caller keeps the identity to compare later, so the attempt is never reused.
                phase.MarkEscaped();
                return phase;
            }
        }

        return null;
    }

    /// <summary>Allows a framework-owned expression to process a validated target proposal before storage.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The prepared effective proposal.</param>
    /// <param name="publicationIdentity">The exact publication delivering the proposal.</param>
    /// <returns>A scope lasting through publication, or null when no expression handles the proposal.</returns>
    internal virtual IDisposable? BeginPreparedTargetPublication(DependencyProperty property, object? value, object publicationIdentity) =>
        ReadLocalExpression(property)?.BeginPreparedTargetPublication(value, publicationIdentity);

    /// <summary>Begins an independent effective publication attempt, reusing a completed attempt of this thread that nothing outside its lifetime holds.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="expressionKind">The main expression source, excluding storage initialization and ordinary refresh.</param>
    /// <returns>The lexical publication authority.</returns>
    private ValuePublicationPhase BeginValuePublication(DependencyProperty property, byte expressionKind = NoExpressionPublication)
    {
        var pool = GetPublicationPhasePool();
        var phase = pool?.Rent() ?? new ValuePublicationPhase();
        phase.Begin(this, property, _activePublicationPhase, expressionKind, pool);
        _activePublicationPhase = phase;
        return phase;
    }

    /// <summary>Finds the reusable attempts of the owner's dispatcher when the calling thread is that dispatcher's thread.</summary>
    /// <returns>The pool, or null when the attempt must not be reused.</returns>
    private PublicationPhasePool? GetPublicationPhasePool()
    {
        if (Dispatcher is not { } dispatcher || !dispatcher.CheckAccess())
        {
            return null;
        }

        if (dispatcher.PropertyChangeRecords is PublicationPhasePool pool)
        {
            return pool;
        }

        pool = new();
        dispatcher.PropertyChangeRecords = pool;
        return pool;
    }

    /// <summary>Creates a frame only when the private caller does not already own one.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="phase">The optional existing lexical authority.</param>
    /// <returns>The frame owned by this call, or null for a borrowed phase.</returns>
    private ValuePublicationPhase? BeginOwnedValuePublication(DependencyProperty property, ValuePublicationPhase? phase) =>
        phase is null ? BeginValuePublication(property) : null;

    /// <summary>Separates failed native notification from an already accepted typed storage observer failure.</summary>
    /// <param name="change">The accepted effective identities.</param>
    /// <param name="publication">The exact accepting authority.</param>
    /// <param name="changed">Whether the accepted effective value changed.</param>
    private void NotifyCommittedEffectiveValue(DependencyPropertyChangedEventArgs change, in ValuePublication publication, bool changed)
    {
        if (_activeExpressionPublicationHistory is { } history && history.Matches(this, change.Property, publication))
        {
            history.Consumed = true;
        }

        try
        {
            if (!changed)
            {
                NotifyUnchangedSource(change, publication);
                return;
            }

            DeliverCommittedChange(change, publication);
        }
        catch
        {
            publication.Phase?.InheritedPropagation?.RecordNativeFailure();
            throw;
        }
    }

    /// <summary>Delivers an accepted change to the metadata callback and the virtual notification while the attempt is marked as delivering.</summary>
    /// <param name="change">The accepted effective identities.</param>
    /// <param name="publication">The exact accepting authority.</param>
    private void DeliverCommittedChange(DependencyPropertyChangedEventArgs change, in ValuePublication publication)
    {
        var phase = publication.Phase;
        var previousDelivery = phase?.EnterDelivery() ?? false;
        try
        {
            NotifyAcceptedFrameworkMetadata(change, phase);
            if (CanPublishValue(change.Property, publication))
            {
                OnPropertyChanged(change);
            }
        }
        finally
        {
            phase?.ExitDelivery(previousDelivery);
        }
    }

    /// <summary>Obsoletes only older matching attempts after an actual accepted mutation.</summary>
    /// <param name="property">The changed identity.</param>
    /// <param name="phase">The accepted effective attempt, or null for a raw source mutation.</param>
    /// <param name="priority">The actually accepted raw source priority.</param>
    /// <param name="preservesHigherExpression">Whether a callback-free certificate permits preserving a higher main expression.</param>
    private void InvalidateOlderValuePublications(
        DependencyProperty property,
        ValuePublicationPhase? phase = null,
        ExpressionValuePriority priority = ExpressionValuePriority.Local,
        bool preservesHigherExpression = false)
    {
        RecordLocalEnumerationMutation();
        var older = phase is null ? _activePublicationPhase : phase.Previous;
        while (older is not null)
        {
            if (ReferenceEquals(older.Owner, this) && ReferenceEquals(older.Property, property) &&
                !(preservesHigherExpression && older.ProtectsHigherExpression(priority)) &&
                !older.SurvivesUnchangedAcceptance(phase) &&
                !PreservesAdmittedCandidate(older, phase, priority))
            {
                older.Invalidated = true;
            }

            older = older.Previous;
        }
    }

    /// <summary>Certifies a hidden raw mutation without resolving sources or invoking application equality.</summary>
    /// <param name="property">The changed identity.</param>
    /// <param name="priority">The raw layer actually written or removed.</param>
    /// <param name="origin">The known selected origin immediately before the raw boundary.</param>
    /// <param name="modifier">The accepted modifier immediately before the raw boundary.</param>
    /// <returns>Whether the selected higher raw dictionary and accepted current modifier remain unchanged.</returns>
    private bool PreservesSelectedHigherSource(
        DependencyProperty property,
        ExpressionValuePriority priority,
        CurrentValueOrigin origin,
        CurrentValueRequest? modifier)
    {
        var changedOrigin = priority == ExpressionValuePriority.Inherited ? CurrentValueOrigin.Inherited : (CurrentValueOrigin)priority;
        return origin != CurrentValueOrigin.Unknown && origin < changedOrigin && origin == ReadCurrentValueOrigin(property) &&
            ReferenceEquals(modifier, ReadCurrentValueModifier(property));
    }

    /// <summary>Retains a genuinely accepted higher source when an inherited raw layer changes underneath it.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="priority">The raw layer actually changed.</param>
    /// <param name="preservesHigher">Whether the known higher raw source and accepted modifier remain unchanged.</param>
    /// <param name="modifier">The exact selected modifier.</param>
    /// <returns>Whether effective evaluation is needed after the raw admission.</returns>
    private bool ShouldRefreshLayerValue(DependencyProperty property, ExpressionValuePriority priority, bool preservesHigher, CurrentValueRequest? modifier)
    {
        if (DefersHiddenDeferredRefresh(preservesHigher, modifier))
        {
            return false;
        }

        if (priority != ExpressionValuePriority.Inherited || !preservesHigher || !HasInheritedPropagationScope())
        {
            return true;
        }

        // A known higher raw origin excludes fallback lookup and any application provider from this certificate query.
        var selected = ReadDeferredValueSource(property, ReadCurrentValueOrigin(property));
        return selected is null || selected.Value.Source != ReadStoredBaseValueSource(property);
    }

    /// <summary>Resolves a refresh only after its transient authority exists.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="phase">The optional exact animation authority, owned by its caller.</param>
    /// <param name="previous">An unresolved reference captured before source removal.</param>
    private void RefreshEffectiveValue(DependencyProperty property, ValuePublicationPhase? phase = null, DeferredPropertyValue? previous = null)
    {
        using var ownedPhase = BeginOwnedValuePublication(property, phase);
        if ((phase ?? ownedPhase)?.IsCurrent(this, property) == false)
        {
            return;
        }

        var value = ResolveValue(property, phase ?? ownedPhase);
        if (previous is not null)
        {
            UpdateEffectiveValue(property, value, previous, new(Phase: phase ?? ownedPhase));
            return;
        }

        UpdateEffectiveValue(property, value, phase: phase ?? ownedPhase);
    }

    /// <summary>Reads accepted effective storage after an owner getter without invoking that getter again.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="reported">The getter result when no effective storage exists.</param>
    /// <returns>The actual stored value, or the uncached getter result.</returns>
    private object? ReadPublicationPreviousValue(DependencyProperty property, object? reported)
    {
        if (reported is DeferredPropertyValue)
        {
            return reported;
        }

        if (HasRetainedBoundaryValue(property) || UsesIndirectInheritedStorage(property) || TryReadPromotedInheritedSnapshot(property, out _))
        {
            return reported;
        }

        return HasStoredValue(property) ? _properties!.GetValue(property.Storage) : reported;
    }

    /// <summary>Reads initialized effective history or a live native indirect alias once.</summary>
    /// <param name="property">The actual publishing identity.</param>
    /// <returns>The current effective identity before this publication.</returns>
    private object? ReadCurrentPublicationPreviousValue(DependencyProperty property)
    {
        if (ReadImportedDeferredReference(property) is { } imported)
        {
            return imported;
        }

        if (HasRetainedBoundaryValue(property) || UsesIndirectInheritedStorage(property) || TryReadPromotedInheritedSnapshot(property, out _))
        {
            return GetValue(property);
        }

        return HasStoredValue(property) ? _properties!.GetValue(property.Storage) : GetValue(property);
    }

    /// <summary>Preserves a still-owned late raw admission when only its effective attempt became obsolete.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="value">The validated raw expression value.</param>
    /// <param name="expression">The existing expression owner.</param>
    /// <param name="template">Whether the raw base occupies the template layer.</param>
    /// <param name="publication">The source stamp and exact effective attempt.</param>
    /// <returns>Whether the existing expression-effective invalidation protocol may reevaluate.</returns>
    private bool FinishExpressionPublication(DependencyProperty property, object? value, Expression expression, bool template, in ValuePublication publication)
    {
        if (IsSealed || !expression.IsValueRequestCurrent(publication.Request))
        {
            return false;
        }

        if (expression.IsValuePublicationCurrent(publication.Request))
        {
            if (publication.Phase?.IsCurrent(this, property) == false)
            {
                CommitExpressionBase(property, value, expression, template, publication.Source, publication.Phase);
            }

            return false;
        }

        CommitExpressionBase(property, value, expression, template, publication.Source, publication.Phase);
        return true;
    }

    /// <summary>Records effective acceptance even when post-write comparison or observer delivery throws.</summary>
    /// <param name="change">The prepared effective change.</param>
    /// <param name="publication">The exact owning attempt.</param>
    /// <param name="progress">The equality decision, scope and change record updated when a real change is accepted.</param>
    /// <param name="committed">Whether Core accepted the effective write.</param>
    /// <returns>Whether the accepted owner pair changed.</returns>
    private bool CommitEffectiveStorage(DependencyPropertyChangedEventArgs change, in ValuePublication publication, ref ChangeProgress progress, ref bool committed)
    {
        if (!CanPublishValue(change.Property, publication))
        {
            return false;
        }

        // Storage uses a sealed identity key and no value callback; capture actual Core identity immediately before acceptance.
        var store = GetPropertyStore();
        var observerPrevious = ReadTypedPublicationPrevious(change, store);

        if (!CanPublishValue(change.Property, publication))
        {
            return false;
        }

        var actualPrevious = store.GetValue(change.Property.Storage);
        CaptureInheritedPublicationPrevious(change, publication.Phase);
        var acceptedValue = SelectAcceptedStorageValue(change.Property, change.NewValue, publication.Phase);
        MarkUnchangedAcceptance(change.Property, publication.Phase, actualPrevious, acceptedValue);
        AcceptEffectiveEntry(change.Property, acceptedValue, publication.Phase);
        var commit = new EffectiveCommit(this, change, publication, progress, acceptedValue, observerPrevious);
        if (publication.Phase is { } acceptingPhase)
        {
            acceptingPhase.AcceptsMetadataCoercion = true;
        }

        try
        {
            store.SetValue(change.Property.Storage, acceptedValue, observerPrevious, ref committed, ref commit, static (ref EffectiveCommit state) => state.Compare());
        }
        finally
        {
            progress = commit.Progress;
            if (publication.Phase is { } acceptedPhase)
            {
                acceptedPhase.AcceptsMetadataCoercion = false;
            }

            if (committed)
            {
                var phase = publication.Phase;

                // Nested nonexempt acceptances already invalidated all older matching frames. An exemption never revives one.
                InvalidateOlderValuePublications(
                    change.Property,
                    phase,
                    phase?.AcceptedRawPriority ?? ExpressionValuePriority.Local,
                    phase?.PreservesHigherExpression == true && ReferenceEquals(actualPrevious, change.NewValue));
            }
        }

        return commit.Changed;
    }

    /// <summary>Records on an attempt whether it only accepts the value that an enclosing attempt already committed and is delivering.</summary>
    /// <param name="property">The property.</param>
    /// <param name="phase">The accepting attempt, or null.</param>
    /// <param name="stored">The effective value that is stored now.</param>
    /// <param name="accepted">The value the attempt accepts.</param>
    private void MarkUnchangedAcceptance(DependencyProperty property, ValuePublicationPhase? phase, object? stored, object? accepted)
    {
        if (phase is null)
        {
            return;
        }

        phase.AcceptsUnchangedValue = phase.IsRecoercion && IsCommittedValueUnchanged(property, phase, stored, accepted);
    }

    /// <summary>
    /// Determines whether an attempt only accepts the value that an enclosing attempt already committed, so that the enclosing attempt
    /// stays current while it delivers its change.
    /// </summary>
    /// <param name="property">The property.</param>
    /// <param name="phase">The accepting attempt.</param>
    /// <param name="stored">The effective value that is stored now.</param>
    /// <param name="accepted">The value this attempt accepts.</param>
    /// <returns>Whether an enclosing attempt is delivering its change and the accepted value equals the stored one.</returns>
    private bool IsCommittedValueUnchanged(DependencyProperty property, ValuePublicationPhase phase, object? stored, object? accepted)
    {
        var delivering = false;
        for (var older = phase.Previous; older is not null && !delivering; older = older.Previous)
        {
            delivering = older.IsDeliveringNotification && ReferenceEquals(older.Owner, this) && ReferenceEquals(older.Property, property);
        }

        return delivering && (ReferenceEquals(stored, accepted) || (stored is not DeferredPropertyValue && property.Storage.Comparer.Equals(stored, accepted)));
    }

    /// <summary>Projects demanded prior history without evaluating a superseded pending publication.</summary>
    /// <param name="change">The genuine stored change identities.</param>
    /// <param name="store">The existing typed storage.</param>
    /// <returns>The published typed history or an independently projected accepted reference.</returns>
    private object? ReadTypedPublicationPrevious(DependencyPropertyChangedEventArgs change, ReactivePropertyStore store)
    {
        if (!store.HasObservers(change.Property.Storage) || change.OldValueIdentity is not DeferredPropertyValue reference ||
            IsPendingDeferredPublication(change.Property, reference))
        {
            return store.GetValue(change.Property.Storage);
        }

        var value = reference.Read();
        ValidateDeferredValueType(change.Property, value);
        ValidateChildAccess(value);
        return value;
    }

    /// <summary>Preserves typed history when a nested write supersedes an undelivered deferred publication.</summary>
    /// <param name="property">The exact changed property.</param>
    /// <param name="reference">The old publication's retained reference.</param>
    /// <returns>Whether a live publication still owns this reference.</returns>
    private bool IsPendingDeferredPublication(DependencyProperty property, DeferredPropertyValue reference)
    {
        for (var phase = _activePublicationPhase; phase is not null; phase = phase.Previous)
        {
            if (phase.IsOwnedBy(this, property) && ReferenceEquals(phase.PublishedReference, reference))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Initializes reactive storage with the current effective value.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="expression">The optional expression initialization owner.</param>
    /// <param name="request">The captured expression request.</param>
    /// <param name="guardParentContext">Whether this is a parent-dependent publication.</param>
    /// <param name="context">The reserved inherited context.</param>
    /// <param name="currentValue">The optional exact current-value reservation.</param>
    /// <param name="phase">The optional exact publication authority, owned by its caller.</param>
    private void InitializeStorage(
        DependencyProperty property,
        Expression? expression = null,
        ulong request = 0,
        bool guardParentContext = false,
        InheritedValueContext context = default,
        CurrentValueRequest? currentValue = null,
        ValuePublicationPhase? phase = null)
    {
        VerifyMutationAccess();
        InitializeStorageCore(property, expression, request, guardParentContext, context, currentValue, phase);
    }

    /// <summary>Initializes storage after its private caller has verified its exact mutation authority.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="expression">The optional expression initialization owner.</param>
    /// <param name="request">The captured expression request.</param>
    /// <param name="guardParentContext">Whether this is a parent-dependent publication.</param>
    /// <param name="context">The reserved inherited context.</param>
    /// <param name="currentValue">The optional exact current-value reservation.</param>
    /// <param name="phase">The exact caller-owned publication authority.</param>
    private void InitializeStorageCore(
        DependencyProperty property,
        Expression? expression = null,
        ulong request = 0,
        bool guardParentContext = false,
        InheritedValueContext context = default,
        CurrentValueRequest? currentValue = null,
        ValuePublicationPhase? phase = null)
    {
        if (HasInitializedCurrentStorage(property))
        {
            return;
        }

        using var ownedPhase = BeginOwnedValuePublication(property, phase);
        var effectivePhase = phase ?? ownedPhase;
        var publication = new ValuePublication(expression, request, guardParentContext, context, currentValue, Phase: effectivePhase);
        if (!CanPublishValue(property, publication))
        {
            return;
        }

        var value = ResolveValue(property, effectivePhase);
        if (!CanPublishValue(property, publication))
        {
            return;
        }

        var modified = EvaluateEffectiveValue(property, ApplyCurrentValue(property, value));
        if (!CanPublishValue(property, publication))
        {
            return;
        }

        var coerced = CoerceEffectiveValue(property, modified, out var hasCoercion);
        if (!CanPublishValue(property, publication))
        {
            return;
        }

        AcceptInitialStorage(
            property,
            ReferenceEquals(coerced, DependencyProperty.UnsetValue) ? value : coerced,
            hasCoercion && !ReferenceEquals(coerced, DependencyProperty.UnsetValue),
            effectivePhase!);
    }

    /// <summary>Initializes one entry at the actual Core acceptance boundary.</summary>
    /// <param name="property">The affected identity.</param>
    /// <param name="value">The prepared effective value.</param>
    /// <param name="coerced">Whether metadata constrained the accepted value.</param>
    /// <param name="phase">The exact initializing publication.</param>
    private void AcceptInitialStorage(DependencyProperty property, object? value, bool coerced, ValuePublicationPhase phase)
    {
        MarkStoredProperty(property);
        var committed = false;
        phase.IsStorageInitialization = true;
        phase.HasMetadataCoercion = coerced;
        phase.AcceptsMetadataCoercion = true;
        try
        {
            GetPropertyStore().SetValue(property.Storage, value, ref committed);
        }
        finally
        {
            if (committed)
            {
                InvalidateOlderValuePublications(property, phase);
            }

            phase.IsStorageInitialization = false;
            phase.AcceptsMetadataCoercion = false;
        }
    }

    /// <summary>Commits and publishes an effective value.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The effective value.</param>
    /// <param name="guardParentContext">Whether this is a parent-dependent publication.</param>
    /// <param name="context">The reserved inherited context.</param>
    /// <param name="phase">The optional existing lexical effective attempt.</param>
    private void UpdateEffectiveValue(
        DependencyProperty property,
        object? value,
        bool guardParentContext = false,
        InheritedValueContext context = default,
        ValuePublicationPhase? phase = null)
    {
        using var ownedPhase = phase is null ? BeginValuePublication(property) : null;
        var publication = new ValuePublication(GuardParentContext: guardParentContext, Context: context, Phase: phase ?? ownedPhase);
        if (!CanPublishValue(property, publication))
        {
            return;
        }

        var previous = ReadCurrentPublicationPreviousValue(property);
        if (guardParentContext)
        {
            previous = ReadInheritedRefreshPreviousValue(property, previous);
        }

        if (!CanPublishValue(property, publication))
        {
            return;
        }

        UpdateEffectiveValue(property, value, previous, publication);
    }

    /// <summary>Commits an effective value using the value captured before its source changed.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The effective value.</param>
    /// <param name="previous">The prior effective value.</param>
    /// <param name="publication">The captured expression and inherited authorities.</param>
    /// <param name="expressionBase">The pending expression base value.</param>
    /// <param name="template">Whether the pending base occupies the template layer.</param>
    private void UpdateEffectiveValue(
        DependencyProperty property,
        object? value,
        object? previous,
        in ValuePublication publication = default,
        object? expressionBase = null,
        bool template = false)
    {
        using var ownedPhase = publication.Phase is null ? BeginValuePublication(property) : null;
        var authority = publication with { Phase = publication.Phase ?? ownedPhase };
        previous = ResolveExpressionPublicationPrevious(property, authority, previous);

        if (!TryPrepareWithDeferredPrevious(property, ref value, ref previous, authority, template))
        {
            if (authority.Expression is not null && CanPublishValue(property, authority) && ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                CommitExpressionBase(property, expressionBase, authority.Expression, template, authority.Source, authority.Phase);
            }

            return;
        }

        if (!AcceptPreparedCurrentCoercion(property, value, authority))
        {
            return;
        }

        using var targetScope = authority.Phase is { Candidate: { IsCurrent: true, HasCurrentInput: true } } targetPhase
            ? targetPhase.HoldBy(BeginPreparedTargetPublication(property, value, targetPhase))
            : null;
        if (!CanPublishValue(property, authority))
        {
            return;
        }

        MarkStoredProperty(property);
        PublishEffectiveValue(new(property, previous, value), authority, expressionBase, template);
    }

    /// <summary>Selects the armed historical identity for an exact expression request.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="publication">The captured publication authority.</param>
    /// <param name="previous">The normally captured effective identity.</param>
    /// <returns>The matching historical identity or the normal identity.</returns>
    private object? ResolveExpressionPublicationPrevious(DependencyProperty property, in ValuePublication publication, object? previous) =>
        _activeExpressionPublicationHistory is { } history && history.Matches(this, property, publication) ? history.PreviousValue : previous;

    /// <summary>Prepares a value through application callbacks before either owned value commits.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The candidate and prepared effective value.</param>
    /// <param name="previous">The prior effective value.</param>
    /// <param name="publication">The captured expression and inherited authorities.</param>
    /// <param name="template">Whether a pending expression base occupies the template layer.</param>
    /// <returns>Whether this request may commit the prepared effective value.</returns>
    private bool TryPrepareEffectiveValue(DependencyProperty property, ref object? value, object? previous, in ValuePublication publication, bool template)
    {
        if (!CanPublishValue(property, publication))
        {
            return false;
        }

        PrepareAnimationRefreshCandidate(property, value, publication.Phase);
        var modified = PrepareEffectiveInput(property, value, publication, template);
        value = PrepareAnimationInput(property, modified, publication.Phase);
        if (!CanPublishValue(property, publication))
        {
            return false;
        }

        value = PrepareEffectiveCoercion(property, value, previous, publication.Phase);
        if (!CanPublishValue(property, publication))
        {
            return false;
        }

        ValidateChildAccess(value);
        if (!CanPublishValue(property, publication) || ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            return false;
        }

        CompleteEffectivePreparation(publication.Phase);

        return CanPublishValue(property, publication);
    }

    /// <summary>Records whether a prepared effective change has opened its property-change scope and has been accepted as a real change.</summary>
    private struct ChangeProgress
    {
        /// <summary>Gets or sets whether the property-change scope has begun.</summary>
        internal bool Began { get; set; }

        /// <summary>Gets or sets whether a real change was accepted.</summary>
        internal bool Changed { get; set; }

        /// <summary>Gets or sets the callback-free equality decision, or null when application equality must run after storage.</summary>
        internal bool? IntrinsicEqual { get; set; }

        /// <summary>Gets or sets the scope state returned by the begin hook.</summary>
        internal object? State { get; set; }
    }

    /// <summary>Carries the owner pair comparison of one storage write without allocating a closure.</summary>
    private struct EffectiveCommit
    {
        /// <summary>The owner of the property.</summary>
        private readonly DependencyObject _owner;

        /// <summary>The exact accepting publication.</summary>
        private readonly ValuePublication _publication;

        /// <summary>The accepted storage value.</summary>
        private readonly object? _acceptedValue;

        /// <summary>The typed previous value captured for observers.</summary>
        private readonly object? _observerPrevious;

        /// <summary>The prepared effective change.</summary>
        private DependencyPropertyChangedEventArgs _change;

        /// <summary>Initializes a new instance of the <see cref="EffectiveCommit"/> struct.</summary>
        /// <param name="owner">The owner of the property.</param>
        /// <param name="change">The prepared effective change.</param>
        /// <param name="publication">The exact accepting publication.</param>
        /// <param name="progress">The scope and change record at the start of the write.</param>
        /// <param name="acceptedValue">The accepted storage value.</param>
        /// <param name="observerPrevious">The typed previous value captured for observers.</param>
        internal EffectiveCommit(
            DependencyObject owner,
            DependencyPropertyChangedEventArgs change,
            in ValuePublication publication,
            ChangeProgress progress,
            object? acceptedValue,
            object? observerPrevious)
        {
            _owner = owner;
            _change = change;
            _publication = publication;
            Progress = progress;
            _acceptedValue = acceptedValue;
            _observerPrevious = observerPrevious;
            Changed = false;
        }

        /// <summary>Gets the scope and change record, updated when a real change is accepted.</summary>
        internal ChangeProgress Progress { get; private set; }

        /// <summary>Gets whether the accepted owner pair changed.</summary>
        internal bool Changed { get; private set; }

        /// <summary>Compares the accepted owner pair, records a real change before typed delivery can throw and offers the new child.</summary>
        /// <returns>Whether the pair is equal, or null when the typed values must be compared.</returns>
        internal bool? Compare()
        {
            var previous = _change.OldValueIdentity;
            var equal = Progress.IntrinsicEqual ?? (ReferenceEquals(previous, _change.NewValue) ||
                (previous is not DeferredPropertyValue && _change.Property.Storage.Comparer.Equals(previous, _change.NewValue)));
            Changed = !equal;
            if (Changed)
            {
                RecordChange();
            }

            // Native context callbacks (including Initialized) observe the accepted owner value.
            // Equality can reenter, so an obsolete publication must not offer its former child.
            if (_owner.CanPublishValue(_change.Property, _publication))
            {
                _owner.SynchronizeFreezableChild(_change.Property, _acceptedValue);
            }

            return ReferenceEquals(previous, _observerPrevious) ? equal : null;
        }

        /// <summary>Records a real change and opens the property-change scope when it is not open yet.</summary>
        private void RecordChange()
        {
            var progress = Progress;
            progress.Changed = true;
            Progress = progress;
            if (progress.Began)
            {
                return;
            }

            progress.State = _owner.BeginPropertyChange(_change);
            progress.Began = true;
            Progress = progress;
        }
    }

    /// <summary>Holds one exact expression publication history.</summary>
    private sealed class ExpressionPublicationHistory : IDisposable
    {
        /// <summary>Stores the exact value request.</summary>
        private readonly ulong _request;

        /// <summary>Stores the target owner for the lexical lifetime.</summary>
        private DependencyObject? _owner;

        /// <summary>Stores the target property for the lexical lifetime.</summary>
        private DependencyProperty? _property;

        /// <summary>Stores the owning expression for the lexical lifetime.</summary>
        private Expression? _expression;

        /// <summary>Stores the enclosing history.</summary>
        private ExpressionPublicationHistory? _previous;

        /// <summary>Initializes a new instance of the <see cref="ExpressionPublicationHistory"/> class.</summary>
        /// <param name="owner">The target owner.</param>
        /// <param name="property">The target property.</param>
        /// <param name="expression">The owning expression.</param>
        /// <param name="request">The exact value request.</param>
        /// <param name="previousValue">The captured effective identity.</param>
        /// <param name="previous">The enclosing history.</param>
        internal ExpressionPublicationHistory(DependencyObject owner, DependencyProperty property, Expression expression, ulong request, object? previousValue, ExpressionPublicationHistory? previous)
        {
            _owner = owner;
            _property = property;
            _expression = expression;
            _request = request;
            PreviousValue = previousValue;
            _previous = previous;
        }

        /// <summary>Gets the captured effective identity.</summary>
        internal object? PreviousValue { get; private set; }

        /// <summary>Gets or sets whether this history has reached notification.</summary>
        internal bool Consumed { get; set; }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (ReferenceEquals(_activeExpressionPublicationHistory, this))
            {
                _activeExpressionPublicationHistory = _previous;
            }

            PreviousValue = null;
            _owner = null;
            _property = null;
            _expression = null;
            _previous = null;
            Consumed = true;
        }

        /// <summary>Checks the exact lexical owner and value request.</summary>
        /// <param name="target">The publishing target.</param>
        /// <param name="targetProperty">The publishing property.</param>
        /// <param name="publication">The current authority.</param>
        /// <returns>Whether the captured history is still applicable.</returns>
        internal bool Matches(DependencyObject target, DependencyProperty targetProperty, in ValuePublication publication) =>
            !Consumed && ReferenceEquals(_owner, target) && ReferenceEquals(_property, targetProperty) &&
            ReferenceEquals(_expression, publication.Expression) && _request == publication.Request &&
            publication.Phase is { ExpressionKind: LocalExpressionPublication or TemplateExpressionPublication } && _expression!.IsValueRequestCurrent(_request);
    }

    /// <summary>Keeps completed attempts of one dispatcher's thread for reuse; only that thread rents and returns them.</summary>
    private sealed class PublicationPhasePool
    {
        /// <summary>The most attempts kept, which covers the usual nesting of property changes inside callbacks.</summary>
        private const int Capacity = 8;

        /// <summary>The completed attempts.</summary>
        private readonly ValuePublicationPhase?[] _phases = new ValuePublicationPhase?[Capacity];

        /// <summary>The number of completed attempts kept.</summary>
        private int _count;

        /// <summary>Takes a completed attempt.</summary>
        /// <returns>The attempt, or null when none is kept.</returns>
        internal ValuePublicationPhase? Rent()
        {
            if (_count == 0)
            {
                return null;
            }

            _count--;
            var phase = _phases[_count];
            _phases[_count] = null;
            return phase;
        }

        /// <summary>Keeps a completed attempt unless the pool is full.</summary>
        /// <param name="phase">The completed attempt.</param>
        internal void Return(ValuePublicationPhase phase)
        {
            if (_count < Capacity)
            {
                _phases[_count] = phase;
                _count++;
            }
        }
    }

    /// <summary>Holds one stack lifetime; completion clears every target and chain reference.</summary>
    /// <remarks>
    /// A completed attempt goes back to its dispatcher's pool unless it escaped: an attempt handed to an expression, an animation,
    /// a framework coercion or a deferred read as an identity can be compared after its lifetime and is never reused.
    /// </remarks>
    private sealed class ValuePublicationPhase : IDisposable
    {
        /// <summary>Stores whether this exact attempt has left its lexical lifetime.</summary>
        private bool _completed;

        /// <summary>Stores whether a holder outside the lexical lifetime received this attempt, which then is never reused.</summary>
        private bool _escaped;

        /// <summary>The pool this attempt returns to at completion, or null.</summary>
        private PublicationPhasePool? _pool;

        /// <summary>The candidate this attempt reuses for its admitted mutations.</summary>
        private EffectiveValueCandidate? _spareCandidate;

        /// <summary>Gets the live target, released at completion.</summary>
        internal DependencyObject? Owner { get; private set; }

        /// <summary>Gets the live property, released at completion.</summary>
        internal DependencyProperty? Property { get; private set; }

        /// <summary>Gets the enclosing attempt, released at completion.</summary>
        internal ValuePublicationPhase? Previous { get; private set; }

        /// <summary>Gets or sets the actual deferred payload while its publication lifetime remains open.</summary>
        internal DeferredPropertyValue? PublishedReference { get; set; }

        /// <summary>Gets or sets whether a later accepted mutation permanently obsoleted this attempt.</summary>
        internal bool Invalidated { get; set; }

        /// <summary>Gets or sets whether this attempt already committed its value and is delivering the change to callbacks and observers.</summary>
        internal bool IsDeliveringNotification { get; set; }

        /// <summary>Gets or sets whether this attempt only recomputes the effective value from the values that are stored, without writing one.</summary>
        internal bool IsRecoercion { get; set; }

        /// <summary>Gets or sets whether this attempt accepts the value that an enclosing attempt that delivers its change has already committed.</summary>
        internal bool AcceptsUnchangedValue { get; set; }

        /// <summary>Gets or sets the separately admitted generic mutation.</summary>
        internal EffectiveValueCandidate? Candidate { get; set; }

        /// <summary>Gets or sets the lexical framework current-write tracker.</summary>
        internal TrackedCurrentWrite? TrackedCurrentWrite { get; set; }

        /// <summary>Gets or sets the explicit framework capability, never inferred by public mutation or initialization.</summary>
        internal FrameworkCoercionAdmission? FrameworkCoercion { get; set; }

        /// <summary>Gets or sets whether generic coercion preparation may complete after nested acceptance.</summary>
        internal bool IsPreparingCandidate { get; set; }

        /// <summary>Gets or sets the animation storage awaiting acceptance.</summary>
        internal object? AnimationIdentity { get; set; }

        /// <summary>Gets or sets the evaluated animation output awaiting acceptance.</summary>
        internal object? AnimationOutput { get; set; }

        /// <summary>Gets or sets whether the evaluated animation actively contributes a value.</summary>
        internal bool AnimationProducesValue { get; set; }

        /// <summary>Gets or sets whether metadata constrained a noncandidate animated publication.</summary>
        internal bool HasAnimationCoercion { get; set; }

        /// <summary>Gets or sets whether this clock refresh consumes current ownership.</summary>
        internal bool ConsumesAnimationCurrent { get; set; }

        /// <summary>Gets or sets whether an actual cache initialization, rather than a raw mutation, is accepting.</summary>
        internal bool IsStorageInitialization { get; set; }

        /// <summary>Gets or sets the prepared metadata constraint awaiting actual effective acceptance.</summary>
        internal bool HasMetadataCoercion { get; set; }

        /// <summary>Gets or sets whether the next Core acceptance belongs to this prepared effective write.</summary>
        internal bool AcceptsMetadataCoercion { get; set; }

        /// <summary>Gets or sets the passive identity selected during this exact attempt's source resolution.</summary>
        internal ValueSourceIdentity? ResolvedSource { get; set; }

        /// <summary>Gets or sets the raw value selected in this exact lexical resolution.</summary>
        internal object? ResolvedBase { get; set; }

        /// <summary>Gets or sets whether this attempt captured a raw base.</summary>
        internal bool HasResolvedBase { get; set; }

        /// <summary>Gets the actual base source before this phase's raw admissions or callbacks.</summary>
        internal BaseValueSourceInternal PreviousBaseSource { get; private set; }

        /// <summary>Gets or sets whether actual acceptance changed an inheritable base source independently of its value.</summary>
        internal bool InheritedSourceChanged { get; set; }

        /// <summary>Gets or sets the actual accepted contribution before this Core write.</summary>
        internal InheritanceContribution PreviousInheritanceContribution { get; set; }

        /// <summary>Gets or sets the genuine prior effective identity of an inherited publication.</summary>
        internal object? InheritedPreviousValue { get; set; }

        /// <summary>Gets or sets the accepted new inherited identity for historical descendant delivery.</summary>
        internal object? InheritedNextValue { get; set; }

        /// <summary>Gets or sets whether this exact phase accepted an inherited effective write.</summary>
        internal bool HasAcceptedInheritedChange { get; set; }

        /// <summary>Gets or sets independent accepted history for an explicit inherited refresh.</summary>
        internal InheritedPropagationCertificate? InheritedPropagation { get; set; }

        /// <summary>Gets or sets the exact inherited request revisions captured before actual acceptance.</summary>
        internal InheritedValueContext InheritedContext { get; set; }

        /// <summary>Gets or sets the actual framework route captured before actual acceptance.</summary>
        internal DependencyObject? InheritedStructuralParent { get; set; }

        /// <summary>Gets whether this main attempt owns an expression source.</summary>
        internal byte ExpressionKind { get; private set; }

        /// <summary>Gets the priority certified at this producer's actual raw acceptance boundary.</summary>
        internal ExpressionValuePriority AcceptedRawPriority { get; private set; }

        /// <summary>Gets whether that raw mutation preserved its known higher selection and accepted modifier.</summary>
        internal bool PreservesHigherExpression { get; private set; }

        /// <inheritdoc/>
        public void Dispose()
        {
            var owner = Owner;
            if (_completed || owner is null || !ReferenceEquals(owner._propertyOwner, Thread.CurrentThread) || !ReferenceEquals(_activePublicationPhase, this))
            {
                return;
            }

            _completed = true;
            _activePublicationPhase = Previous;
            Owner = null;
            Property = null;
            Previous = null;
            PublishedReference = null;
            TrackedCurrentWrite = null;
            FrameworkCoercion = null;
            AnimationIdentity = null;
            AnimationOutput = null;
            InheritedPropagation = null;
            InheritedStructuralParent = null;
            InheritedNextValue = null;
            if (_escaped || _pool is not { } pool)
            {
                return;
            }

            // A pooled attempt keeps no values or candidate of its completed lifetime alive.
            InheritedPreviousValue = null;
            ResolvedBase = null;
            Candidate = null;
            _pool = null;
            pool.Return(this);
        }

        /// <summary>Starts the lifetime of a new or reused attempt, resetting every state of an earlier lifetime.</summary>
        /// <param name="owner">The target identity.</param>
        /// <param name="property">The property identity.</param>
        /// <param name="previous">The immediately enclosing synchronous attempt.</param>
        /// <param name="expressionKind">The main expression source, or an unprotected ordinary phase.</param>
        /// <param name="pool">The pool the attempt returns to at completion, or null.</param>
        internal void Begin(DependencyObject owner, DependencyProperty property, ValuePublicationPhase? previous, byte expressionKind, PublicationPhasePool? pool)
        {
            _spareCandidate?.Release();
            _completed = false;
            _escaped = false;
            _pool = pool;
            Owner = owner;
            Property = property;
            Previous = previous;
            ExpressionKind = expressionKind;
            Invalidated = false;
            IsDeliveringNotification = false;
            IsRecoercion = false;
            AcceptsUnchangedValue = false;
            Candidate = null;
            IsPreparingCandidate = false;
            AnimationProducesValue = false;
            HasAnimationCoercion = false;
            ConsumesAnimationCurrent = false;
            IsStorageInitialization = false;
            HasMetadataCoercion = false;
            AcceptsMetadataCoercion = false;
            ResolvedSource = null;
            ResolvedBase = null;
            HasResolvedBase = false;
            InheritedSourceChanged = false;
            PreviousInheritanceContribution = default;
            InheritedPreviousValue = null;
            InheritedNextValue = null;
            HasAcceptedInheritedChange = false;
            InheritedPropagation = null;
            InheritedContext = default;
            InheritedStructuralParent = null;
            AcceptedRawPriority = default;
            PreservesHigherExpression = false;
            PreviousBaseSource = owner.ReadStoredBaseValueSource(property);
        }

        /// <summary>Records that a holder outside the lexical lifetime received this attempt, so that it is never reused.</summary>
        internal void MarkEscaped() => _escaped = true;

        /// <summary>Records that an expression keeps this attempt as its publication identity while the returned scope lasts, so that it is never reused.</summary>
        /// <param name="scope">The scope an expression returned after it received this attempt, or null when it kept nothing.</param>
        /// <returns>The scope.</returns>
        internal IDisposable? HoldBy(IDisposable? scope)
        {
            _escaped |= scope is not null;
            return scope;
        }

        /// <summary>Prepares the candidate of one admitted mutation, reusing this attempt's candidate when no mutation uses it.</summary>
        /// <param name="current">Whether this is a current assignment.</param>
        /// <param name="proposal">The validated proposal.</param>
        /// <returns>The reset candidate.</returns>
        internal EffectiveValueCandidate RentCandidate(bool current, object? proposal)
        {
            if (_spareCandidate is { InUse: false } spare)
            {
                spare.Reset(current, proposal);
                return spare;
            }

            var candidate = new EffectiveValueCandidate(current, proposal) { InUse = true };
            _spareCandidate ??= candidate;
            return candidate;
        }

        /// <summary>Checks whether this attempt stays current when another attempt only accepts the value it committed.</summary>
        /// <param name="accepting">The attempt that accepts a value, or null.</param>
        /// <returns>Whether this attempt is delivering its change and the accepting attempt leaves the value unchanged.</returns>
        internal bool SurvivesUnchangedAcceptance(ValuePublicationPhase? accepting) => IsDeliveringNotification && accepting?.AcceptsUnchangedValue == true;

        /// <summary>Marks the attempt as delivering its committed change.</summary>
        /// <returns>Whether the attempt was delivering before.</returns>
        internal bool EnterDelivery()
        {
            var previous = IsDeliveringNotification;
            IsDeliveringNotification = true;
            return previous;
        }

        /// <summary>Restores the delivery mark of the attempt.</summary>
        /// <param name="previous">Whether the attempt was delivering before.</param>
        internal void ExitDelivery(bool previous) => IsDeliveringNotification = previous;

        /// <summary>Copies only callback-free source certificate scalars into the transient producer.</summary>
        /// <param name="priority">The actually accepted raw layer.</param>
        /// <param name="preservesHigherExpression">Whether its higher selected source and modifier were unchanged.</param>
        internal void AcceptRawSource(ExpressionValuePriority priority, bool preservesHigherExpression)
        {
            AcceptedRawPriority = priority;
            PreservesHigherExpression = preservesHigherExpression;
        }

        /// <summary>Checks strict source priority without clearing any sticky invalidation.</summary>
        /// <param name="priority">The actually accepted lower source.</param>
        /// <returns>Whether this phase is a higher main expression.</returns>
        internal bool ProtectsHigherExpression(ExpressionValuePriority priority) =>
            (ExpressionKind == LocalExpressionPublication && priority > ExpressionValuePriority.Local) ||
            (ExpressionKind == TemplateExpressionPublication && priority > ExpressionValuePriority.Template);

        /// <summary>Checks lexical identity without requiring this attempt to be the TLS head.</summary>
        /// <param name="owner">The actual target.</param>
        /// <param name="property">The actual property.</param>
        /// <returns>Whether this exact attempt may continue.</returns>
        internal bool IsCurrent(DependencyObject owner, DependencyProperty property) =>
            !_completed && !Invalidated && ReferenceEquals(Owner, owner) && ReferenceEquals(Property, property);

        /// <summary>Checks lexical ownership while allowing cleanup after invalidation.</summary>
        /// <param name="owner">The actual target.</param>
        /// <param name="property">The actual property.</param>
        /// <returns>Whether this live phase belongs to the supplied identities.</returns>
        internal bool IsOwnedBy(DependencyObject owner, DependencyProperty property) =>
            !_completed && ReferenceEquals(Owner, owner) && ReferenceEquals(Property, property);
    }
}

/// <summary>Captures local projections across reentrant deferred current publications.</summary>
public partial class DependencyObject
{
    /// <summary>Tracks only active enumeration callbacks on the current thread.</summary>
    [ThreadStatic]
    private static LocalEnumerationMutationScope? _activeLocalEnumeration;

    /// <summary>Checks a captured provider result without accepting it into effective storage.</summary>
    /// <param name="property">The requested identity.</param>
    /// <param name="value">The captured provider result.</param>
    /// <returns>The validated result, even when its provider replaced the selected source.</returns>
    private static object? ReadEnumerationProviderValue(DependencyProperty property, object? value)
    {
        ValidateDeferredValueType(property, value);
        ValidateChildAccess(value);
        return value;
    }

    /// <summary>Reads a retained physical base without replacing its captured slot.</summary>
    /// <param name="property">The visited identity.</param>
    /// <param name="raw">The captured local source.</param>
    /// <param name="coerced">The accepted physical modifier.</param>
    /// <param name="invokedProvider">Whether a physical provider ran.</param>
    /// <returns>The local identity or the validated physical base.</returns>
    private static object? ReadCoercedEnumerationValue(DependencyProperty property, object? raw, CoercedCurrentValue coerced, out bool invokedProvider)
    {
        invokedProvider = false;
        if (raw is Expression || ReferenceEquals(raw, DependencyProperty.UnsetValue) || coerced.BaseReference is null)
        {
            return raw;
        }

        invokedProvider = true;
        return ReadEnumerationProviderValue(property, coerced.BaseReference.Read());
    }

    /// <summary>Captures ordinary and physical local projections with their existing snapshot policy.</summary>
    /// <returns>The independent local assignment enumeration.</returns>
    private LocalValueEnumerator CaptureOrdinaryLocalValues()
    {
        if (CaptureProjectedLocalExpressions() is { Count: > 0 } expressions)
        {
            return CaptureProjectedLocalValues(expressions);
        }

        if (_localValues is CurrentValueStorage current && HasProjectedCurrentLocals(current))
        {
            return CaptureCurrentLocalValues(current);
        }

        if (_localValues is not { Count: > 0 } localValues)
        {
            return new([]);
        }

        var entries = new LocalValueEntry[localValues.Count];
        var count = 0;
        if (NeedsDeferredLocalSnapshot(localValues))
        {
            var locals = new KeyValuePair<DependencyProperty, object?>[localValues.Count];
            ((ICollection<KeyValuePair<DependencyProperty, object?>>)localValues).CopyTo(locals, 0);
            foreach (var pair in locals)
            {
                AppendLocalValueEntry(entries, pair, ref count);
            }
        }
        else
        {
            foreach (var pair in localValues)
            {
                AppendLocalValueEntry(entries, pair, ref count);
            }
        }

        if (count != entries.Length)
        {
            Array.Resize(ref entries, count);
        }

        return new(entries);
    }

    /// <summary>Finds unresolved current inputs that can replace another local owner during enumeration.</summary>
    /// <returns>Whether mutable enumeration can invoke a deferred current provider.</returns>
    private bool HasDeferredCurrentLocalProjection()
    {
        if (_localValues is not CurrentValueStorage storage)
        {
            return false;
        }

        foreach (var property in storage.CurrentValues.Keys)
        {
            if (ReadCurrentValueModifier(property) is { Coerced: null, Deferred.Factory: not null })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Visits live registration-ordered slots using the initially captured effective-entry bound.</summary>
    /// <returns>The completed independent enumeration after all admitted providers have run.</returns>
    private LocalValueEnumerator CaptureDeferredCurrentLocalValues()
    {
        var properties = CaptureLocalEnumerationProperties();
        using var mutation = BeginLocalEnumerationMutation();
        var initialCount = properties.Length;
        var entries = new List<LocalValueEntry>(initialCount);
        for (var index = 0; index < initialCount; index++)
        {
            mutation.HasMutated = false;
            var property = properties[index];
            var value = ReadLocalEnumerationValue(property, out var invokedProvider);
            if (!ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                entries.Add(new(property, value));
            }

            if (invokedProvider && mutation.HasMutated && index + 1 < initialCount)
            {
                properties = CaptureLocalEnumerationProperties(properties);
            }
        }

        return new([.. entries]);
    }

    /// <summary>Captures explicit effective sources and accepted modifiers without evaluating a provider.</summary>
    /// <param name="previous">The already sorted topology, reusable when only values changed.</param>
    /// <returns>The currently occupied effective slots in registration order.</returns>
    private DependencyProperty[] CaptureLocalEnumerationProperties(DependencyProperty[]? previous = null)
    {
        var identities = new HashSet<DependencyProperty>();
        AddLayerIdentities(identities, _localValues);
        AddLayerIdentities(identities, _styleValues);
        AddLayerIdentities(identities, _parentTemplateTriggerValues);
        AddLayerIdentities(identities, _templateValues);
        AddLayerIdentities(identities, _styleTriggerValues);
        AddLayerIdentities(identities, _templateTriggerValues);
        AddOwnedInheritedEnumerationProperties(identities);

        if (CaptureProjectedLocalExpressions() is { } expressions)
        {
            identities.UnionWith(expressions.Keys);
        }

        if (_localValues is CurrentValueStorage storage)
        {
            foreach (var property in storage.CurrentValues.Keys)
            {
                if (ReadCurrentValueModifier(property) is not null)
                {
                    _ = identities.Add(property);
                }
            }
        }

        AddAcceptedLocalEnumerationProperties(identities);
        if (previous is not null && identities.Count == previous.Length && identities.IsSupersetOf(previous))
        {
            return previous;
        }

        var properties = new DependencyProperty[identities.Count];
        identities.CopyTo(properties);
        Array.Sort(properties, static (left, right) => left.GlobalIndex.CompareTo(right.GlobalIndex));
        return properties;
    }

    /// <summary>Includes certified nonlocal effective slots while excluding borrowed inherited values and ordinary defaults.</summary>
    /// <param name="identities">The live effective slot identities.</param>
    private void AddAcceptedLocalEnumerationProperties(HashSet<DependencyProperty> identities)
    {
        if (_storedProperties is not { } stored)
        {
            return;
        }

        foreach (var property in stored)
        {
            if (UsesIndirectInheritedStorage(property))
            {
                continue;
            }

            var source = ReadStoredBaseValueSource(property);
            if (source is not (BaseValueSourceInternal.Default or BaseValueSourceInternal.Unknown) ||
                HasAcceptedInheritanceModifier(property))
            {
                _ = identities.Add(property);
            }
        }
    }

    /// <summary>Includes explicitly owned and promoted inherited slots while excluding parent aliases.</summary>
    /// <param name="identities">The live effective slot identities.</param>
    private void AddOwnedInheritedEnumerationProperties(HashSet<DependencyProperty> identities)
    {
        if (_inheritedValues is not { } inherited)
        {
            return;
        }

        foreach (var property in inherited.Keys)
        {
            if (!UsesIndirectInheritedStorage(property))
            {
                _ = identities.Add(property);
            }
        }
    }

    /// <summary>Projects the selected entry independently of source changes made by its captured provider.</summary>
    /// <param name="property">The currently visited effective identity.</param>
    /// <param name="invokedProvider">Whether a provider could have changed the live slot topology.</param>
    /// <returns>The captured local identity or validated live projection.</returns>
    private object? ReadLocalEnumerationValue(DependencyProperty property, out bool invokedProvider)
    {
        var raw = ReadProjectedLocalExpression(property) ??
            (TryGetLayerValue(_localValues, property, out var local) ? local : DependencyProperty.UnsetValue);
        invokedProvider = false;
        if (raw is Expression { PreservesLocalIdentityUnderCurrentValue: true } ||
            ReadCurrentValueModifier(property) is not { } request)
        {
            return raw;
        }

        if (request.Coerced is { } coerced)
        {
            return ReadCoercedEnumerationValue(property, raw, coerced, out invokedProvider);
        }

        if (request.Deferred?.Factory is not { } factory)
        {
            return request.Value;
        }

        invokedProvider = true;
        return ReadEnumerationProviderValue(property, factory());
    }

    /// <summary>Records actual accepted writes for every active enumeration of this owner.</summary>
    private void RecordLocalEnumerationMutation()
    {
        for (var scope = _activeLocalEnumeration; scope is not null; scope = scope.Previous)
        {
            if (ReferenceEquals(scope.Owner, this))
            {
                scope.HasMutated = true;
            }
        }
    }

    /// <summary>Publishes a fully constructed lexical mutation tracker.</summary>
    /// <returns>The scope restored after enumeration completes.</returns>
    private LocalEnumerationMutationScope BeginLocalEnumerationMutation()
    {
        var scope = new LocalEnumerationMutationScope(this, _activeLocalEnumeration);
        _activeLocalEnumeration = scope;
        return scope;
    }

    /// <summary>Balances lexical mutation tracking across nested enumeration and provider exceptions.</summary>
    private sealed class LocalEnumerationMutationScope : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="LocalEnumerationMutationScope"/> class.</summary>
        /// <param name="owner">The actively enumerated owner.</param>
        /// <param name="previous">The enclosing fully constructed tracker.</param>
        internal LocalEnumerationMutationScope(DependencyObject owner, LocalEnumerationMutationScope? previous)
        {
            Owner = owner;
            Previous = previous;
        }

        /// <summary>Gets the enumerated owner.</summary>
        internal DependencyObject Owner { get; }

        /// <summary>Gets the enclosing enumeration, including enumerations of other owners.</summary>
        internal LocalEnumerationMutationScope? Previous { get; }

        /// <summary>Gets or sets whether an accepted mutation occurred during the current projection.</summary>
        internal bool HasMutated { get; set; }

        /// <summary>Restores the enclosing enumeration after success or provider failure.</summary>
        public void Dispose() => _activeLocalEnumeration = Previous;
    }
}
