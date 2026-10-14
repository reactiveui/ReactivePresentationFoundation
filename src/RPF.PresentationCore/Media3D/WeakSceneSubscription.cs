// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Observes mutable shared resources without retaining their scene consumers.</summary>
internal sealed class WeakSceneSubscription : IDisposable
{
    /// <summary>Retains the resource while its consumer owns the subscription.</summary>
    private Freezable? _source;

    /// <summary>Retains the exact handler needed for replacement cleanup.</summary>
    private EventHandler? _handler;

    /// <summary>Initializes a new instance of the <see cref="WeakSceneSubscription"/> class.</summary>
    private WeakSceneSubscription()
    {
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_source is { IsFrozen: false } source && _handler is { } handler)
        {
            source.Changed -= handler;
        }

        _source = null;
        _handler = null;
    }

    /// <summary>Creates a weak consumer subscription only for a mutable resource.</summary>
    /// <typeparam name="T">The scene consumer type.</typeparam>
    /// <param name="source">The shared resource.</param>
    /// <param name="owner">The weakly observed consumer.</param>
    /// <param name="changed">The consumer invalidation action.</param>
    /// <returns>The retained subscription, or null for absent/frozen resources.</returns>
    internal static WeakSceneSubscription? Create<T>(Freezable? source, T owner, Action<T> changed)
        where T : class
    {
        if (source?.IsFrozen != false)
        {
            return null;
        }

        var subscription = new WeakSceneSubscription { _source = source };
        var weakOwner = new WeakReference<T>(owner);
        var weakSource = new WeakReference<Freezable>(source);
        EventHandler? handler = null;
        handler = (_, _) =>
        {
            if (weakOwner.TryGetTarget(out var target))
            {
                changed(target);
                return;
            }

            if (!weakSource.TryGetTarget(out var current) || current.IsFrozen)
            {
                return;
            }

            current.Changed -= handler;
        };
        subscription._handler = handler;
        source.Changed += handler;
        return subscription;
    }
}
