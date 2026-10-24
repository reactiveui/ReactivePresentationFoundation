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
    internal void InstallDeferredCurrentValueRequest(DependencyProperty property, Func<object?> factory)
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
                return;
            }

            request.Deferred = new(factory);
            InvalidateExpressionValueRequest(property, ExpressionValuePriority.Local, false);
            InvalidateInheritedValueRequest(property);
            ActivateCurrentValue(request);
            _ = (_storedProperties ??= []).Add(property);
            InvalidateOlderValuePublications(property);
        }
        finally
        {
            CompleteCurrentValue(property, request);
        }
    }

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
            if (pair.Value is not Expression && ReadCurrentValueModifier(pair.Key)?.Deferred?.Factory is not null)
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
    {
        if (raw is Expression || ReadCurrentValueModifier(property) is not { Deferred: { } deferred } request)
        {
            return raw;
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
        if (request.Deferred?.Factory is not null)
        {
            _ = MaterializeDeferredCurrentValue(property, request);
            return ReadCurrentValueModifier(property) is { } current ? current.Value : ResolveValue(property);
        }

        return request.Value;
    }

    /// <summary>Resolves one exact request and silently caches its typed effective result.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="request">The captured request.</param>
    /// <returns>The effective value of this request or its reentrant successor.</returns>
    private object? MaterializeDeferredCurrentValue(DependencyProperty property, CurrentValueRequest request)
    {
        var deferred = request.Deferred!;
        var value = EvaluateDeferredFactory(property, request, deferred);
        if (!OwnsDeferredCurrentValue(property, request))
        {
            return GetValue(property);
        }

        request.Value = value;
        deferred.Factory = null;
        GetPropertyStore().MaterializeValue(property.Storage, value);
        return OwnsDeferredCurrentValue(property, request) ? value : GetValue(property);
    }

    /// <summary>Evaluates and validates without caching, retaining a failing request for retry.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="request">The captured request.</param>
    /// <param name="deferred">The exact deferred state.</param>
    /// <returns>The validated candidate.</returns>
    private object? EvaluateDeferredFactory(DependencyProperty property, CurrentValueRequest request, DeferredCurrentValue deferred)
    {
        if (deferred.IsResolving)
        {
            throw new InvalidOperationException("A deferred current value cannot recursively evaluate itself.");
        }

        deferred.IsResolving = true;
        try
        {
            var value = deferred.Factory!();
            if (!OwnsDeferredCurrentValue(property, request))
            {
                return null;
            }

            ValidateDeferredValueType(property, value);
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
        return ReadCurrentValueModifier(property)?.Deferred is { IsResolving: true }
            ? ReadPreviousTypedEffectiveValue(property)
            : GetValue(property);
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
        if (ReadCurrentValueModifier(property) is { Deferred.Factory: not null } deferred)
        {
            if (deferred.Deferred.IsResolving)
            {
                return true;
            }

            _ = MaterializeDeferredCurrentValue(property, deferred);
        }

        return HasStoredValue(property);
    }

    /// <summary>Composes unresolved and cached state with an existing current-value request.</summary>
    /// <param name="factory">The typed property projection.</param>
    private sealed class DeferredCurrentValue(Func<object?> factory)
    {
        /// <summary>Gets or sets the unresolved provider; null denotes an effective cache acceptance.</summary>
        internal Func<object?>? Factory { get; set; } = factory;

        /// <summary>Gets or sets whether this provider currently owns an evaluation stack frame.</summary>
        internal bool IsResolving { get; set; }
    }
}
