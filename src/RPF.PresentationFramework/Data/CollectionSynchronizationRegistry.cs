// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace System.Windows.Data;

/// <summary>Stores collection synchronization registrations belonging to the calling thread.</summary>
internal sealed class CollectionSynchronizationRegistry
{
    /// <summary>Matches the thread-local lifetime of the WPF data-binding engine.</summary>
    [ThreadStatic]
    private static CollectionSynchronizationRegistry? _current;

    /// <summary>Indexes registrations by weak collection identity.</summary>
    private readonly Dictionary<WeakCollectionKey, SynchronizationInfo> _registrations = [];

    /// <summary>Protects owner registrations read by source notifications on other threads.</summary>
    private readonly Lock _gate = new();

    /// <summary>Tracks only views inserted into the owner's default or CollectionViewSource cache.</summary>
    private readonly Dictionary<WeakCollectionKey, List<WeakReference<CollectionView>>> _cachedViews = [];

    /// <summary>Gets the registry associated with the calling thread.</summary>
    internal static CollectionSynchronizationRegistry Current => _current ??= new();

    /// <summary>Replaces the synchronization information for a collection.</summary>
    /// <param name="collection">The collection identity.</param>
    /// <param name="context">The lock object or weak callback context.</param>
    /// <param name="callback">The callback, or null for monitor synchronization.</param>
    internal void Register(IEnumerable collection, object? context, CollectionSynchronizationCallback? callback)
    {
        var information = new SynchronizationInfo(context, callback);
        var key = new WeakCollectionKey(collection);
        List<CollectionView> views = [];
        lock (_gate)
        {
            RemoveCollectedCollections();
            _registrations[key] = information;
            if (_cachedViews.TryGetValue(key, out var references))
            {
                foreach (var reference in references)
                {
                    if (reference.TryGetTarget(out var view))
                    {
                        views.Add(view);
                    }
                }

                _ = references.RemoveAll(static reference => !reference.TryGetTarget(out _));
            }
        }

        foreach (var view in views)
        {
            view.SetAllowsCrossThreadChanges(GetSynchronizationInfo(collection).IsSynchronized);
        }
    }

    /// <summary>Associates a cached view without retaining either the source or the view.</summary>
    /// <param name="collection">The source identity used by the cache.</param>
    /// <param name="view">The cached view.</param>
    internal void AddCachedView(IEnumerable collection, CollectionView view)
    {
        var key = new WeakCollectionKey(collection);
        lock (_gate)
        {
            ref var slot = ref CollectionsMarshal.GetValueRefOrAddDefault(_cachedViews, key, out _);
            var references = slot ??= [];
            _ = references.RemoveAll(static reference => !reference.TryGetTarget(out _));
            if (!references.Exists(reference => reference.TryGetTarget(out var existing) && ReferenceEquals(existing, view)))
            {
                references.Add(new(view));
            }
        }
    }

    /// <summary>Runs an access under the synchronization registered on the calling thread.</summary>
    /// <param name="collection">The collection identity, which may be null.</param>
    /// <param name="accessMethod">The application access action.</param>
    /// <param name="writeAccess">Whether the action modifies the collection.</param>
    internal void AccessCollection(IEnumerable? collection, Action? accessMethod, bool writeAccess) =>
        GetSynchronizationInfo(collection).AccessCollection(collection, accessMethod, writeAccess);

    /// <summary>Gets the current registration, or the unsynchronized default.</summary>
    /// <param name="collection">The collection identity, which may be null.</param>
    /// <returns>The registration snapshot.</returns>
    internal SynchronizationInfo GetSynchronizationInfo(IEnumerable? collection)
    {
        var key = new WeakCollectionKey(collection);
        lock (_gate)
        {
            return _registrations.TryGetValue(key, out var information) ? information : default;
        }
    }

    /// <summary>Removes keys whose collections have been collected.</summary>
    private void RemoveCollectedCollections()
    {
        List<WeakCollectionKey>? collected = null;
        foreach (var key in _registrations.Keys)
        {
            if (key.Target is null)
            {
                (collected ??= []).Add(key);
            }
        }

        foreach (var key in collected ?? [])
        {
            _ = _registrations.Remove(key);
        }

        RemoveCollectedViewCollections();
    }

    /// <summary>Removes cached view entries whose source collections have been collected.</summary>
    private void RemoveCollectedViewCollections()
    {
        List<WeakCollectionKey>? collected = null;
        foreach (var key in _cachedViews.Keys)
        {
            if (key.Target is null)
            {
                (collected ??= []).Add(key);
            }
        }

        foreach (var key in collected ?? [])
        {
            _ = _cachedViews.Remove(key);
        }
    }

    /// <summary>Captures one synchronization policy without retaining application callback owners.</summary>
    internal readonly record struct SynchronizationInfo
    {
        /// <summary>Distinguishes a static callback from a collected callback target.</summary>
        private static readonly object StaticCallbackTarget = new();

        /// <summary>Retains the sentinel weak reference without retaining application targets.</summary>
        private static readonly WeakReference StaticCallbackReference = new(StaticCallbackTarget);

        /// <summary>Stores a strong monitor object or a weak callback context.</summary>
        private readonly object? _context;

        /// <summary>Retains the callback method independently of its application target.</summary>
        private readonly MethodInfo? _callbackMethod;

        /// <summary>References the callback target weakly, or references the static sentinel.</summary>
        private readonly WeakReference? _callbackTarget;

        /// <summary>Initializes a new instance of the <see cref="SynchronizationInfo"/> struct.</summary>
        /// <param name="context">The monitor object or callback context.</param>
        /// <param name="callback">The callback, or null for monitor synchronization.</param>
        internal SynchronizationInfo(object? context, CollectionSynchronizationCallback? callback)
        {
            if (callback is null)
            {
                _context = context;
                _callbackMethod = null;
                _callbackTarget = null;
            }
            else
            {
                _context = new WeakReference(context);
                _callbackMethod = callback.Method;
                _callbackTarget = callback.Target is { } target ? new(target) : StaticCallbackReference;
            }
        }

        /// <summary>Gets whether a monitor or callback was registered, including an expired weak callback.</summary>
        internal bool IsSynchronized => _context is not null || _callbackMethod is not null;

        /// <summary>Invokes the application policy or directly acquires its monitor.</summary>
        /// <param name="collection">The collection passed back to the callback.</param>
        /// <param name="accessMethod">The access action passed back to the callback.</param>
        /// <param name="writeAccess">Whether the access modifies the collection.</param>
        internal void AccessCollection(IEnumerable? collection, Action? accessMethod, bool writeAccess)
        {
            if (_callbackMethod is not null)
            {
                var callbackTarget = _callbackTarget!.Target ?? throw new InvalidOperationException(
                    $"Synchronization callback for '{collection}' collection is no longer available.\\n This could happen if the callback is an anonymous method.");
                var target = ReferenceEquals(_callbackTarget, StaticCallbackReference) ? null : callbackTarget;
                var context = _context is WeakReference reference ? reference.Target : _context;
                _ = _callbackMethod.Invoke(target, [collection, context, accessMethod, writeAccess]);
            }
            else if (_context is not null)
            {
                lock (_context)
                {
                    accessMethod!();
                }
            }
            else
            {
                accessMethod!();
            }
        }
    }

    /// <summary>Preserves weak collection identity and the canonical virtual hash-code lookup.</summary>
    private readonly struct WeakCollectionKey : IEquatable<WeakCollectionKey>
    {
        /// <summary>The canonical hash used for null lookup keys.</summary>
        private const int NullHashCode = 314_159;

        /// <summary>References the collection without extending its lifetime.</summary>
        private readonly WeakReference _reference;

        /// <summary>Stores the collection hash calculated when this lookup key was created.</summary>
        private readonly int _hashCode;

        /// <summary>Initializes a new instance of the <see cref="WeakCollectionKey"/> struct.</summary>
        /// <param name="collection">The collection identity.</param>
        internal WeakCollectionKey(IEnumerable? collection)
        {
            _reference = new(collection);
            _hashCode = collection?.GetHashCode() ?? NullHashCode;
        }

        /// <summary>Gets the currently live collection.</summary>
        internal object? Target => _reference.Target;

        /// <summary>Compares two weak collection identities.</summary>
        /// <param name="left">The first identity.</param>
        /// <param name="right">The second identity.</param>
        /// <returns>Whether both identities match.</returns>
        public static bool operator ==(WeakCollectionKey left, WeakCollectionKey right) => left.Equals(right);

        /// <summary>Compares two weak collection identities for inequality.</summary>
        /// <param name="left">The first identity.</param>
        /// <param name="right">The second identity.</param>
        /// <returns>Whether the identities differ.</returns>
        public static bool operator !=(WeakCollectionKey left, WeakCollectionKey right) => !left.Equals(right);

        /// <inheritdoc/>
        public bool Equals(WeakCollectionKey other)
        {
            var target = Target;
            var otherTarget = other.Target;
            return target is not null && otherTarget is not null
                ? ReferenceEquals(target, otherTarget)
                : ReferenceEquals(_reference, other._reference);
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is WeakCollectionKey other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => _hashCode;
    }
}
