// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf Style.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
namespace System.Windows;

/// <summary>Provides resource lookup through the actual style inheritance chain.</summary>
public partial class Style
{
    /// <summary>Gets a value indicating whether the style has resources of its own, without creating its dictionary.</summary>
    internal bool HasResourceEntries => _resources is { Count: > 0 };

    /// <summary>Finds the first dictionary containing the key without creating resources.</summary>
    /// <param name="resourceKey">The requested key.</param>
    /// <param name="value">The stored value, including null.</param>
    /// <param name="canCache">The winning dictionary's cache permission.</param>
    /// <returns>Whether a dictionary contains the key.</returns>
    internal bool TryFindResource(object resourceKey, out object? value, out bool canCache)
    {
        for (Style? style = this; style is not null; style = style._basedOn)
        {
            if (style._resources is { } resources && resources.TryGetValue(resourceKey, out value, out canCache))
            {
                return true;
            }
        }

        value = null;
        canCache = true;
        return false;
    }

    /// <summary>Captures existing dictionaries in derived-to-base lookup order.</summary>
    /// <param name="scopes">The consumer's ordered scope snapshot.</param>
    internal void CaptureResourceScopes(List<ResourceDictionary> scopes)
    {
        for (Style? style = this; style is not null; style = style._basedOn)
        {
            if (style._resources is { } resources)
            {
                scopes.Add(resources);
            }
        }
    }
}
