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
        try
        {
            OnGettingValue(key, ref value, out canCache);
            if (deferred is not null && canCache)
            {
                object? current;
                lock (_gate)
                {
                    _ = _values.TryGetValue(key, out current);
                }

                if (!Equals(current, value))
                {
                    if (value is DependencyObject dependencyObject && _inheritanceOwner?.TryGetTarget(out var owner) == true)
                    {
                        ResourceDictionaryInheritanceContextHelpers.ReconcileContext(this, owner, dependencyObject);
                    }

                    lock (_gate)
                    {
                        _values[key] = value;
                    }

                    SynchronizeInheritanceContexts();
                }
            }
        }
        finally
        {
            deferred?.ReleaseUnusedContext(this);
            if (deferred is not null)
            {
                ReleaseUnusedDeferredContext(value);
            }
        }
    }

    /// <summary>Projects a captured entry without invoking hooks for ordinary resource snapshots.</summary>
    /// <param name="key">The captured resource key.</param>
    /// <param name="value">The captured raw value.</param>
    /// <returns>The ordinary snapshot value or constructed compiled resource.</returns>
    private object ProjectSnapshotValue(object key, object value)
    {
        if (value is DeferredResource)
        {
            GetResourceValue(key, ref value, out _);
        }

        return value;
    }

    /// <summary>Withdraws a provisional definition context when no accepted entry retains its value.</summary>
    /// <param name="value">The constructed or hook-provided resource value.</param>
    private void ReleaseUnusedDeferredContext(object? value)
    {
        if (value is not DependencyObject dependencyObject || GetContextValues().Contains(dependencyObject))
        {
            return;
        }

        ResourceDictionaryInheritanceContextHelpers.ReconcileContext(this, null, dependencyObject);
    }

    /// <summary>Owns construction, recursion detection and the successful shared value independently of storage.</summary>
    /// <param name="factory">The retained compiled construction operation.</param>
    /// <param name="shared">Whether to retain a successful result.</param>
    private sealed class DeferredResource(Func<object?> factory, bool shared)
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

        /// <summary>Withdraws context from a shared construction superseded by a value hook.</summary>
        /// <param name="owner">The resource definition owner.</param>
        internal void ReleaseUnusedContext(ResourceDictionary owner)
        {
            if (!shared)
            {
                return;
            }

            owner.ReleaseUnusedDeferredContext(_value);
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

                _resolving = true;
                try
                {
                    object? value;
                    try
                    {
                        value = _factory();
                    }
                    catch
                    {
                        _failed = true;
                        throw;
                    }

                    if (shared)
                    {
                        try
                        {
                            owner.PrepareResourceValue(value!);
                        }
                        catch
                        {
                            owner.ReleaseUnusedDeferredContext(value);
                            throw;
                        }
                    }

                    if (shared)
                    {
                        _value = value;
                        _factory = null;
                    }

                    return value;
                }
                finally
                {
                    _resolving = false;
                }
            }
        }
    }
}
