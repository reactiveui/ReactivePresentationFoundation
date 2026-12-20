// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Separates admitted mutation preparation from accepted effective ownership.</summary>
public partial class DependencyObject
{
    /// <summary>Determines whether a recomputation retains the current write.</summary>
    /// <param name="recoerce">Whether the value is recoerced.</param>
    /// <param name="invalidate">Whether the input is invalidated.</param>
    /// <returns>Whether the tracked identity should be retained.</returns>
    private static bool PreservesTrackedWrite(bool recoerce, bool invalidate) => recoerce && !invalidate;

    /// <summary>Retains a tracked identity only for a passive recomputation.</summary>
    /// <param name="property">The property being accepted.</param>
    /// <param name="storage">The accepted value storage.</param>
    /// <param name="candidate">The candidate value.</param>
    /// <param name="phase">The publication phase.</param>
    /// <returns>The identity to retain, if any.</returns>
    private static object? GetTrackedWriteIdentity(DependencyProperty property, CurrentValueStorage storage, EffectiveValueCandidate candidate, ValuePublicationPhase phase) =>
        phase.TrackedCurrentWrite?.Identity ??
        (candidate.PreservesTrackedCurrent ? storage.AcceptedEntries.GetValueOrDefault(property).CurrentWriteIdentity : null);

    /// <summary>Checks whether a modifier holds this exact accepted entry rather than an earlier or a later replacement of it.</summary>
    /// <param name="modifier">The modifier.</param>
    /// <param name="entry">The accepted entry.</param>
    /// <returns>Whether the modifier holds the entry.</returns>
    private static bool HoldsEntry(CurrentValueRequest modifier, in EffectiveValueEntry entry) => modifier.Entry is { } held && held.Identity == entry.Identity;

    /// <summary>Creates immutable accepted composition before replacing its predecessor.</summary>
    /// <param name="candidate">The admitted prepared candidate.</param>
    /// <param name="value">The prepared effective value.</param>
    /// <param name="entry">The accepted raw composition.</param>
    /// <returns>The composed replacement, or no modifier for an identity raw value.</returns>
    private static CurrentValueRequest? ComposeEffectiveEntry(EffectiveValueCandidate candidate, object? value, in EffectiveValueEntry entry)
    {
        if (!candidate.HasCurrent && !candidate.Coerced)
        {
            return null;
        }

        return new(entry.Sequence, candidate.HasCurrent ? candidate.CurrentInput : candidate.RawBase, null, entry.Origin)
        {
            HasCurrentValue = true,
            Entry = entry,
            Coerced = candidate.Coerced ? new(candidate.BaseReference, value) : null,
        };
    }

    /// <summary>Releases accepted ownership without reviving retired reservations.</summary>
    /// <param name="request">The replaced accepted owner.</param>
    private static void RetireEffectiveEntry(CurrentValueRequest? request)
    {
        while (request is not null)
        {
            var previous = request.Previous;
            RetireCurrentValue(request);
            request.Previous = null;
            request = previous;
        }
    }

    /// <summary>Retires only accepted raw compositions captured by an actual replacing source.</summary>
    /// <param name="property">The property.</param>
    /// <param name="storage">The actual accepted storage.</param>
    /// <param name="origin">The accepted replacing priority.</param>
    /// <param name="stamp">The source authority captured before callbacks.</param>
    private static void RetireAcceptedEntrySource(DependencyProperty property, CurrentValueStorage storage, CurrentValueOrigin origin, in CurrentValueSourceStamp stamp)
    {
        if (!stamp.CanReplace || !SharesCurrentValueAuthority(stamp.Storage, storage) || !storage.AcceptedEntries.TryGetValue(property, out var entry) ||
            entry.Sequence > stamp.Sequence || origin > entry.Origin)
        {
            return;
        }

        _ = storage.AcceptedEntries.Remove(property);
    }

    /// <summary>Rebases known source priority without interpreting an unresolved default-style lookup as absent.</summary>
    /// <param name="previous">The last accepted source.</param>
    /// <param name="known">The currently known raw winner.</param>
    /// <param name="priority">The actual source just accepted.</param>
    /// <returns>The authoritative rebased source priority.</returns>
    private static CurrentValueOrigin GetRebasedEntryOrigin(CurrentValueOrigin previous, CurrentValueOrigin known, ExpressionValuePriority priority)
    {
        if (known != CurrentValueOrigin.Unknown)
        {
            return known;
        }

        return priority == ExpressionValuePriority.Inherited && previous is CurrentValueOrigin.Inherited or CurrentValueOrigin.Fallback
            ? CurrentValueOrigin.Inherited
            : previous;
    }

    /// <summary>Ends preparation before callback-bearing publication begins.</summary>
    /// <param name="phase">The live publication authority.</param>
    private static void CompleteEffectivePreparation(ValuePublicationPhase? phase)
    {
        if (phase?.Candidate is not { } candidate)
        {
            return;
        }

        candidate.HasCurrent &= !candidate.Coerced;
        phase.IsPreparingCandidate = false;
    }

    /// <summary>Selects the native current layer before metadata observes its input.</summary>
    /// <param name="property">The declared property identity.</param>
    /// <param name="input">The current proposal above its unmodified base.</param>
    /// <param name="phase">The live publication authority.</param>
    /// <returns>The distinct current input or the retained base box.</returns>
    private static object? PrepareCurrentCoercion(DependencyProperty property, object? input, ValuePublicationPhase? phase)
    {
        if (phase?.Candidate is not { } candidate || !candidate.OwnsCurrentInput || candidate.CompletesPendingDefault || candidate.InvalidatesCurrent)
        {
            return input;
        }

        var currentBase = candidate.UsesAnimationOutput ? candidate.UnmodifiedEffective : candidate.RawBase;
        candidate.HasCurrent = !ReferenceEquals(input, currentBase) && !property.Storage.Comparer.Equals(input, currentBase);
        return candidate.HasCurrent ? input : currentBase;
    }

    /// <summary>Retains an unresolved candidate only until its actual source can adjudicate an inherited acceptance.</summary>
    /// <param name="phase">The older lexical owner.</param>
    /// <param name="priority">The genuinely accepted raw priority.</param>
    /// <returns>Whether source classification must finish before deciding replacement.</returns>
    private static bool PreservesUnresolvedCandidateSource(ValuePublicationPhase phase, ExpressionValuePriority priority)
    {
        if (phase.Candidate is not { IsCurrent: true, Origin: CurrentValueOrigin.Unknown } candidate || priority != ExpressionValuePriority.Inherited)
        {
            return false;
        }

        candidate.HasInheritedAcceptance = true;
        return true;
    }

    /// <summary>Distinguishes generic accepted completion from independent source replacement.</summary>
    /// <param name="older">The older candidate.</param>
    /// <param name="accepted">The actual accepted publication, absent for independent raw writes.</param>
    /// <param name="priority">The accepted raw priority.</param>
    /// <returns>Whether the older lexical preparation remains entitled to complete.</returns>
    private static bool PreservesAdmittedCandidate(ValuePublicationPhase older, ValuePublicationPhase? accepted, ExpressionValuePriority priority)
    {
        if (accepted?.IsStorageInitialization == true && older.Candidate is not null)
        {
            return true;
        }

        if (older.FrameworkCoercion is not null)
        {
            return false;
        }

        if (PreservesPendingLocalSource(older, priority))
        {
            return true;
        }

        if (older.IsPreparingCandidate && older.Candidate is not null && accepted?.Candidate is not null)
        {
            return true;
        }

        return PreservesUnresolvedCandidateSource(older, priority);
    }

    /// <summary>Preserves an admitted local assignment above actual lower-priority getter or coercer writes.</summary>
    /// <param name="phase">The pending local admission.</param>
    /// <param name="priority">The genuinely accepted lower raw priority.</param>
    /// <returns>Whether the known local source remains authoritative.</returns>
    private static bool PreservesPendingLocalSource(ValuePublicationPhase phase, ExpressionValuePriority priority) =>
        phase.IsPreparingCandidate && phase.Candidate is { IsCurrent: false } && priority > ExpressionValuePriority.Local;

    /// <summary>Adjudicates an actual inherited acceptance after source lookup finishes.</summary>
    /// <param name="candidate">The captured raw winner.</param>
    /// <param name="phase">The lexical authority to invalidate monotonically.</param>
    private static void AdjudicateInheritedCandidateSource(EffectiveValueCandidate candidate, ValuePublicationPhase phase)
    {
        if (!candidate.HasInheritedAcceptance || candidate.Origin < CurrentValueOrigin.Inherited)
        {
            return;
        }

        phase.Invalidated = true;
    }

    /// <summary>Prepares an admitted ordinary mutation without replacing its accepted predecessor.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The validated proposal.</param>
    /// <param name="current">Whether the proposal preserves its raw source.</param>
    /// <param name="recoerce">Whether an accepted physical reference supplies the base.</param>
    /// <param name="validate">Whether this admitted current proposal still needs validation.</param>
    /// <param name="invalidate">Whether refresh consumes the previously selected current input.</param>
    /// <param name="admission">The optional framework phase and lexical current-write tracker.</param>
    private void SetAdmittedValue(
        DependencyProperty property,
        object? value,
        bool current,
        bool recoerce = false,
        bool validate = false,
        bool invalidate = false,
        (ValuePublicationPhase? Phase, TrackedCurrentWrite? Tracker) admission = default)
    {
        var (admittedPhase, trackedCurrentWrite) = admission;
        CaptureDetachedInheritedChildBoundary(property);
        var prepared = PrepareExpressionInvalidation(property, invalidate, out var invalidatedExpression);
        using var ownedPhase = BeginOwnedValuePublication(property, admittedPhase);
        var phase = admittedPhase ?? ownedPhase!;
        phase.TrackedCurrentWrite = trackedCurrentWrite;
        if (!CanUseAdmittedPublication(property, admittedPhase))
        {
            return;
        }

        using var pendingInvalidation = phase.HoldBy(invalidatedExpression?.BeginTargetInvalidation(phase, prepared.HasValue));
        SetAdmittedValueCore(property, value, current, recoerce, validate, invalidate, (phase, prepared, invalidatedExpression));
        CompleteInvalidatedExpression(property, phase, invalidatedExpression);
    }

    /// <summary>Captures a pending expression proposal before its converter can reenter the target.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="invalidate">Whether this is an explicit invalidation.</param>
    /// <param name="expression">The expression selected for invalidation.</param>
    /// <returns>The prepared raw value and its previous effective history, if applicable.</returns>
    private (bool HasValue, object? Value, object? Previous) PrepareExpressionInvalidation(DependencyProperty property, bool invalidate, out Expression? expression)
    {
        expression = invalidate ? ReadProjectedLocalExpression(property) : null;
        return expression is not null && expression.TryPrepareTargetInvalidation(out var value, out var previous)
            ? (true, value, previous)
            : default;
    }

    /// <summary>Completes the invalidation only while the original phase remains current.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="phase">The exact publication phase.</param>
    /// <param name="expression">The captured expression.</param>
    private void CompleteInvalidatedExpression(DependencyProperty property, ValuePublicationPhase phase, Expression? expression)
    {
        if (!phase.IsCurrent(this, property))
        {
            return;
        }

        expression?.CompleteTargetInvalidation();
    }

    /// <summary>Prepares and publishes one admitted value candidate.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The proposed value.</param>
    /// <param name="current">Whether the proposal modifies the current value.</param>
    /// <param name="recoerce">Whether the value should be recoerced.</param>
    /// <param name="validate">Whether the current input needs validation.</param>
    /// <param name="invalidate">Whether the current input is invalidated.</param>
    /// <param name="context">The admitted publication phase and pending expression proposal.</param>
    private void SetAdmittedValueCore(
        DependencyProperty property,
        object? value,
        bool current,
        bool recoerce,
        bool validate,
        bool invalidate,
        (ValuePublicationPhase Phase, (bool HasValue, object? Value, object? Previous) Prepared, Expression? Expression) context)
    {
        var (phase, prepared, expression) = context;
        var candidate = phase.RentCandidate(current, value);
        candidate.BaseReference = recoerce ? ReadCurrentValueModifier(property)?.Coerced?.BaseReference : null;
        candidate.AllowsFrozenCompletion = IsSealed;
        candidate.HadLocalSource = _localValues?.ContainsKey(property) == true;
        candidate.LocalSource = _localValues?.GetValueOrDefault(property);
        candidate.Origin = ReadCurrentValueOrigin(property);
        candidate.InvalidatesCurrent = invalidate;
        candidate.Source = CaptureCurrentValueSource();
        candidate.HasCurrentInput = validate;
        candidate.PreservesTrackedCurrent = PreservesTrackedWrite(recoerce, invalidate);
        candidate.PreparedExpression = prepared.HasValue ? expression : null;
        phase.Candidate = candidate;
        phase.IsRecoercion = recoerce;
        phase.IsPreparingCandidate = false;
        try
        {
            if (validate)
            {
                ValidateAdmittedCurrent(property, value, phase, candidate);
            }

            InvalidateExpressionValueRequest(property, ExpressionValuePriority.Local, !current);
            InvalidateInheritedValueRequest(property);
            candidate.RawBase = ResolvePreparedInvalidationBase(property, value, candidate, phase, prepared);
            AdjudicateInheritedCandidateSource(candidate, phase);

            if (recoerce)
            {
                value = PrepareRecoercionInput(property, candidate);
            }

            PrepareCachedAnimationInput(property, candidate, recoerce);

            var previous = prepared.HasValue ? prepared.Previous : ReadCandidatePrevious(property, phase, candidate);
            UpdateEffectiveValue(property, value, previous, new(Phase: phase));
        }
        finally
        {
            phase.Candidate = null;
            phase.IsPreparingCandidate = false;
            try
            {
                ReleaseLocalExpression(candidate.RetiredExpression);
            }
            finally
            {
                candidate.Release();
            }
        }
    }

    /// <summary>Selects a prepared fallback as the raw local base of its invalidation.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The ordinary admitted value.</param>
    /// <param name="candidate">The current raw candidate.</param>
    /// <param name="phase">The publication phase.</param>
    /// <param name="prepared">The prepared fallback and history.</param>
    /// <returns>The selected raw base.</returns>
    private object? ResolvePreparedInvalidationBase(
        DependencyProperty property,
        object? value,
        EffectiveValueCandidate candidate,
        ValuePublicationPhase phase,
        (bool HasValue, object? Value, object? Previous) prepared)
    {
        if (!prepared.HasValue)
        {
            return ResolveAdmittedCandidateBase(property, value, candidate, phase);
        }

        candidate.HadLocalSource = true;
        candidate.LocalSource = prepared.Value;
        candidate.Origin = CurrentValueOrigin.Local;
        phase.ResolvedSource = new(BaseValueSourceInternal.Local, true);
        return prepared.Value;
    }

    /// <summary>Selects the accepted animation slot for current assignment and recoercion.</summary>
    /// <param name="property">The animated property.</param>
    /// <param name="candidate">The admitted mutation.</param>
    /// <param name="recoerce">Whether an accepted current input may participate.</param>
    private void PrepareCachedAnimationInput(DependencyProperty property, EffectiveValueCandidate candidate, bool recoerce)
    {
        if (!candidate.IsCurrent || candidate.InvalidatesCurrent || !TryReadAnimationOutput(property, out var animated))
        {
            return;
        }

        candidate.UsesAnimationOutput = true;
        candidate.UnmodifiedEffective = animated;
        if (!recoerce)
        {
            return;
        }

        candidate.HasCurrentInput = ReadCurrentValueModifier(property) is { Coerced: null } selected &&
            (selected.Entry?.HasCurrent ?? true);
    }

    /// <summary>Resolves recoercion input inside the admitted lifetime.</summary>
    /// <param name="property">The property.</param>
    /// <param name="candidate">The captured source composition.</param>
    /// <returns>The actual current input or preserved physical base.</returns>
    private object? PrepareRecoercionInput(DependencyProperty property, EffectiveValueCandidate candidate)
    {
        var value = candidate.InvalidatesCurrent ? candidate.RawBase : ApplyCurrentValue(property, candidate.RawBase);
        candidate.Proposal = value;
        candidate.CurrentInput = value;
        if (candidate.BaseReference is not null)
        {
            candidate.RawBase = value;
        }

        return value;
    }

    /// <summary>Captures actual getter history while preserving newer genuine current ownership under an older local source.</summary>
    /// <param name="property">The property.</param>
    /// <param name="phase">The admitted publication.</param>
    /// <param name="candidate">The pending raw assignment.</param>
    /// <returns>The actual accepted previous value after getter callbacks.</returns>
    private object? ReadCandidatePrevious(DependencyProperty property, ValuePublicationPhase phase, EffectiveValueCandidate candidate)
    {
        try
        {
            phase.IsPreparingCandidate = !candidate.IsCurrent;

            // WPF SetValueCommon captures GetValueEntry(RawEntry), which leaves a
            // never-read mutable default deferred. At this verified raw boundary,
            // WPF history takes precedence over RPF's virtual getter/fallback hooks,
            // including the exact style result when that provider supplies history.
            // Ordinary reads and assignments outside this boundary still use them.
            var previous = !candidate.IsCurrent && TryCaptureFactoryDefaultPrevious(property, phase, out var factoryPrevious)
                ? factoryPrevious
                : ReadPublicationPreviousValue(property, ReadCurrentAssignmentPreviousValue(property));
            PreserveNewerGetterCurrent(property, candidate);
            return previous;
        }
        finally
        {
            phase.IsPreparingCandidate = false;
        }
    }

    /// <summary>Transfers only a genuinely newer accepted current input, preserving its independent raw source certificate.</summary>
    /// <param name="property">The property.</param>
    /// <param name="candidate">The older admitted local source.</param>
    private void PreserveNewerGetterCurrent(DependencyProperty property, EffectiveValueCandidate candidate)
    {
        if (candidate.IsCurrent || ReadCurrentValueModifier(property) is not { Coerced: null } modifier)
        {
            return;
        }

        if (_localValues is CurrentValueStorage storage && SharesCurrentValueAuthority(candidate.Source.Storage, storage) && modifier.Sequence <= candidate.Source.Sequence)
        {
            return;
        }

        candidate.CurrentInput = ReadCurrentValueBase(property, modifier);
        candidate.PreservesNewerCurrent = true;
    }

    /// <summary>Replaces accepted composition at the callback-free effective storage boundary.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="value">The prepared effective value.</param>
    /// <param name="phase">The exact lexical publication.</param>
    private void AcceptEffectiveEntry(DependencyProperty property, object? value, ValuePublicationPhase? phase)
    {
        AcceptPreparedAnimation(property, phase);

        if (phase?.Candidate is not { } candidate)
        {
            AcceptIndependentEffectiveCache(property, value, phase);
            return;
        }

        var publishedFrozen = _frozenValues;
        var frozenReplacement = publishedFrozen is null ? null : new Dictionary<DependencyProperty, object?>(publishedFrozen) { [property] = value };
        var frozenStored = publishedFrozen is null ? null : CreateFrozenStoredProperties(property);
        var storage = CreateAcceptanceStorage(publishedFrozen is not null);
        var old = storage.CurrentValues.GetValueOrDefault(property);
        var origin = candidate.IsCurrent ? candidate.Origin : CurrentValueOrigin.Local;
        var entry = new EffectiveValueEntry(
            storage.NextSequence(),
            origin,
            candidate.IsCurrent ? candidate.LocalSource as Expression : null,
            candidate.RawBase,
            candidate.HasCurrent ? candidate.CurrentInput : null,
            candidate.HasCurrent,
            value)
        {
            CurrentWriteIdentity = GetTrackedWriteIdentity(property, storage, candidate, phase),
            Identity = storage.NextEntryIdentity(),
        };
        var replacement = ComposeEffectiveEntry(candidate, value, entry);
        AcceptCandidateRawSource(property, storage, candidate);
        AcceptCandidatePreparedExpression(property, candidate);
        storage.AcceptedEntries[property] = entry;
        if (replacement is null)
        {
            _ = storage.CurrentValues.Remove(property);
        }
        else
        {
            storage.CurrentValues[property] = replacement;
        }

        if (frozenReplacement is null)
        {
            RetireEffectiveEntry(old);
        }

        PublishAcceptedStorage(storage, frozenReplacement, frozenStored);
        InvalidateOlderValuePublications(property, phase);
    }

    /// <summary>Accepts a prepared projected expression alongside its raw base.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="candidate">The prepared candidate.</param>
    private void AcceptCandidatePreparedExpression(DependencyProperty property, EffectiveValueCandidate candidate)
    {
        if (candidate.PreparedExpression is not { } expression)
        {
            return;
        }

        AcceptPreparedExpressionIdentity(property, expression);
    }

    /// <summary>Accepts independent animated metadata composition without changing expression preparation authority.</summary>
    /// <param name="property">The accepted property.</param>
    /// <param name="value">The accepted effective value.</param>
    /// <param name="phase">The exact accepting publication.</param>
    private void AcceptIndependentEffectiveCache(DependencyProperty property, object? value, ValuePublicationPhase? phase)
    {
        var origin = ReadCurrentValueOrigin(property);
        if (phase is not { AnimationIdentity: not null, HasAnimationCoercion: true } || IsSealed ||
            !TryReadKnownRawBase(property, origin, out var raw, out var expression))
        {
            UpdateAcceptedEntryCache(property, value);
            return;
        }

        var storage = CreateAcceptanceStorage(false);
        var old = storage.CurrentValues.GetValueOrDefault(property);
        var entry = new EffectiveValueEntry(storage.NextSequence(), origin, expression, raw, null, false, value) { Identity = storage.NextEntryIdentity() };
        storage.AcceptedEntries[property] = entry;
        storage.CurrentValues[property] = new(entry.Sequence, raw, null, origin)
        {
            HasCurrentValue = true,
            Entry = entry,
            Coerced = new(null, value),
        };
        RetireEffectiveEntry(old);
        _localValues = storage;
    }

    /// <summary>Publishes fully built snapshots while mutable acceptance retains its existing direct-store path.</summary>
    /// <param name="storage">The prepared raw and modifier storage.</param>
    /// <param name="frozen">The optional replacement immutable effective snapshot.</param>
    /// <param name="stored">The optional replacement immutable identity set.</param>
    private void PublishAcceptedStorage(CurrentValueStorage storage, Dictionary<DependencyProperty, object?>? frozen, HashSet<DependencyProperty>? stored)
    {
        if (frozen is null)
        {
            _localValues = storage;
            return;
        }

        Volatile.Write(ref _frozenValues, frozen);
        Volatile.Write(ref _localValues, storage);
        Volatile.Write(ref _storedProperties, stored);
    }

    /// <summary>Consumes a clock-replaced override while preserving its raw source.</summary>
    /// <param name="property">The animated property.</param>
    private void ConsumeAnimationCurrent(DependencyProperty property)
    {
        if (_localValues is not CurrentValueStorage storage || ReadCurrentValueModifier(property) is not { } modifier)
        {
            return;
        }

        if (modifier.Entry is { } entry)
        {
            storage.AcceptedEntries[property] = entry with { Current = null, HasCurrent = false, Identity = storage.NextEntryIdentity() };
        }

        _ = storage.CurrentValues.Remove(property);
        RetireEffectiveEntry(modifier);
    }

    /// <summary>Promotes a staged output and consumes only an accepted clock refresh's current input.</summary>
    /// <param name="property">The animated property.</param>
    /// <param name="phase">The accepting lexical authority.</param>
    private void AcceptPreparedAnimation(DependencyProperty property, ValuePublicationPhase? phase)
    {
        if (phase?.AnimationIdentity is { } animationIdentity)
        {
            AcceptAnimationOutput(property, animationIdentity, phase.AnimationOutput, phase.AnimationProducesValue);
        }

        if (phase?.ConsumesAnimationCurrent != true)
        {
            return;
        }

        ConsumeAnimationCurrent(property);
    }

    /// <summary>Uses a cached animation slot for current operations, evaluating other extensions normally.</summary>
    /// <param name="property">The property.</param>
    /// <param name="input">The ordinary extension input.</param>
    /// <param name="phase">The exact publication.</param>
    /// <returns>The input selected above animation and below metadata coercion.</returns>
    private object? PrepareAnimationInput(DependencyProperty property, object? input, ValuePublicationPhase? phase)
    {
        if (phase?.Candidate is not { UsesAnimationOutput: true } candidate)
        {
            return EvaluateEffectiveValue(property, input);
        }

        return candidate.OwnsCurrentInput && !candidate.InvalidatesCurrent ? candidate.CurrentInput : candidate.UnmodifiedEffective;
    }

    /// <summary>Tracks metadata coercion above a clock refresh without granting setter admission privileges.</summary>
    /// <param name="property">The animated property.</param>
    /// <param name="raw">The resolved raw source.</param>
    /// <param name="phase">The clock refresh authority.</param>
    private void PrepareAnimationRefreshCandidate(DependencyProperty property, object? raw, ValuePublicationPhase? phase)
    {
        if (phase is not { ConsumesAnimationCurrent: true, Candidate: null })
        {
            return;
        }

        phase.Candidate = new(true, raw)
        {
            RawBase = raw,
            CompletesPendingDefault = true,
            IsAnimationRefresh = true,
            HadLocalSource = _localValues?.ContainsKey(property) == true,
            LocalSource = _localValues?.GetValueOrDefault(property),
            Origin = ReadCurrentValueOrigin(property),
            Source = CaptureCurrentValueSource(),
        };
    }

    /// <summary>Updates a retained raw composition's actual cache after an independently owned effective publication.</summary>
    /// <param name="property">The property.</param>
    /// <param name="value">The prepared accepted cache.</param>
    private void UpdateAcceptedEntryCache(DependencyProperty property, object? value)
    {
        if (IsSealed || _localValues is not CurrentValueStorage storage || !storage.AcceptedEntries.TryGetValue(property, out var entry))
        {
            return;
        }

        var replacement = entry with { Effective = value, IsPendingDefault = false, Identity = storage.NextEntryIdentity() };
        storage.AcceptedEntries[property] = replacement;
        var modifier = ReadCurrentValueModifier(property);
        if (modifier is null || !HoldsEntry(modifier, entry))
        {
            return;
        }

        modifier.Entry = replacement;
    }

    /// <summary>Accepts a new binding's actual unresolved raw entry before application source evaluation.</summary>
    /// <param name="property">The property.</param>
    /// <param name="expression">The newly installed raw owner.</param>
    private void InstallInitialPendingExpression(DependencyProperty property, Expression expression)
    {
        if (!expression.UsesInitialPendingDefault)
        {
            return;
        }

        var storage = CreateAcceptanceStorage(false);
        var raw = expression.LocalBaseValue;
        storage.AcceptedEntries[property] = new(storage.NextSequence(), CurrentValueOrigin.Local, expression, raw, null, false, raw, true) { Identity = storage.NextEntryIdentity() };
        storage.SetMetadataCoercion(property, false);
        _localValues = storage;
    }

    /// <summary>Selects a real initially unresolved expression entry over an older unselected reactive cache.</summary>
    /// <param name="property">The property.</param>
    /// <param name="value">The selected uncoerced initial fallback.</param>
    /// <returns>Whether the actual pending raw owner supplies the effective read.</returns>
    private bool TryReadInitialPendingExpression(DependencyProperty property, out object? value)
    {
        if (_localValues is CurrentValueStorage storage && storage.AcceptedEntries.TryGetValue(property, out var entry) &&
            entry.IsPendingDefault && entry.RawExpression is { IsDetached: false } expression && ReferenceEquals(storage.GetValueOrDefault(property), expression))
        {
            value = entry.Effective;
            return true;
        }

        value = null;
        return false;
    }

    /// <summary>Accepts initial default coercion when the installed expression made no actual source transfer.</summary>
    /// <param name="property">The property.</param>
    /// <param name="expression">The exact installed expression.</param>
    /// <param name="previous">The genuinely accepted history before the raw expression was installed.</param>
    private void CompleteInitialPendingExpression(DependencyProperty property, Expression expression, object? previous)
    {
        if (!expression.UsesInitialPendingDefault || expression.HasAcceptedLocalBase || IsSealed || !IsLocalExpression(property, expression))
        {
            return;
        }

        var raw = expression.LocalBaseValue;
        using var phase = BeginValuePublication(property, LocalExpressionPublication);
        var candidate = phase.RentCandidate(true, raw);
        candidate.CompletesPendingDefault = true;
        candidate.RawBase = raw;
        candidate.HadLocalSource = true;
        candidate.LocalSource = expression;
        candidate.Origin = CurrentValueOrigin.Local;
        candidate.Source = CaptureCurrentValueSource();
        phase.Candidate = candidate;
        try
        {
            // Completing the installed default accepts its effective composition, not a source transfer.
            // Keeping expression authority here would commit the optional expression base as null.
            UpdateEffectiveValue(property, raw, previous, new(Source: candidate.Source, Phase: phase));
        }
        finally
        {
            phase.Candidate = null;
            candidate.Release();
        }
    }

    /// <summary>Accepts the captured individual raw source together with its modifier composition.</summary>
    /// <param name="property">The accepted property.</param>
    /// <param name="storage">The actual raw local dictionary.</param>
    /// <param name="candidate">The admitted owner of the captured source.</param>
    private void AcceptCandidateRawSource(DependencyProperty property, CurrentValueStorage storage, EffectiveValueCandidate candidate)
    {
        if (!candidate.IsCurrent)
        {
            candidate.RetiredExpression = ReadLocalExpression(property);
            storage[property] = candidate.Proposal;
            return;
        }

        var replaced = ReadLocalExpression(property);
        if (!ReferenceEquals(replaced, candidate.LocalSource))
        {
            candidate.RetiredExpression = replaced;
        }

        if (candidate.HadLocalSource)
        {
            storage[property] = candidate.LocalSource;
        }
        else
        {
            _ = storage.Remove(property);
        }
    }

    /// <summary>Validates an admitted current proposal without granting rejected validation any acceptance.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The proposal.</param>
    /// <param name="phase">The lexical admission.</param>
    /// <param name="candidate">The detached candidate.</param>
    private void ValidateAdmittedCurrent(DependencyProperty property, object? value, ValuePublicationPhase phase, EffectiveValueCandidate candidate)
    {
        ValidateChildAccess(value);
        try
        {
            phase.IsPreparingCandidate = true;
            ValidateRequestedValue(property, value);
        }
        finally
        {
            phase.IsPreparingCandidate = false;
        }

        candidate.AllowsFrozenCompletion = IsSealed;
        candidate.HadLocalSource = _localValues?.ContainsKey(property) == true;
        candidate.LocalSource = _localValues?.GetValueOrDefault(property);
        candidate.Origin = ReadCurrentValueOrigin(property);
    }

    /// <summary>Reads the captured raw slot while preserving expression identity and detached state.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The admitted proposal.</param>
    /// <param name="candidate">The captured raw owner.</param>
    /// <param name="phase">The exact accepting attempt.</param>
    /// <returns>The selected raw base without reevaluating source identity.</returns>
    private object? ResolveAdmittedCandidateBase(DependencyProperty property, object? value, EffectiveValueCandidate candidate, ValuePublicationPhase phase)
    {
        if (!candidate.IsCurrent)
        {
            phase.ResolvedSource = new(BaseValueSourceInternal.Local, false);
            return value;
        }

        return candidate.BaseReference is null ? ResolveCapturedCandidateBase(property, candidate, phase) : value;
    }

    /// <summary>Reads the captured raw slot while preserving expression identity and detached state.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="candidate">The captured raw owner.</param>
    /// <param name="phase">The exact accepting attempt.</param>
    /// <returns>The captured raw base before animation or coercion.</returns>
    private object? ResolveCapturedCandidateBase(DependencyProperty property, EffectiveValueCandidate candidate, ValuePublicationPhase phase)
    {
        using var resolution = new SourceResolutionScope(phase);
        if (TryReadAcceptedStyleBase(property, candidate, phase, out var accepted))
        {
            return accepted;
        }

        if (!candidate.HadLocalSource || ReferenceEquals(candidate.LocalSource, DependencyProperty.UnsetValue))
        {
            return ResolveCapturedBaseBelowLocal(property, candidate, phase);
        }

        candidate.Origin = CurrentValueOrigin.Local;
        if (candidate.LocalSource is Expression expression)
        {
            if (!TryReadCapturedExpressionBase(property, expression, out var value))
            {
                return ResolveValueBelowLocal(property, phase);
            }

            StageResolvedValueSource(property, BaseValueSourceInternal.Local, true);
            return value;
        }

        StageResolvedValueSource(property, BaseValueSourceInternal.Local, ReadProjectedLocalExpression(property) is not null);
        return candidate.LocalSource;
    }

    /// <summary>Reads a retained detached expression's genuine accepted raw base without reattaching it.</summary>
    /// <param name="property">The property.</param>
    /// <param name="expression">The exact raw expression identity.</param>
    /// <param name="value">The retained raw value.</param>
    /// <returns>Whether this actual raw owner retains a base.</returns>
    private bool TryReadAcceptedExpressionBase(DependencyProperty property, Expression expression, out object? value)
    {
        if (expression.IsDetached && _localValues is CurrentValueStorage storage && storage.AcceptedEntries.TryGetValue(property, out var entry) &&
            ReferenceEquals(entry.RawExpression, expression))
        {
            value = entry.RawBase;
            return true;
        }

        value = null;
        return false;
    }

    /// <summary>Shares expression raw projection between accepted entries and source resolution.</summary>
    /// <param name="property">The property.</param>
    /// <param name="expression">The captured raw expression.</param>
    /// <param name="value">The real raw base or unresolved marker.</param>
    /// <returns>Whether this expression currently supplies a base.</returns>
    private bool TryReadCapturedExpressionBase(DependencyProperty property, Expression expression, out object? value)
    {
        if (TryReadAcceptedExpressionBase(property, expression, out value))
        {
            return true;
        }

        value = expression.LocalBaseValue;
        if (expression.UnsetUsesDefault && ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            value = property.GetMetadata(GetType()).ResolveDefault(this, property);
            return true;
        }

        return !ReferenceEquals(value, DependencyProperty.UnsetValue);
    }

    /// <summary>Rebases a genuinely newer accepted composition without invoking source providers.</summary>
    /// <param name="property">The property.</param>
    /// <param name="storage">The accepted storage.</param>
    /// <param name="origin">The callback-free known raw winner.</param>
    /// <param name="priority">The actually accepted source.</param>
    /// <param name="stamp">The source's original accepted-entry authority.</param>
    private void RebaseAcceptedEntrySource(DependencyProperty property, CurrentValueStorage storage, CurrentValueOrigin origin, ExpressionValuePriority priority, in CurrentValueSourceStamp stamp)
    {
        if (!storage.AcceptedEntries.TryGetValue(property, out var entry) ||
            (stamp.CanReplace && SharesCurrentValueAuthority(stamp.Storage, storage) && entry.Sequence <= stamp.Sequence))
        {
            return;
        }

        var rebasedOrigin = GetRebasedEntryOrigin(entry.Origin, origin, priority);
        var replacement = RebaseAcceptedRawValue(property, entry, rebasedOrigin) with { Identity = storage.NextEntryIdentity() };
        storage.AcceptedEntries[property] = replacement;
        var modifier = ReadCurrentValueModifier(property);
        if (modifier is null || !HoldsEntry(modifier, entry))
        {
            return;
        }

        modifier.Entry = replacement;
        modifier.Value = replacement.HasCurrent ? replacement.Current : replacement.RawBase;
    }

    /// <summary>Replaces only a callback-free known raw value while preserving physical reference ownership.</summary>
    /// <param name="property">The property.</param>
    /// <param name="entry">The actual accepted entry.</param>
    /// <param name="origin">The accepted raw priority.</param>
    /// <returns>The same-sequence rebased composition.</returns>
    private EffectiveValueEntry RebaseAcceptedRawValue(DependencyProperty property, in EffectiveValueEntry entry, CurrentValueOrigin origin)
    {
        return ReadCurrentValueModifier(property)?.Coerced?.BaseReference is not null || !TryReadKnownRawBase(property, origin, out var raw, out var expression)
            ? entry with { Origin = origin }
            : entry with { Origin = origin, RawBase = raw, RawExpression = expression };
    }

    /// <summary>Reads only actual known dictionary slots; deferred default-style providers remain unresolved.</summary>
    /// <param name="property">The property.</param>
    /// <param name="origin">The known raw priority.</param>
    /// <param name="value">The actual raw value.</param>
    /// <param name="expression">The actual raw expression, when present.</param>
    /// <returns>Whether the raw base can be copied without callbacks.</returns>
    private bool TryReadKnownRawBase(DependencyProperty property, CurrentValueOrigin origin, out object? value, out Expression? expression)
    {
        var layer = origin switch
        {
            CurrentValueOrigin.Local => _localValues,
            CurrentValueOrigin.ParentTemplateTrigger => _parentTemplateTriggerValues,
            CurrentValueOrigin.Template => _templateValues,
            CurrentValueOrigin.StyleTrigger => _styleTriggerValues,
            CurrentValueOrigin.TemplateTrigger => _templateTriggerValues,
            CurrentValueOrigin.Style => _styleValues,
            CurrentValueOrigin.Inherited => _inheritedValues,
            _ => null,
        };
        expression = null;
        if (!TryGetLayerValue(layer, property, out value))
        {
            return false;
        }

        if (value is Expression rawExpression)
        {
            expression = rawExpression;
            value = TryReadAcceptedExpressionBase(property, rawExpression, out var retained) ? retained : rawExpression.LocalBaseValue;
        }

        return !ReferenceEquals(value, DependencyProperty.UnsetValue);
    }

    /// <summary>Classifies the real lower raw winner while resolving default style only once.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="candidate">The captured source owner.</param>
    /// <param name="phase">The exact accepting attempt.</param>
    /// <returns>The selected lower raw value.</returns>
    private object? ResolveCapturedBaseBelowLocal(DependencyProperty property, EffectiveValueCandidate candidate, ValuePublicationPhase phase)
    {
        candidate.Origin = ReadCapturedOriginBelowLocal(property);
        if (candidate.Origin != CurrentValueOrigin.Unknown)
        {
            return ResolveValueBelowLocal(property, phase);
        }

        if (TryGetDefaultStyleValue(property, out var value))
        {
            candidate.Origin = CurrentValueOrigin.DefaultStyle;
            StageResolvedValueSource(property, BaseValueSourceInternal.ThemeStyle);
            return value;
        }

        if (TryGetLayerValue(_inheritedValues, property, out value))
        {
            candidate.Origin = CurrentValueOrigin.Inherited;
            StageResolvedValueSource(property, BaseValueSourceInternal.Inherited);
            return value;
        }

        candidate.Origin = CurrentValueOrigin.Fallback;
        return ResolveFallbackValue(property);
    }

    /// <summary>Reads known lower-layer source identity without invoking providers.</summary>
    /// <param name="property">The target property.</param>
    /// <returns>The winning known priority, or an unresolved fallback.</returns>
    private CurrentValueOrigin ReadCapturedOriginBelowLocal(DependencyProperty property)
    {
        if (HasLayerValue(_parentTemplateTriggerValues, property))
        {
            return CurrentValueOrigin.ParentTemplateTrigger;
        }

        if (HasLayerValue(_templateValues, property))
        {
            return CurrentValueOrigin.Template;
        }

        if (HasLayerValue(_styleTriggerValues, property))
        {
            return CurrentValueOrigin.StyleTrigger;
        }

        if (HasLayerValue(_templateTriggerValues, property))
        {
            return CurrentValueOrigin.TemplateTrigger;
        }

        return HasLayerValue(_styleValues, property) ? CurrentValueOrigin.Style : CurrentValueOrigin.Unknown;
    }

    /// <summary>Checks an explicitly supplied framework phase before preparing its candidate.</summary>
    /// <param name="property">The exact property.</param>
    /// <param name="phase">The optional explicitly admitted phase.</param>
    /// <returns>Whether ordinary admission or the existing framework operation may prepare.</returns>
    private bool CanUseAdmittedPublication(DependencyProperty property, ValuePublicationPhase? phase) =>
        phase is null || CanContinuePublication(property, phase);

    /// <summary>Checks lexical authority independently of admission-time mutability.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="phase">The live publication authority.</param>
    /// <returns>Whether the live admitted operation may continue.</returns>
    private bool CanContinuePublication(DependencyProperty property, ValuePublicationPhase? phase) =>
        phase?.FrameworkCoercion?.IsCurrent(this, property) != false && CanContinueAdmittedPublication(property, phase);

    /// <summary>
    /// Checks the part of <see cref="CanContinuePublication"/> that does not ask the framework coercion, for a caller that has just asked
    /// it. Asking it twice doubles the cost at every level of a coercion that runs down a tree.
    /// </summary>
    /// <param name="property">The property being published.</param>
    /// <param name="phase">The publication phase, or null.</param>
    /// <returns>Whether the publication may continue.</returns>
    private bool CanContinueAdmittedPublication(DependencyProperty property, ValuePublicationPhase? phase) =>
        (!IsSealed || phase?.Candidate?.AllowsFrozenCompletion == true) && phase?.IsCurrent(this, property) != false;

    /// <summary>Creates unpublished copy-on-write storage when an admitted operation completes after freezing.</summary>
    /// <param name="frozen">Whether existing snapshot maps may already have foreign readers.</param>
    /// <returns>The actual raw dictionary with independent modifier storage.</returns>
    private CurrentValueStorage CreateAcceptanceStorage(bool frozen)
    {
        if (_localValues is CurrentValueStorage storage)
        {
            return frozen ? new(storage) : storage;
        }

        return _localValues is { } locals ? new(locals) : new();
    }

    /// <summary>Publishes property identities without mutating a set already available to frozen clone readers.</summary>
    /// <param name="property">The prepared stored identity.</param>
    private void MarkStoredProperty(DependencyProperty property)
    {
        if (_frozenValues is not null)
        {
            return;
        }

        _ = (_storedProperties ??= []).Add(property);
    }

    /// <summary>Builds an unpublished immutable identity snapshot for admitted frozen completion.</summary>
    /// <param name="property">The accepted identity.</param>
    /// <returns>The independently owned replacement identity set.</returns>
    private HashSet<DependencyProperty> CreateFrozenStoredProperties(DependencyProperty property) =>
        _storedProperties is { } stored ? new(stored) { property } : [property];

    /// <summary>Selects candidate input without making accepted state provisional.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The prepared effective value.</param>
    /// <param name="publication">The captured publication authority.</param>
    /// <param name="template">Whether an expression occupies the template layer.</param>
    /// <returns>The actual selected animation input.</returns>
    private object? PrepareEffectiveInput(DependencyProperty property, object? value, in ValuePublication publication, bool template)
    {
        if (publication.Phase?.ConsumesAnimationCurrent == true)
        {
            return value;
        }

        if (publication.Phase?.Candidate is not null)
        {
            return publication.Phase.Candidate.CurrentInput;
        }

        return publication.Expression is null ? ApplyCurrentValue(property, value) : PreviewExpressionCurrentValue(property, value, template, publication.Source);
    }

    /// <summary>Captures actual coercion ownership and native UnsetValue retention.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="input">The actual animation output.</param>
    /// <param name="previous">The retained previous effective value.</param>
    /// <param name="phase">The live publication authority.</param>
    /// <returns>The accepted constrained result or retained previous effective value.</returns>
    private object? PrepareEffectiveCoercion(DependencyProperty property, object? input, object? previous, ValuePublicationPhase? phase)
    {
        object? value;
        bool coerced;
        try
        {
            if (phase?.Candidate is { IsAnimationRefresh: false })
            {
                phase.IsPreparingCandidate = true;
            }

            input = PrepareCurrentCoercion(property, input, phase);
            value = CoerceEffectiveValue(property, input, out coerced);
        }
        finally
        {
            if (phase is not null)
            {
                phase.IsPreparingCandidate = false;
            }
        }

        if (phase is not null)
        {
            phase.HasMetadataCoercion = coerced;
        }

        if (phase?.Candidate is { } candidate)
        {
            candidate.AllowsFrozenCompletion = IsSealed;
            candidate.Coerced = coerced;
        }
        else if (phase?.AnimationIdentity is not null)
        {
            phase.HasAnimationCoercion = coerced;
        }

        // ProcessCoerceValue resolves a deferred old entry when UnsetValue retains
        // it. Core's typed storage must receive the value, never the reference.
        return !ReferenceEquals(value, DependencyProperty.UnsetValue) ? value : ReadRetainedPreviousValue(property, previous);
    }

    /// <summary>Resolves a deferred retained value before it reaches typed storage.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="previous">The retained previous effective value.</param>
    /// <returns>The retained value with any historical reference resolved.</returns>
    private object? ReadRetainedPreviousValue(DependencyProperty property, object? previous)
    {
        if (previous is not DeferredPropertyValue reference)
        {
            return previous;
        }

        return TryReadDeferredPreviousValue(property, out var retained) ? retained : reference.Read();
    }

    /// <summary>Owns raw source and genuine current identity independently of effective coercion; a value stored in place, so that a change allocates no entry.</summary>
    /// <param name="Sequence">The actual acceptance sequence.</param>
    /// <param name="Origin">The accepted raw priority.</param>
    /// <param name="RawExpression">The exact retained raw expression identity.</param>
    /// <param name="RawBase">The preserved actual raw base.</param>
    /// <param name="Current">The genuine current input.</param>
    /// <param name="HasCurrent">Whether current ownership survived coercion.</param>
    /// <param name="Effective">The accepted effective cache.</param>
    /// <param name="IsPendingDefault">Whether the newly accepted raw expression still selects its uncoerced initial default.</param>
    private readonly record struct EffectiveValueEntry(
        ulong Sequence,
        CurrentValueOrigin Origin,
        Expression? RawExpression,
        object? RawBase,
        object? Current,
        bool HasCurrent,
        object? Effective,
        bool IsPendingDefault = false)
    {
        /// <summary>Gets the framework write owning the retained current input, if any.</summary>
        internal object? CurrentWriteIdentity { get; init; }

        /// <summary>Gets the identity the accepting storage gave this entry, which a modifier compares to find out whether it holds this exact entry.</summary>
        internal ulong Identity { get; init; }
    }

    /// <summary>Owns only one admitted call's preparation, never a slot in accepted storage; its publication attempt reuses it for later calls.</summary>
    /// <param name="current">Whether this is a current assignment.</param>
    /// <param name="proposal">The validated proposal.</param>
    private sealed class EffectiveValueCandidate(bool current, object? proposal)
    {
        /// <summary>Gets whether raw source ownership is preserved.</summary>
        internal bool IsCurrent { get; private set; } = current;

        /// <summary>Gets or sets whether an admitted call is preparing with this candidate, which then is not reused.</summary>
        internal bool InUse { get; set; }

        /// <summary>Gets or sets whether explicit invalidation consumes current ownership.</summary>
        internal bool InvalidatesCurrent { get; set; }

        /// <summary>Gets whether a genuine accepted current input participates in this preparation.</summary>
        internal bool OwnsCurrentInput => (UsesAnimationOutput ? HasCurrentInput : IsCurrent) || PreservesNewerCurrent;

        /// <summary>Gets or sets whether this is initial raw binding completion.</summary>
        internal bool CompletesPendingDefault { get; set; }

        /// <summary>Gets or sets whether a clock refresh owns metadata composition without setter admission.</summary>
        internal bool IsAnimationRefresh { get; set; }

        /// <summary>Gets or sets whether an actual current assignment participates above animation.</summary>
        internal bool HasCurrentInput { get; set; }

        /// <summary>Gets or sets whether passive recoercion retains current-write ownership.</summary>
        internal bool PreservesTrackedCurrent { get; set; }

        /// <summary>Gets or sets whether an accepted animation slot supplies the unmodified input.</summary>
        internal bool UsesAnimationOutput { get; set; }

        /// <summary>Gets or sets the accepted animation output before current and coercion.</summary>
        internal object? UnmodifiedEffective { get; set; }

        /// <summary>Gets or sets the actual selected current input independently of raw proposal ownership.</summary>
        internal object? CurrentInput { get; set; } = proposal;

        /// <summary>Gets or sets whether an older raw getter accepted a newer current input.</summary>
        internal bool PreservesNewerCurrent { get; set; }

        /// <summary>Gets or sets the source sequence captured before getter callbacks.</summary>
        internal CurrentValueSourceStamp Source { get; set; }

        /// <summary>Gets or sets the actual input captured within admission.</summary>
        internal object? Proposal { get; set; } = proposal;

        /// <summary>Gets or sets whether this coercer froze the old accepted graph before returning.</summary>
        internal bool AllowsFrozenCompletion { get; set; }

        /// <summary>Gets or sets the independent live physical base reference.</summary>
        internal DeferredPropertyValue? BaseReference { get; set; }

        /// <summary>Gets or sets the actual raw base.</summary>
        internal object? RawBase { get; set; }

        /// <summary>Gets or sets whether coercion consumed current ownership.</summary>
        internal bool Coerced { get; set; }

        /// <summary>Gets or sets whether a genuine current modifier is needed.</summary>
        internal bool HasCurrent { get; set; }

        /// <summary>Gets or sets the actual raw source priority resolved during preparation.</summary>
        internal CurrentValueOrigin Origin { get; set; }

        /// <summary>Gets or sets whether a real inherited raw acceptance awaits source adjudication.</summary>
        internal bool HasInheritedAcceptance { get; set; }

        /// <summary>Gets or sets whether an actual local source existed at admission.</summary>
        internal bool HadLocalSource { get; set; }

        /// <summary>Gets or sets the exact raw local source captured at admission.</summary>
        internal object? LocalSource { get; set; }

        /// <summary>Gets or sets the expression retired by actual local acceptance.</summary>
        internal Expression? RetiredExpression { get; set; }

        /// <summary>Gets or sets the projected expression whose prepared value is being accepted.</summary>
        internal Expression? PreparedExpression { get; set; }

        /// <summary>Starts a new admitted call with this candidate, resetting every state of the earlier call.</summary>
        /// <param name="current">Whether this is a current assignment.</param>
        /// <param name="proposal">The validated proposal.</param>
        internal void Reset(bool current, object? proposal)
        {
            IsCurrent = current;
            InUse = true;
            InvalidatesCurrent = false;
            CompletesPendingDefault = false;
            IsAnimationRefresh = false;
            HasCurrentInput = false;
            PreservesTrackedCurrent = false;
            UsesAnimationOutput = false;
            UnmodifiedEffective = null;
            CurrentInput = proposal;
            PreservesNewerCurrent = false;
            Source = default;
            Proposal = proposal;
            AllowsFrozenCompletion = false;
            BaseReference = null;
            RawBase = null;
            Coerced = false;
            HasCurrent = false;
            Origin = default;
            HasInheritedAcceptance = false;
            HadLocalSource = false;
            LocalSource = null;
            RetiredExpression = null;
            PreparedExpression = null;
        }

        /// <summary>Ends the admitted call, releasing the values it held so that a reused candidate keeps nothing alive.</summary>
        internal void Release()
        {
            InUse = false;
            UnmodifiedEffective = null;
            CurrentInput = null;
            Source = default;
            Proposal = null;
            BaseReference = null;
            RawBase = null;
            LocalSource = null;
            RetiredExpression = null;
            PreparedExpression = null;
        }
    }
}
