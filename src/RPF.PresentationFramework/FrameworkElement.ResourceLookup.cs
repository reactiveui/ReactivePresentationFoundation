// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides shared resource lookup through actual framework ownership.</summary>
public partial class FrameworkElement
{
    /// <summary>Resolves the same ordered scopes for visual and nonvisual framework owners.</summary>
    /// <param name="owner">The starting framework owner.</param>
    /// <param name="resourceKey">The resource key.</param>
    /// <param name="canCache">Whether the value can be cached.</param>
    /// <param name="found">Whether a scope contains the key.</param>
    /// <returns>The resolved resource or null.</returns>
    internal static object? TryFindResource(DependencyObject owner, object resourceKey, out bool canCache, out bool found)
    {
        ArgumentNullException.ThrowIfNull(resourceKey);
        owner.VerifyAccess();
        for (DependencyObject? ancestor = owner; ancestor is not null; ancestor = GetResourceParent(ancestor))
        {
            var resources = ancestor switch
            {
                FrameworkElement element => element.Resources,
                FrameworkContentElement content => content.Resources,
                _ => null,
            };
            if (resources is not null && resources.TryGetValue(resourceKey, out var value, out canCache))
            {
                found = true;
                return value;
            }
        }

        canCache = true;
        object? applicationValue = null;
        found = Application.CurrentOrNull?.Resources.TryGetValue(resourceKey, out applicationValue, out canCache) == true;
        return found ? applicationValue : null;
    }

    /// <summary>Gets the next resource scope without changing public logical ownership.</summary>
    /// <param name="owner">The current resource owner.</param>
    /// <returns>The next resource context.</returns>
    internal static DependencyObject? GetResourceParent(DependencyObject owner) =>
        owner is FrameworkContentElement content
            ? content.GetContentContextParent()
            : Media.Visual.GetParentContext(owner);
}
