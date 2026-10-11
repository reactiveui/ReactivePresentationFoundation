// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Promotes edited per-owner collection defaults without retaining their owner.</summary>
internal static class DefaultCollectionPromotion
{
    /// <summary>Subscribes a mutable default to its owner's promotion callback.</summary>
    /// <param name="owner">The owner, held weakly by the subscription.</param>
    /// <param name="child">The owned collection.</param>
    /// <param name="promote">The callback that records the first edit as a local value.</param>
    /// <returns>The subscription, or null for an immutable collection.</returns>
    internal static EventHandler? Listen(DependencyObject owner, Freezable child, Action<DependencyObject, Freezable> promote)
    {
        if (child.IsFrozen)
        {
            return null;
        }

        var weakOwner = new WeakReference<DependencyObject>(owner);
        EventHandler listener = (sender, args) =>
        {
            if (!weakOwner.TryGetTarget(out var target))
            {
                return;
            }

            promote(target, (Freezable)sender!);
        };
        child.Changed += listener;
        return listener;
    }

    /// <summary>Removes the first-edit subscription while its collection is mutable.</summary>
    /// <param name="child">The observed collection.</param>
    /// <param name="listener">The original subscription.</param>
    internal static void Remove(Freezable? child, EventHandler? listener)
    {
        if (listener is null || child is not { IsFrozen: false })
        {
            return;
        }

        child.Changed -= listener;
    }
}
