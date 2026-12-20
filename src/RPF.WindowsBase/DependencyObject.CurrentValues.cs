// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Retains explicit current modifiers separately from their original base assignments.</summary>
public partial class DependencyObject
{
    /// <summary>Orders the actual raw sources below a current modifier.</summary>
    private enum CurrentValueOrigin
    {
        /// <summary>An explicit local assignment or attached expression.</summary>
        Local,

        /// <summary>A parent template trigger assignment.</summary>
        ParentTemplateTrigger,

        /// <summary>A template attribute or expression.</summary>
        Template,

        /// <summary>A style trigger assignment.</summary>
        StyleTrigger,

        /// <summary>A control template trigger assignment.</summary>
        TemplateTrigger,

        /// <summary>An explicit style setter.</summary>
        Style,

        /// <summary>A virtual default-style source above inheritance.</summary>
        DefaultStyle,

        /// <summary>An inherited assignment.</summary>
        Inherited,

        /// <summary>A metadata or derived fallback source.</summary>
        Fallback,

        /// <summary>A source whose default-style lookup has not finished.</summary>
        Unknown,
    }

    /// <summary>Replaces older modifiers only after validation and previous-value lookup accept this request.</summary>
    /// <param name="request">The accepted current modifier.</param>
    private static void ActivateCurrentValue(CurrentValueRequest request)
    {
        request.HasCurrentValue = true;
        var previous = request.Previous;
        request.Previous = null;
        while (previous is not null)
        {
            RetireCurrentValue(previous);
            previous = previous.Previous;
        }
    }

    /// <summary>Releases a superseded modifier's owned value immediately.</summary>
    /// <param name="request">The retired request.</param>
    private static void RetireCurrentValue(CurrentValueRequest request)
    {
        request.Retired = true;
        request.HasCurrentValue = false;
        request.Value = null;
        request.Deferred = null;
        request.Coerced = null;
        request.Entry = null;
    }

    /// <summary>Removes pending reservations before immutable publication, retaining only accepted modifiers.</summary>
    /// <param name="storage">The exclusively owned promoted storage.</param>
    private static void NormalizeFrozenCurrentValues(CurrentValueStorage storage)
    {
        var snapshot = new KeyValuePair<DependencyProperty, CurrentValueRequest?>[storage.CurrentValues.Count];
        ((ICollection<KeyValuePair<DependencyProperty, CurrentValueRequest?>>)storage.CurrentValues).CopyTo(snapshot, 0);
        foreach (var pair in snapshot)
        {
            var request = pair.Value;
            while (request is not null && (!request.HasCurrentValue || request.Retired))
            {
                var previous = request.Previous;
                RetireCurrentValue(request);
                request.Previous = null;
                request = previous;
            }

            if (request is not null)
            {
                storage.CurrentValues[pair.Key] = request;
            }
            else
            {
                _ = storage.CurrentValues.Remove(pair.Key);
            }
        }
    }

    /// <summary>Records an accepted captured source without guessing unresolved default-style precedence.</summary>
    /// <param name="request">The captured modifier.</param>
    /// <param name="origin">The accepted source.</param>
    private static void RetireCapturedCurrentValue(CurrentValueRequest request, CurrentValueOrigin origin)
    {
        request.HighestChangedOrigin = origin < request.HighestChangedOrigin ? origin : request.HighestChangedOrigin;
        if (!ReplacesCurrentValueOrigin(request, origin))
        {
            return;
        }

        RetireCurrentValue(request);
    }

    /// <summary>Tests exact captured storage identity and monotonic reservation authority.</summary>
    /// <param name="storage">The currently promoted raw storage.</param>
    /// <param name="request">The candidate modifier.</param>
    /// <param name="stamp">The source authority captured before callbacks.</param>
    /// <returns>Whether the source can replace this captured request.</returns>
    private static bool CapturesCurrentValue(CurrentValueStorage storage, CurrentValueRequest request, in CurrentValueSourceStamp stamp) =>
        stamp.CanReplace && SharesCurrentValueAuthority(stamp.Storage, storage) && request.Sequence <= stamp.Sequence;

    /// <summary>Checks one promoted-store authority across immutable frozen snapshot copies.</summary>
    /// <param name="captured">The exact storage captured before callbacks.</param>
    /// <param name="current">The currently selected snapshot.</param>
    /// <returns>Whether the same monotonic accepted-store authority owns both maps.</returns>
    private static bool SharesCurrentValueAuthority(CurrentValueStorage? captured, CurrentValueStorage current) =>
        captured is not null && ReferenceEquals(captured.Authority, current.Authority);

    /// <summary>Distinguishes genuine current or physical input ownership from an ordinary coercion cache.</summary>
    /// <param name="request">The selected accepted envelope.</param>
    /// <returns>Whether it supplies an independent current input instead of freshly resolved raw source.</returns>
    private static bool UsesCurrentBaseInput(CurrentValueRequest request) =>
        request.Coerced is not { BaseReference: null };

    /// <summary>Checks actual source precedence without guessing unresolved default-style lookups.</summary>
    /// <param name="request">The candidate modifier.</param>
    /// <param name="origin">The accepted raw source.</param>
    /// <returns>Whether that source replaces the modifier's origin.</returns>
    private static bool ReplacesCurrentValueOrigin(CurrentValueRequest request, CurrentValueOrigin origin) =>
        origin <= request.Origin && (request.Origin != CurrentValueOrigin.Unknown || origin <= CurrentValueOrigin.DefaultStyle);

    /// <summary>Rebases only callback-free known layers; an unresolved default-style lookup remains unresolved.</summary>
    /// <param name="request">The newer modifier.</param>
    /// <param name="origin">The currently known winning raw layer.</param>
    /// <param name="priority">The added raw source.</param>
    private static void RebaseCurrentValue(CurrentValueRequest request, CurrentValueOrigin origin, ExpressionValuePriority priority)
    {
        if (origin != CurrentValueOrigin.Unknown)
        {
            request.Origin = origin;
        }
        else if (priority == ExpressionValuePriority.Inherited && request.Origin is CurrentValueOrigin.Inherited or CurrentValueOrigin.Fallback)
        {
            request.Origin = CurrentValueOrigin.Inherited;
        }
    }

    /// <summary>Reads an accepted modifier from one exact immutable or owner-thread storage snapshot.</summary>
    /// <param name="property">The property.</param>
    /// <param name="storage">The captured storage.</param>
    /// <returns>The actual accepted modifier selected by that snapshot.</returns>
    private static CurrentValueRequest? ReadSnapshotCurrentValueModifier(DependencyProperty property, CurrentValueStorage storage)
    {
        var request = storage.CurrentValues.GetValueOrDefault(property);
        while (request is not null && (!request.HasCurrentValue || request.Retired))
        {
            request = request.Previous;
        }

        return request;
    }

    /// <summary>Reserves a unique candidate before validation or source callbacks can replace it.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="value">The requested current value.</param>
    /// <returns>The concrete request record owned by this call.</returns>
    private CurrentValueRequest BeginCurrentValue(DependencyProperty property, object? value)
    {
        VerifyPropertyStoreAccess();
        if (IsSealed)
        {
            throw new InvalidOperationException("A frozen Freezable cannot be modified.");
        }

        if (_localValues is not CurrentValueStorage storage)
        {
            storage = _localValues is { } locals ? new(locals) : new();
            _localValues = storage;
        }

        var sequence = storage.NextSequence();
        var request = new CurrentValueRequest(sequence, value, storage.CurrentValues.GetValueOrDefault(property), ReadCurrentValueOrigin(property));
        storage.CurrentValues[property] = request;
        return request;
    }

    /// <summary>Checks exact request identity without invoking application code.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="request">The pending or active modifier.</param>
    /// <returns>Whether the same concrete request still controls the modifier.</returns>
    private bool IsCurrentValueRequest(DependencyProperty property, CurrentValueRequest request) =>
        !IsSealed && !request.Retired && _localValues is CurrentValueStorage storage &&
        storage.CurrentValues.TryGetValue(property, out var active) && active?.Sequence == request.Sequence && ReferenceEquals(active, request);

    /// <summary>Finishes the source classification while guarding callback-bearing default-style lookup.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="request">The reserved current modifier.</param>
    /// <returns>Whether no later accepted source superseded this request.</returns>
    private bool ResolveCurrentValueOrigin(DependencyProperty property, CurrentValueRequest request)
    {
        var origin = request.Origin;
        if (origin == CurrentValueOrigin.Unknown)
        {
            var fromDefaultStyle = TryGetDefaultStyleValue(property, out _);
            if (!IsCurrentValueRequest(property, request))
            {
                return false;
            }

            var fallback = HasLayerValue(_inheritedValues, property) ? CurrentValueOrigin.Inherited : CurrentValueOrigin.Fallback;
            origin = fromDefaultStyle ? CurrentValueOrigin.DefaultStyle : fallback;
            request.Origin = origin;
        }

        if (request.HighestChangedOrigin <= origin)
        {
            RetireCurrentValue(request);
            PruneCurrentValues(property);
        }

        return IsCurrentValueRequest(property, request);
    }

    /// <summary>Reads only callback-free raw layers before default-style lookup is resolved.</summary>
    /// <param name="property">The target identity.</param>
    /// <returns>The known winning raw layer, or an unresolved fallback source.</returns>
    private CurrentValueOrigin ReadCurrentValueOrigin(DependencyProperty property)
    {
        if (HasLayerValue(_localValues, property))
        {
            return CurrentValueOrigin.Local;
        }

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

    /// <summary>Restores an earlier modifier only when an unaccepted reservation still owns the slot.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="request">The completed request.</param>
    private void CompleteCurrentValue(DependencyProperty property, CurrentValueRequest request)
    {
        if (IsSealed)
        {
            return;
        }

        if (!request.HasCurrentValue && _localValues is CurrentValueStorage storage && ReferenceEquals(storage.CurrentValues.GetValueOrDefault(property), request))
        {
            storage.CurrentValues[property] = request.Previous;
            PruneCurrentValues(property);
        }

        request.Previous = null;
    }

    /// <summary>Invalidates only modifiers whose winning raw source is actually replaced.</summary>
    /// <param name="property">The changed property.</param>
    /// <param name="priority">The accepted raw layer.</param>
    /// <param name="stamp">The exact requests present before this source's callbacks.</param>
    private void RetireCurrentValueSource(DependencyProperty property, ExpressionValuePriority priority, in CurrentValueSourceStamp stamp)
    {
        if (IsSealed || _localValues is not CurrentValueStorage storage)
        {
            return;
        }

        var origin = priority == ExpressionValuePriority.Inherited ? CurrentValueOrigin.Inherited : (CurrentValueOrigin)priority;
        RetireAcceptedEntrySource(property, storage, origin, stamp);
        var request = storage.CurrentValues.GetValueOrDefault(property);
        while (request is not null)
        {
            if (CapturesCurrentValue(storage, request, stamp))
            {
                RetireCapturedCurrentValue(request, origin);
            }

            request = request.Previous;
        }

        PruneCurrentValues(property);
    }

    /// <summary>Removes retired reservations without restoring their sequence numbers or authority.</summary>
    /// <param name="property">The target identity.</param>
    private void PruneCurrentValues(DependencyProperty property)
    {
        if (_localValues is not CurrentValueStorage storage || !storage.CurrentValues.TryGetValue(property, out var request))
        {
            return;
        }

        while (request is { Retired: true })
        {
            request = request.Previous;
        }

        if (request is not null)
        {
            storage.CurrentValues[property] = request;
            return;
        }

        _ = storage.CurrentValues.Remove(property);
    }

    /// <summary>
    /// Tells whether a property has a current value, or is being given one right now. An element with stale resources evaluates its
    /// style again in the middle of such a write, before the write is recorded.
    /// </summary>
    /// <param name="property">The target identity.</param>
    /// <returns>Whether a current value exists or is being set for the property.</returns>
    private bool HasCurrentValueRequest(DependencyProperty property) =>
        (ReferenceEquals(_currentValueWrite.Owner, this) && ReferenceEquals(_currentValueWrite.Property, property)) ||
        (_localValues is CurrentValueStorage storage && storage.CurrentValues.GetValueOrDefault(property) is not null);

    /// <summary>Finds the accepted modifier below any unaccepted nested reservations.</summary>
    /// <param name="property">The target identity.</param>
    /// <returns>The actual modifier, or null.</returns>
    private CurrentValueRequest? ReadCurrentValueModifier(DependencyProperty property) =>
        _localValues is CurrentValueStorage storage ? ReadSnapshotCurrentValueModifier(property, storage) : null;

    /// <summary>Applies the nonanimated current modifier without changing any raw base layer.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="baseValue">The preserved raw base.</param>
    /// <returns>The current base before animation and coercion.</returns>
    private object? ApplyCurrentValue(DependencyProperty property, object? baseValue) =>
        ReadCurrentValueModifier(property) is { } modifier && UsesCurrentBaseInput(modifier) ? ReadCurrentValueBase(property, modifier) : baseValue;

    /// <summary>Prepares an expression replacement without retiring an accepted modifier before its raw write.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="baseValue">The pending raw expression candidate.</param>
    /// <param name="template">Whether the expression occupies the template layer.</param>
    /// <param name="source">The authority captured before expression preparation.</param>
    /// <returns>The staged base, preserving every newer or nonreplaced modifier.</returns>
    private object? PreviewExpressionCurrentValue(DependencyProperty property, object? baseValue, bool template, in CurrentValueSourceStamp source)
    {
        var modifier = ReadCurrentValueModifier(property);
        if (modifier is null || !UsesCurrentBaseInput(modifier))
        {
            return baseValue;
        }

        var origin = template ? CurrentValueOrigin.Template : CurrentValueOrigin.Local;
        return _localValues is CurrentValueStorage storage && CapturesCurrentValue(storage, modifier, source) && ReplacesCurrentValueOrigin(modifier, origin)
            ? baseValue
            : ReadCurrentValueBase(property, modifier);
    }

    /// <summary>Tracks an actual modifier origin even when its effective result equals its default.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="value">The effective value.</param>
    /// <returns>Whether a real current, animation or constrained-value origin exists.</returns>
    private bool HasCurrentAssignmentModifier(DependencyProperty property, object? value) =>
        ReadCurrentValueModifier(property) is not null || HasEffectiveValueModifier(property) ||
        (_storedProperties?.Contains(property) == true && !Equals(value, ResolveFallbackValue(property)));

    /// <summary>Captures pre-promotion null/zero or the concrete promoted storage and its monotonic sequence.</summary>
    /// <returns>The owner-local source request stamp.</returns>
    private CurrentValueSourceStamp CaptureCurrentValueSource() => _localValues is CurrentValueStorage storage
        ? new(storage, storage.CurrentSequence, true)
        : new(null, 0, true);

    /// <summary>Records an older raw source underneath a newer modifier without suppressing the raw assignment.</summary>
    /// <param name="property">The changed identity.</param>
    /// <param name="priority">The source that actually recorded its raw value.</param>
    /// <param name="stamp">The requests that existed when this source started.</param>
    private void RebaseCurrentValueSource(DependencyProperty property, ExpressionValuePriority priority, in CurrentValueSourceStamp stamp)
    {
        if (IsSealed || _localValues is not CurrentValueStorage storage)
        {
            return;
        }

        var origin = ReadCurrentValueOrigin(property);
        var request = storage.CurrentValues.GetValueOrDefault(property);
        while (request is not null)
        {
            var newer = !stamp.CanReplace || !SharesCurrentValueAuthority(stamp.Storage, storage) || request.Sequence > stamp.Sequence;
            if (!request.Retired && newer)
            {
                RebaseCurrentValue(request, origin, priority);
            }

            request = request.Previous;
        }

        RebaseAcceptedEntrySource(property, storage, origin, priority, stamp);
    }

    /// <summary>Normalizes reservations only when a pending call was interrupted by immutable publication.</summary>
    private void PrepareFrozenCurrentValues()
    {
        if (_localValues is not CurrentValueStorage storage)
        {
            return;
        }

        foreach (var pair in storage.CurrentValues)
        {
            if (pair.Value is not { HasCurrentValue: true, Retired: false })
            {
                NormalizeFrozenCurrentValues(storage);
                return;
            }
        }
    }

    /// <summary>Copies hidden current descendants into the existing freeze graph capture.</summary>
    /// <param name="values">The retained-value snapshot.</param>
    private void CaptureCurrentValueDescendants(List<object?> values)
    {
        if (_localValues is not CurrentValueStorage storage)
        {
            return;
        }

        foreach (var property in storage.CurrentValues.Keys)
        {
            if (ReadCurrentValueModifier(property) is { } modifier)
            {
                values.Add(modifier.Value);
            }
        }
    }

    /// <summary>Captures only stack-local source authority without object or global fields.</summary>
    /// <param name="Storage">The promoted storage, or null when the source began before promotion.</param>
    /// <param name="Sequence">The highest reservation present when the source began.</param>
    /// <param name="CanReplace">Whether existing expression authority permits replacing a modifier.</param>
    private readonly record struct CurrentValueSourceStamp(CurrentValueStorage? Storage, ulong Sequence, bool CanReplace);

    /// <summary>Promotes the existing lazy local slot while keeping inherited dictionary entries exclusively raw locals.</summary>
    private sealed class CurrentValueStorage : Dictionary<DependencyProperty, object?>
    {
        /// <summary>Stores a monotonic reservation sequence independently of active modifier restoration.</summary>
        private ulong _sequence;

        /// <summary>Stores the last identity given to an accepted entry, which stands in for the reference identity of an entry value.</summary>
        private ulong _entryIdentity;

        /// <summary>Stores accepted raw bases for constrained values and native style operations.</summary>
        private Dictionary<DependencyProperty, AcceptedStyleBase?>? _styleBases;

        /// <summary>Stores accepted metadata constraints independently of current-value envelopes.</summary>
        private HashSet<DependencyProperty>? _metadataCoercions;

        /// <summary>Stores selected producer identities independently of runtime source authority.</summary>
        private Dictionary<DependencyProperty, ValueSourceIdentity>? _acceptedSources;

        /// <summary>Initializes a new instance of the <see cref="CurrentValueStorage"/> class.</summary>
        internal CurrentValueStorage()
        {
        }

        /// <summary>Initializes a new instance of the <see cref="CurrentValueStorage"/> class.</summary>
        /// <param name="locals">The original raw assignments.</param>
        internal CurrentValueStorage(Dictionary<DependencyProperty, object?> locals)
            : base(locals)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="CurrentValueStorage"/> class as a detached published-snapshot copy.</summary>
        /// <param name="source">The immutable published snapshot.</param>
        internal CurrentValueStorage(CurrentValueStorage source)
            : base(source)
        {
            Authority = source.Authority;
            _sequence = source._sequence;
            _entryIdentity = source._entryIdentity;
            _metadataCoercions = source._metadataCoercions is { Count: > 0 } coercions ? new(coercions) : null;
            _acceptedSources = source._acceptedSources is { Count: > 0 } sources ? new(sources) : null;
            _styleBases = source._styleBases is { } bases ? new(bases) : null;
            IsSelfInheritanceParent = source.IsSelfInheritanceParent;
            foreach (var pair in source.CurrentValues)
            {
                CurrentValues.Add(pair.Key, pair.Value);
            }

            foreach (var pair in source.AcceptedEntries)
            {
                AcceptedEntries.Add(pair.Key, pair.Value);
            }
        }

        /// <summary>Gets accepted native style bases without allocating ordinary property state.</summary>
        internal Dictionary<DependencyProperty, AcceptedStyleBase?>? StyleBases => _styleBases;

        /// <summary>Gets concrete modifier reservations independently of raw local entries.</summary>
        internal Dictionary<DependencyProperty, CurrentValueRequest?> CurrentValues { get; } = [];

        /// <summary>Gets accepted raw compositions independently of optional modifier envelopes.</summary>
        internal Dictionary<DependencyProperty, EffectiveValueEntry> AcceptedEntries { get; } = [];

        /// <summary>Gets one logical promoted-store authority shared by immutable snapshot copies.</summary>
        internal object Authority { get; } = new();

        /// <summary>Gets or sets whether an accepted noninherited entry permanently promoted inherited storage ownership.</summary>
        internal bool IsSelfInheritanceParent { get; set; }

        /// <summary>Gets the last sequence without changing reservation authority.</summary>
        internal ulong CurrentSequence => _sequence;

        /// <summary>Reads an accepted constraint without evaluating its value.</summary>
        /// <param name="property">The property identity.</param>
        /// <returns>Whether metadata constrained the accepted effective value.</returns>
        internal bool HasMetadataCoercion(DependencyProperty property) => _metadataCoercions?.Contains(property) == true;

        /// <summary>Reads an accepted producer certificate without evaluating its source.</summary>
        /// <param name="property">The property identity.</param>
        /// <param name="source">The stored producer identity.</param>
        /// <returns>Whether the most recent effective storage acceptance certified its source.</returns>
        internal bool TryReadAcceptedSource(DependencyProperty property, out ValueSourceIdentity source)
        {
            source = default;
            return _acceptedSources?.TryGetValue(property, out source) == true;
        }

        /// <summary>Replaces a passive certificate at the actual effective-storage boundary.</summary>
        /// <param name="property">The accepted property.</param>
        /// <param name="source">The certified source, or no certificate for an unresolved source.</param>
        internal void SetAcceptedSource(DependencyProperty property, ValueSourceIdentity? source)
        {
            if (source is { } identity)
            {
                (_acceptedSources ??= [])[property] = identity;
            }
            else
            {
                _ = _acceptedSources?.Remove(property);
            }
        }

        /// <summary>Updates an exclusively owned accepted-state index.</summary>
        /// <param name="property">The property identity.</param>
        /// <param name="coerced">Whether metadata constrained the accepted effective value.</param>
        internal void SetMetadataCoercion(DependencyProperty property, bool coerced)
        {
            if (coerced)
            {
                _ = (_metadataCoercions ??= []).Add(property);
            }
            else
            {
                _ = _metadataCoercions?.Remove(property);
            }
        }

        /// <summary>Creates the sparse raw-base index only when an actual constrained or styled base needs it.</summary>
        /// <returns>The exclusively owned raw-base index.</returns>
        internal Dictionary<DependencyProperty, AcceptedStyleBase?> EnsureStyleBases() => _styleBases ??= [];

        /// <summary>Gives a new or replaced accepted entry an identity that no other entry of this storage has.</summary>
        /// <returns>The next entry identity.</returns>
        internal ulong NextEntryIdentity() => ++_entryIdentity;

        /// <summary>Reserves a sequence that is never restored or reused after failure.</summary>
        /// <returns>The next sequence.</returns>
        internal ulong NextSequence()
        {
            if (_sequence == ulong.MaxValue)
            {
                throw new InvalidOperationException("The current-value request sequence is exhausted.");
            }

            return ++_sequence;
        }
    }

    /// <summary>Owns one current-value candidate and its callback-visible reservation lifetime.</summary>
    /// <param name="sequence">The unique owner-local sequence.</param>
    /// <param name="value">The requested current value.</param>
    /// <param name="previous">The earlier modifier or reservation.</param>
    /// <param name="origin">The current raw source classification.</param>
    private sealed class CurrentValueRequest(ulong sequence, object? value, CurrentValueRequest? previous, CurrentValueOrigin origin)
    {
        /// <summary>Gets the reservation identity; rejection never reuses it.</summary>
        internal ulong Sequence { get; } = sequence;

        /// <summary>Gets or sets the requested value, cleared on retirement.</summary>
        internal object? Value { get; set; } = value;

        /// <summary>Gets or sets the accepted ordinary composition, independently of lexical preparation.</summary>
        internal EffectiveValueEntry? Entry { get; set; }

        /// <summary>Gets or sets the composed deferred value without changing the raw source.</summary>
        internal DeferredCurrentValue? Deferred { get; set; }

        /// <summary>Gets or sets the accepted coercion modifier with its independent physical base reference.</summary>
        internal CoercedCurrentValue? Coerced { get; set; }

        /// <summary>Gets or sets the earlier modifier until this request activates or completes.</summary>
        internal CurrentValueRequest? Previous { get; set; } = previous;

        /// <summary>Gets or sets the actual winning raw source.</summary>
        internal CurrentValueOrigin Origin { get; set; } = origin;

        /// <summary>Gets or sets the highest accepted source seen while classification was unresolved.</summary>
        internal CurrentValueOrigin HighestChangedOrigin { get; set; } = CurrentValueOrigin.Unknown;

        /// <summary>Gets or sets a value indicating whether validation and previous lookup accepted this modifier.</summary>
        internal bool HasCurrentValue { get; set; }

        /// <summary>Gets or sets a value indicating whether a later source superseded this exact request.</summary>
        internal bool Retired { get; set; }
    }
}
