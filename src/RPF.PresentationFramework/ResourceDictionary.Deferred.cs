// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Retains compiled resource factories until a consumer requests their values.</summary>
public partial class ResourceDictionary
{
    /// <summary>Checks whether a snapshot needs to retain its definition owner for later construction.</summary>
    /// <param name="entries">The captured local entries.</param>
    /// <returns>Whether any captured value is deferred.</returns>
    internal static bool HasDeferredEntries(KeyValuePair<object, object>[] entries)
    {
        foreach (var entry in entries)
        {
            if (entry.Value is DeferredResource)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Registers one compiled resource without constructing its value.</summary>
    /// <param name="key">The compiled resource key.</param>
    /// <param name="factory">The retained compiled object construction operation.</param>
    /// <param name="shared">Whether successful construction is retained for later requests.</param>
    internal void AddDeferred(object key, Func<object?> factory, bool shared = true)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(factory);
        Add(key, new DeferredResource(factory, shared));
    }

    /// <summary>Materializes a compiled entry and invokes the existing owner's value hook.</summary>
    /// <param name="key">The requested key.</param>
    /// <param name="value">The stored entry or its requested value.</param>
    /// <param name="canCache">Whether consumers may retain the requested value.</param>
    private void GetResourceValue(object key, ref object value, out bool canCache)
    {
        var deferred = value as DeferredResource;
        OnGettingValue(key, ref value, out canCache);
        if (deferred is null || !canCache)
        {
            return;
        }

        object? current;
        using (var storage = LockStorage())
        {
            _ = storage.Values.TryGetValue(key, out current);
        }

        if (Equals(current, value))
        {
            return;
        }

        if (value is DependencyObject dependencyObject && _inheritanceOwner?.TryGetTarget(out var owner) == true)
        {
            ResourceDictionaryInheritanceContextHelpers.ReconcileContext(this, owner, dependencyObject);
        }

        using (var storage = LockStorage())
        {
            storage.Values[key] = value;
        }

        // Native cache inflation retains contexts assigned to objects
        // displaced by nested lookups or preparation callbacks.
        _contextValues = GetContextValues();
    }

    /// <summary>Reads local storage while retaining the distinct existence and deferred-null lookup contracts.</summary>
    /// <param name="key">The requested resource key.</param>
    /// <param name="materialize">Whether to invoke the local value hook.</param>
    /// <param name="value">The stored entry or its requested value.</param>
    /// <param name="canCache">Whether a consumer may retain the requested value.</param>
    /// <param name="deferredNull">Whether an unavailable location supplies null to a merged parent.</param>
    /// <returns>Whether the local entry satisfies this lookup.</returns>
    private bool TryGetLocalResourceValue(object key, bool materialize, ref object value, out bool canCache, out bool deferredNull)
    {
        var deferred = value as DeferredResource;
        canCache = true;
        if (materialize)
        {
            GetResourceValue(key, ref value, out canCache);
        }

        deferredNull = materialize && value is null && deferred?.IsUnavailable == true;
        return materialize || deferred?.IsUnavailable != true;
    }

    /// <summary>Projects a captured entry without invoking hooks for ordinary resource snapshots.</summary>
    /// <param name="key">The captured resource key.</param>
    /// <param name="value">The captured raw value.</param>
    /// <returns>The ordinary snapshot value or constructed compiled resource.</returns>
    private object ProjectSnapshotValue(object key, object value)
    {
        if (value is DeferredResource { UsesDictionaryStorage: true })
        {
            _ = TryGetValue(key, out var current);
            return current;
        }

        if (value is DeferredResource)
        {
            GetResourceValue(key, ref value, out _);
        }

        return value;
    }

    /// <summary>Owns construction, recursion detection and the successful shared value independently of storage.</summary>
    /// <param name="factory">The retained compiled construction operation.</param>
    /// <param name="shared">Whether to retain a successful result.</param>
    /// <param name="onSharedInflated">An optional reader-lifetime notification after successful shared preparation.</param>
    /// <param name="retainSharedValue">Whether legacy snapshots retain a shared result independently of dictionary storage.</param>
    private sealed class DeferredResource(Func<object?> factory, bool shared, Action? onSharedInflated = null, bool retainSharedValue = true)
    {
        /// <summary>Serializes construction without holding the dictionary storage lock.</summary>
        private readonly Lock _gate = new();

        /// <summary>Retains the factory until a shared result succeeds.</summary>
        private Func<object?>? _factory = factory;

        /// <summary>Retains the shared value for previously captured entry snapshots.</summary>
        private object? _value;

        /// <summary>Detects recursive requests for the same deferred object.</summary>
        private bool _resolving;

        /// <summary>Retains the native failed-construction location marker for subsequent lookups.</summary>
        private bool _failed;

        /// <summary>Identifies the current bridge location list across reentrant assignment resets.</summary>
        private int _locationGeneration;

        /// <summary>Gets whether an active or failed construction excludes this key from existence lookup.</summary>
        internal bool IsUnavailable => Volatile.Read(ref _resolving) || Volatile.Read(ref _failed);

        /// <summary>Gets whether current dictionary storage, rather than captured wrappers, owns shared retention.</summary>
        internal bool UsesDictionaryStorage => !retainSharedValue;

        /// <summary>Resets bridge locations when native deferred assignment installs a new lookup context.</summary>
        internal void ResetCompiledLocation()
        {
            if (retainSharedValue)
            {
                return;
            }

            lock (_gate)
            {
                _locationGeneration++;
                _failed = false;
                _resolving = false;
            }
        }

        /// <summary>Constructs a value and retains native recursion and failed-construction markers.</summary>
        /// <param name="owner">The dictionary supplying the definition context and sealing policy.</param>
        /// <param name="canCache">Whether this request may retain the result.</param>
        /// <returns>The constructed value, or null for a recursive request.</returns>
        internal object? GetValue(ResourceDictionary owner, out bool canCache)
        {
            lock (_gate)
            {
                canCache = shared;
                if (_factory is null)
                {
                    return _value;
                }

                if (_resolving || _failed)
                {
                    canCache = false;
                    return null;
                }

                object? value;
                var locationGeneration = _locationGeneration;
                _resolving = true;
                try
                {
                    value = _factory();
                }
                catch
                {
                    if (retainSharedValue || locationGeneration == _locationGeneration)
                    {
                        _failed = true;
                    }

                    throw;
                }
                finally
                {
                    _resolving = false;
                }

                if (shared)
                {
                    owner.PrepareResourceValue(value!);
                    onSharedInflated?.Invoke();
                    if (retainSharedValue)
                    {
                        _value = value;
                        _factory = null;
                    }
                }

                return value;
            }
        }
    }
}
