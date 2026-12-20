// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Owns deferred current modifiers independently of raw sources and typed reactive storage.</summary>
public partial class DependencyObject
{
    /// <summary>Installs an already accepted deferred effective reference without evaluating it or publishing a property change.</summary>
    /// <param name="property">The writable property identity.</param>
    /// <param name="factory">The owner-thread projection of the current value.</param>
    /// <remarks>
    /// This is the storage foundation, not a complete deferred mutation publication operation. Its caller must own the
    /// physical mutation, metadata validation/modifiers and eventual publication. Reads only resolve the already accepted reference:
    /// effective reads cache, and local reads project without caching. Resolution never repeats metadata callbacks.
    /// </remarks>
    internal void InstallDeferredCurrentValueRequest(DependencyProperty property, Func<object?> factory) =>
        _ = AcceptDeferredCurrentValueRequest(property, factory);

    /// <summary>Captures an accepted reference without evaluating its projection.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The previous reference.</returns>
    internal DeferredCurrentValueSnapshot CaptureDeferredCurrentValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        if (ReadImportedDeferredReference(property) is { } imported)
        {
            return new(imported);
        }

        if (ReadCurrentValueModifier(property)?.Deferred is { Factory: not null } deferred)
        {
            return new(deferred.Reference!);
        }

        if (ReadCurrentValueModifier(property)?.Deferred is { IsResolvedUnset: true })
        {
            return new(GetValue(property));
        }

        return new(HasStoredValue(property) ? _properties!.GetValue(property.Storage) : property.GetMetadata(GetType()).DefaultValue);
    }

    /// <summary>Publishes an accepted physical mutation with fresh current authority.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="previous">The captured previous reference.</param>
    /// <param name="currentProjection">The live physical projection.</param>
    /// <param name="observerPrevious">The typed value captured before the physical mutation.</param>
    internal void PublishAcceptedDeferredMutationWithHistory(DependencyProperty property, DeferredCurrentValueSnapshot previous, Func<object?> currentProjection, object? observerPrevious)
        => PublishAcceptedDeferredMutationCore(property, previous, currentProjection, new(true, observerPrevious));

    /// <summary>Preserves the legacy publication path by sampling Core's typed value after acceptance.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="previous">The captured previous reference.</param>
    /// <param name="currentProjection">The live physical projection.</param>
    internal void PublishAcceptedDeferredMutation(DependencyProperty property, DeferredCurrentValueSnapshot previous, Func<object?> currentProjection)
        => PublishAcceptedDeferredMutationCore(property, previous, currentProjection, default);

    /// <summary>Defers a hidden raw refresh while its unchanged higher current provider is evaluating.</summary>
    /// <param name="preservesHigher">The callback-free selected-source certificate.</param>
    /// <param name="modifier">The exact unchanged selected modifier.</param>
    /// <returns>Whether the active provider will complete the unchanged effective selection.</returns>
    private static bool DefersHiddenDeferredRefresh(bool preservesHigher, CurrentValueRequest? modifier) =>
        preservesHigher && modifier?.Deferred is { } deferred && deferred.IsResolving;

    /// <summary>Rejects a provider or coercer that violates the property's declared value contract.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="value">The ordinary value, never a provider entry.</param>
    private static void ValidateDeferredValueType(DependencyProperty property, object? value)
    {
        if (!ReferenceEquals(value, DependencyProperty.UnsetValue) && property.IsValidType(value))
        {
            return;
        }

        throw new ArgumentException(InvalidValueMessage, nameof(value));
    }

    /// <summary>Publishes an accepted physical mutation with explicit optional observer history.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="previous">The captured previous reference.</param>
    /// <param name="currentProjection">The live physical projection.</param>
    /// <param name="observerPrevious">The typed value captured before the physical mutation.</param>
    /// <param name="publishEqualValues">Whether the physical mutation includes equal typed values.</param>
    private void PublishAcceptedDeferredMutationCore(
        DependencyProperty property,
        DeferredCurrentValueSnapshot previous,
        Func<object?> currentProjection,
        ObserverPreviousSnapshot observerPrevious,
        bool publishEqualValues = false)
    {
        var request = AcceptDeferredCurrentValueRequest(property, currentProjection);
        if (request?.Deferred is not { } deferred)
        {
            return;
        }

        PublishInstalledPhysicalMutation(property, previous, request, deferred.Reference, ResolveObserverPrevious(property, observerPrevious), publishEqualValues);
    }

    /// <summary>Resolves legacy history only when a typed observer will consume it.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="previous">The supplied or omitted history snapshot.</param>
    /// <returns>The exact typed previous value.</returns>
    private object? ResolveObserverPrevious(DependencyProperty property, ObserverPreviousSnapshot previous)
    {
        if (previous.HasValue)
        {
            return previous.Value;
        }

        return _properties?.HasObservers(property.Storage) == true ? _properties.GetValue(property.Storage) : null;
    }

    /// <summary>Installs a deferred request and returns only its exact accepted identity.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="factory">The accepted projection.</param>
    /// <returns>The exact accepted request, or null after source replacement.</returns>
    private CurrentValueRequest? AcceptDeferredCurrentValueRequest(DependencyProperty property, Func<object?> factory)
    {
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(factory);
        property.EnsureWritable();
        VerifyMutationAccess();
        var request = BeginCurrentValue(property, null);
        try
        {
            if (!ResolveCurrentValueOrigin(property, request))
            {
                return null;
            }

            var source = ReadDeferredValueSource(property, request.Origin);
            request.Deferred = new(factory);
            InvalidateExpressionValueRequest(property, ExpressionValuePriority.Local, false);
            InvalidateInheritedValueRequest(property);
            ActivateCurrentValue(request);
            CreateAcceptanceStorage(false).SetAcceptedSource(property, source);
            _ = (_storedProperties ??= []).Add(property);
            UpdateCloneEntry(property);
            InvalidateOlderValuePublications(property);
            return request;
        }
        finally
        {
            CompleteCurrentValue(property, request);
        }
    }

    /// <summary>Checks accepted authority at each callback boundary.</summary>
    /// <param name="change">The retained event references.</param>
    /// <param name="request">The exact accepted request.</param>
    /// <param name="observerPrevious">The original typed value.</param>
    /// <param name="scope">The prepared scope.</param>
    /// <param name="publication">The lexical publication authority.</param>
    /// <param name="publishEqualValues">Whether the physical mutation includes equal typed values.</param>
    private void NotifyAcceptedDeferredMutation(
        DependencyPropertyChangedEventArgs change,
        CurrentValueRequest request,
        object? observerPrevious,
        object? scope,
        in ValuePublication publication,
        bool publishEqualValues)
    {
        var property = change.Property;
        if (CanPublishValue(property, publication) && scope is not null)
        {
            EnterPropertyCommit(change, scope);
        }

        PublishDeferredObservers(property, request, observerPrevious, publication, publishEqualValues);
        if (CanPublishValue(property, publication))
        {
            property.GetMetadata(GetType()).PropertyChangedCallback?.Invoke(this, change);
        }

        if (!CanPublishValue(property, publication))
        {
            return;
        }

        OnPropertyChanged(change);
    }

    /// <summary>Publishes a newly accepted physical entry under fresh lexical authority.</summary>
    /// <param name="property">The property.</param>
    /// <param name="previous">The old native reference.</param>
    /// <param name="request">The exact accepted entry.</param>
    /// <param name="eventValue">The new deferred reference or ordinary coerced result.</param>
    /// <param name="observerPrevious">The typed value before acceptance.</param>
    /// <param name="publishEqualValues">Whether the physical mutation includes equal typed values.</param>
    private void PublishInstalledPhysicalMutation(
        DependencyProperty property,
        DeferredCurrentValueSnapshot previous,
        CurrentValueRequest request,
        object? eventValue,
        object? observerPrevious,
        bool publishEqualValues = false)
    {
        AcceptPhysicalPublicationSource(property, request);
        using var phase = BeginValuePublication(property);
        phase.PublishedReference = eventValue as DeferredPropertyValue;
        var publication = new ValuePublication(CurrentValue: request, Phase: phase);
        var change = new DependencyPropertyChangedEventArgs(property, previous.Value!, eventValue!);
        var scope = PreparePropertyPublication(change);
        object? state = null;
        var began = false;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            try
            {
                if (!CanPublishValue(property, publication))
                {
                    return;
                }

                state = BeginPropertyChange(change);
                began = true;
                NotifyAcceptedDeferredMutation(change, request, observerPrevious, scope, publication, publishEqualValues);
            }
            catch (Exception exception)
            {
                failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            if (began)
            {
                CompleteDeferredPublication(change, state, publication, ref failure);
            }
        }
        finally
        {
            ReleasePublicationScope(change, scope, true, ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Replaces superseded current input ownership only when an actual physical mutation is published.</summary>
    /// <param name="property">The physically changed property.</param>
    /// <param name="request">The freshly accepted physical projection.</param>
    private void AcceptPhysicalPublicationSource(DependencyProperty property, CurrentValueRequest request)
    {
        if (IsSealed || !ReferenceEquals(ReadCurrentValueModifier(property), request) ||
            _localValues is not CurrentValueStorage storage || !storage.AcceptedEntries.TryGetValue(property, out var entry))
        {
            return;
        }

        storage.AcceptedEntries[property] = entry with
        {
            Sequence = request.Sequence,
            Current = null,
            HasCurrent = false,
            RawExpression = ReadProjectedLocalExpression(property),
            Identity = storage.NextEntryIdentity(),
        };
    }

    /// <summary>Delivers typed values only to actual matching observers.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="request">The accepted request.</param>
    /// <param name="previous">The typed value before publication callbacks.</param>
    /// <param name="publication">The lexical authority.</param>
    /// <param name="publishEqualValues">Whether the physical mutation includes equal typed values.</param>
    private void PublishDeferredObservers(DependencyProperty property, CurrentValueRequest request, object? previous, in ValuePublication publication, bool publishEqualValues)
    {
        if (!CanPublishValue(property, publication) || _properties?.HasObservers(property.Storage) != true)
        {
            return;
        }

        var current = request.Deferred is { } state && (state.Factory is not null || state.IsResolvedUnset)
            ? MaterializeDeferredCurrentValue(property, request)
            : _properties.GetValue(property.Storage);
        if (!CanPublishValue(property, publication))
        {
            return;
        }

        _properties.PublishMaterializedChange(property.Storage, previous, current, publishEqualValues);
    }

    /// <summary>Balances the entered scope while preserving the first exception.</summary>
    /// <param name="change">The change.</param>
    /// <param name="state">The entered state.</param>
    /// <param name="publication">The accepted authority.</param>
    /// <param name="failure">The first exception.</param>
    private void CompleteDeferredPublication(
        DependencyPropertyChangedEventArgs change,
        object? state,
        in ValuePublication publication,
        ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            if (CanPublishValue(change.Property, publication))
            {
                OnEffectiveValueCommitted(change);
            }
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            try
            {
                EndPropertyChange(change, state);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }
    }

    /// <summary>Checks whether enumeration can invoke an unresolved plain-local projection.</summary>
    /// <param name="locals">The original local dictionary.</param>
    /// <returns>Whether a separate dictionary snapshot is necessary before invoking providers.</returns>
    private bool NeedsDeferredLocalSnapshot(Dictionary<DependencyProperty, object?> locals)
    {
        if (locals is not CurrentValueStorage)
        {
            return false;
        }

        foreach (var pair in locals)
        {
            if (pair.Value is not Expression && ReadCurrentValueModifier(pair.Key) is { } modifier &&
                (modifier.Deferred?.Factory is not null || modifier.Coerced is not null))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Appends an ordinary value or a noncaching deferred local projection.</summary>
    /// <param name="entries">The exclusively owned snapshot.</param>
    /// <param name="pair">The captured raw local pair.</param>
    /// <param name="count">The next output index.</param>
    private void AppendLocalValueEntry(LocalValueEntry[] entries, KeyValuePair<DependencyProperty, object?> pair, ref int count)
    {
        if (ReferenceEquals(pair.Value, DependencyProperty.UnsetValue))
        {
            return;
        }

        entries[count] = new(pair.Key, ProjectDeferredLocalValue(pair.Key, pair.Value));
        count++;
    }

    /// <summary>Projects a plain local current value without changing effective cache state.</summary>
    /// <param name="property">The local property.</param>
    /// <param name="raw">The original local assignment or expression.</param>
    /// <returns>The ordinary local value or deferred current projection.</returns>
    private object? ProjectDeferredLocalValue(DependencyProperty property, object? raw)
        => raw is Expression { PreservesLocalIdentityUnderCurrentValue: true } || ReadCurrentValueModifier(property) is not { } request
            ? raw
            : ProjectCurrentLocalValue(property, raw, request);

    /// <summary>Projects a captured current modifier after the raw expression identity policy has been applied.</summary>
    /// <param name="property">The local property.</param>
    /// <param name="raw">The original local assignment or expression.</param>
    /// <param name="request">The captured current modifier.</param>
    /// <returns>The ordinary local value or deferred current projection.</returns>
    private object? ProjectCurrentLocalValue(DependencyProperty property, object? raw, CurrentValueRequest request)
    {
        if (request.Coerced is { } coerced)
        {
            if (raw is Expression || ReferenceEquals(raw, DependencyProperty.UnsetValue) || coerced.BaseReference is null)
            {
                return raw;
            }

            var projected = coerced.BaseReference.Read();
            ValidateDeferredValueType(property, projected);
            ValidateChildAccess(projected);
            return OwnsDeferredCurrentValue(property, request) ? projected : ReadLocalValue(property);
        }

        if (request.Deferred is not { } deferred)
        {
            return request.Value;
        }

        if (deferred.Factory is null)
        {
            return request.Value;
        }

        var value = EvaluateDeferredFactory(property, request, deferred);
        return OwnsDeferredCurrentValue(property, request) ? value : ReadLocalValue(property);
    }

    /// <summary>Reads the current uncoerced base, resolving an outstanding effective entry first.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="request">The current request.</param>
    /// <returns>The current base value.</returns>
    private object? ReadCurrentValueBase(DependencyProperty property, CurrentValueRequest request)
    {
        if (request.Deferred is { } deferred && (deferred.Factory is not null || deferred.IsResolvedUnset))
        {
            var value = MaterializeDeferredCurrentValue(property, request);
            if (ReadCurrentValueModifier(property) is { } current)
            {
                return current.Deferred is { IsResolvedUnset: true } ? value : current.Value;
            }

            return ResolveValue(property);
        }

        if (request.Coerced?.BaseReference is { } reference)
        {
            return reference.Read();
        }

        if (request.Entry is { } entry)
        {
            return entry.HasCurrent ? entry.Current : entry.RawBase;
        }

        return request.Value;
    }

    /// <summary>Resolves one exact request and silently caches its typed effective result.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="request">The captured request.</param>
    /// <returns>The effective value of this request or its reentrant successor.</returns>
    private object? MaterializeDeferredCurrentValue(DependencyProperty property, CurrentValueRequest request)
    {
        var cloneRead = _activeCloneDeferredRead;
        var deferred = request.Deferred!;
        var cloneProperty = MatchCloneDeferredReadProperty(cloneRead, property, request, deferred);
        if (deferred.IsResolvedUnset)
        {
            return ReadResolvedUnsetCurrentValue(property, request, deferred, cloneProperty);
        }

        var value = EvaluateDeferredFactory(property, request, deferred, cloneProperty);
        if (!OwnsDeferredCurrentValue(property, request) || !ReferenceEquals(request.Deferred, deferred))
        {
            return GetValue(property);
        }

        request.Value = value;
        deferred.Reference?.AcceptEffectiveRead(value);
        deferred.Factory = null;
        deferred.Reference = null;
        if (ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            // Native effective storage retains the sentinel, while GetValueEntry resolves
            // inheritance/defaults against the identity captured by the caller. Keep that
            // state outside Core's ordinary-value cache, which must never expose UnsetValue.
            deferred.IsResolvedUnset = true;
            return ReadResolvedUnsetCurrentValue(property, request, deferred, cloneProperty);
        }

        GetPropertyStore().MaterializeValue(property.Storage, value);
        return OwnsDeferredCurrentValue(property, request) && ReferenceEquals(request.Deferred, deferred) ? value : GetValue(property);
    }

    /// <summary>Resolves the fallback of a cached sentinel without reevaluating or replacing its accepted request.</summary>
    /// <param name="property">The property whose effective entry contains the sentinel.</param>
    /// <param name="request">The exact accepted request.</param>
    /// <param name="deferred">The successfully resolved deferred state.</param>
    /// <param name="cloneProperty">The caller's captured property identity, when this is a clone-slot read.</param>
    /// <returns>The caller's inherited or metadata default, or a reentrant replacement's effective value.</returns>
    private object? ReadResolvedUnsetCurrentValue(
        DependencyProperty property,
        CurrentValueRequest request,
        DeferredCurrentValue deferred,
        DependencyProperty? cloneProperty)
    {
        var fallbackProperty = cloneProperty ?? property;
        var metadata = fallbackProperty.GetMetadata(GetType());
        object? inheritedValue = null;
        var inherited = metadata.IsInherited && TryReadFrameworkInheritedFallback(fallbackProperty, out inheritedValue);
        var value = inherited ? inheritedValue : metadata.ResolveDefault(this, fallbackProperty);
        if (!OwnsDeferredCurrentValue(property, request) || !ReferenceEquals(request.Deferred, deferred))
        {
            return GetValue(property);
        }

        StageResolvedValueSource(fallbackProperty, inherited ? BaseValueSourceInternal.Inherited : BaseValueSourceInternal.Default);
        if (ReferenceEquals(fallbackProperty, property))
        {
            // A shifted clone's default belongs to the captured property, and can have
            // a different CLR type. Only actual-property reads initialize its Core cache.
            GetPropertyStore().MaterializeValue(property.Storage, value);
        }

        return OwnsDeferredCurrentValue(property, request) && ReferenceEquals(request.Deferred, deferred) ? value : GetValue(property);
    }

    /// <summary>Matches a captured clone frame against the exact deferred request being read.</summary>
    /// <param name="cloneRead">The clone frame captured at materialization entry.</param>
    /// <param name="property">The live property identity.</param>
    /// <param name="request">The selected accepted request.</param>
    /// <param name="deferred">The selected unresolved or sentinel state.</param>
    /// <returns>The retained clone property only when every frame identity matches.</returns>
    private DependencyProperty? MatchCloneDeferredReadProperty(CloneDeferredRead? cloneRead, DependencyProperty property, CurrentValueRequest request, DeferredCurrentValue deferred) =>
        cloneRead is { } frame && ReferenceEquals(frame.Owner, this) &&
        ReferenceEquals(frame.Property, property) && ReferenceEquals(frame.Request, request) &&
        ReferenceEquals(frame.Deferred, deferred) ? frame.CapturedProperty : null;

    /// <summary>Evaluates and validates without caching, retaining a failing request for retry.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="request">The captured request.</param>
    /// <param name="deferred">The exact deferred state.</param>
    /// <param name="cloneProperty">The retained clone identity, only for a shifted numeric slot.</param>
    /// <returns>The validated candidate.</returns>
    private object? EvaluateDeferredFactory(DependencyProperty property, CurrentValueRequest request, DeferredCurrentValue deferred, DependencyProperty? cloneProperty = null)
    {
        if (deferred.IsResolving)
        {
            throw new InvalidOperationException("A deferred current value cannot recursively evaluate itself.");
        }

        deferred.IsResolving = true;
        try
        {
            var value = deferred.Factory!();
            if (!OwnsDeferredCurrentValue(property, request) || !ReferenceEquals(request.Deferred, deferred))
            {
                return null;
            }

            if (cloneProperty is null)
            {
                ValidateDeferredValueType(property, value);
            }
            else if (!cloneProperty.IsValidValue(value))
            {
                throw new InvalidOperationException($"'{value}' is not a valid value for property '{cloneProperty.Name}'.");
            }

            ValidateChildAccess(value);
            return value;
        }
        finally
        {
            deferred.IsResolving = false;
        }
    }

    /// <summary>Checks accepted modifier identity below any unaccepted incoming reservation.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="request">The accepted deferred modifier.</param>
    /// <returns>Whether the same accepted modifier remains selected.</returns>
    private bool OwnsDeferredCurrentValue(DependencyProperty property, CurrentValueRequest request) =>
        !IsSealed && !request.Retired && ReferenceEquals(ReadCurrentValueModifier(property), request);

    /// <summary>Reads genuine typed storage when a nested current assignment interrupts its previous provider's resolution.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The stored previous value, or an ordinary effective read.</returns>
    private object? ReadCurrentAssignmentPreviousValue(DependencyProperty property)
    {
        if (ReadImportedDeferredReference(property) is { } imported)
        {
            return imported;
        }

        if (ReadCurrentValueModifier(property)?.Deferred is not { Factory: not null } deferred)
        {
            return GetValue(property);
        }

        return deferred.IsResolving ? ReadPreviousTypedEffectiveValue(property) : deferred.Reference;
    }

    /// <summary>Reads the actual cache or the ordinary fallback before any cache exists.</summary>
    /// <param name="property">The target identity.</param>
    /// <returns>The genuine previously stored effective value.</returns>
    private object? ReadPreviousTypedEffectiveValue(DependencyProperty property) =>
        HasStoredValue(property) ? _properties!.GetValue(property.Storage) : ResolveFallbackValue(property);

    /// <summary>Resolves deferred storage unless a provider already owns an evaluation frame.</summary>
    /// <param name="property">The target identity.</param>
    /// <returns>Whether ordinary initialization has no remaining work.</returns>
    private bool HasInitializedCurrentStorage(DependencyProperty property)
    {
        if (ReadCurrentValueModifier(property) is { Deferred: { } deferred } &&
            (deferred.Factory is not null || deferred.IsResolvedUnset))
        {
            return true;
        }

        return HasStoredValue(property);
    }

    /// <summary>Retains an ordinary identity or live reference across physical callbacks.</summary>
    /// <param name="Value">The original identity.</param>
    internal readonly record struct DeferredCurrentValueSnapshot(object? Value);

    /// <summary>Separates omitted history from an explicitly supplied null value.</summary>
    /// <param name="HasValue">Whether the caller supplied a value.</param>
    /// <param name="Value">The supplied value, including null.</param>
    private readonly record struct ObserverPreviousSnapshot(bool HasValue, object? Value);

    /// <summary>Projects a retained change independently of effective caching.</summary>
    /// <param name="projection">The live owner projection.</param>
    /// <param name="effectiveRead">The actual effective-read acceptance of an owning coercion reference.</param>
    internal sealed class DeferredPropertyValue(Func<object?> projection, Action<object?>? effectiveRead = null)
    {
        /// <summary>Gets whether this history uses a default cache rather than a current-value modifier.</summary>
        internal bool IsFactoryDefault { get; init; }

        /// <summary>Certifies an actual effective cache read to an owning coercion reference.</summary>
        /// <param name="value">The accepted ordinary value.</param>
        internal void AcceptEffectiveRead(object? value) => effectiveRead?.Invoke(value);

        /// <summary>Reads without changing effective storage.</summary>
        /// <returns>The current ordinary value.</returns>
        internal object? Read() => projection();
    }

    /// <summary>Composes unresolved and cached state with an existing current-value request.</summary>
    /// <param name="factory">The typed property projection.</param>
    private sealed class DeferredCurrentValue(Func<object?> factory)
    {
        /// <summary>Gets or sets the unresolved provider; null denotes an effective cache acceptance.</summary>
        internal Func<object?>? Factory { get; set; } = factory;

        /// <summary>Gets or sets the live event reference independent of cache lifetime.</summary>
        internal DeferredPropertyValue? Reference { get; set; } = new(factory);

        /// <summary>Gets or sets whether this provider currently owns an evaluation stack frame.</summary>
        internal bool IsResolving { get; set; }

        /// <summary>Gets or sets whether clone-authorized resolution accepted UnsetValue without an ordinary effective cache value.</summary>
        internal bool IsResolvedUnset { get; set; }
    }
}
