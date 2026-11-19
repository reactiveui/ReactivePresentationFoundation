// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

/// <summary>
/// The resources WPF keeps in its theme dictionaries under a component resource key, such as the style of the scroll viewer of a
/// menu. RPF builds them in code. Resource lookup finds them after the resources of the tree and of the application, so an
/// application can replace one by defining the same key.
/// </summary>
internal static class ThemeResources
{
    /// <summary>The factories of the resources, by key.</summary>
    private static readonly Dictionary<object, Func<object>> Factories = new()
    {
        [Controls.MenuScrollViewerStyle.Key] = Controls.MenuScrollViewerStyle.Create,
    };

    /// <summary>The resources that were created, by key. Each is created once and shared by every thread.</summary>
    private static readonly ConcurrentDictionary<object, Lazy<object>> Created = new();

    /// <summary>Finds a theme resource.</summary>
    /// <param name="resourceKey">The key.</param>
    /// <param name="resource">The resource.</param>
    /// <returns>Whether the key names a theme resource.</returns>
    internal static bool TryFind(object resourceKey, [NotNullWhen(true)] out object? resource)
    {
        if (resourceKey is ComponentResourceKey && Controls.PresentationUIResources.TryCreateNonShared(resourceKey, out resource))
        {
            return true;
        }

        if (resourceKey is not ComponentResourceKey || !Factories.TryGetValue(resourceKey, out var factory))
        {
            // The theme dictionary of the current theme and the generic dictionaries come after the resources built here.
            return SystemResources.TryFindThemeResource(resourceKey, out resource);
        }

        resource = Created.GetOrAdd(resourceKey, static (_, create) => new(create), factory).Value;
        return true;
    }
}
