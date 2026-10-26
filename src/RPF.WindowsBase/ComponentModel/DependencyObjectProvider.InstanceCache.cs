// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Runtime.CompilerServices;
using System.Windows;

namespace MS.Internal.ComponentModel;

/// <summary>Composes per-object component metadata without adding dependency-property values or strong global ownership.</summary>
internal sealed partial class DependencyObjectProvider
{
    /// <summary>Retains sparse cache dictionaries with ephemeron ownership, including dictionary-to-owner cycles.</summary>
    private static readonly ConditionalWeakTable<DependencyObject, IDictionary> ComponentCaches = new();

    /// <inheritdoc/>
    public override IDictionary? GetCache(object instance)
    {
        if (instance is not DependencyObject owner)
        {
            return base.GetCache(instance);
        }

        if (ComponentCaches.TryGetValue(owner, out var cache))
        {
            return cache;
        }

        return owner.IsSealed ? null : ComponentCaches.GetValue(owner, static _ => new Hashtable());
    }
}
