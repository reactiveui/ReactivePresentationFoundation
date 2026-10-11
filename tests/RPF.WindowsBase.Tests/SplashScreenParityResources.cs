// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>A resource provider that serves fixed entries and records each lookup.</summary>
internal sealed class SplashScreenParityResources : SplashScreenResources.IProvider
{
    /// <summary>The resource entries keyed by their exact lower-case names.</summary>
    private readonly Dictionary<string, byte[]> _entries = [with(StringComparer.Ordinal)];

    /// <summary>The resource names in the order that they were requested.</summary>
    private readonly List<string> _requests = [];

    /// <summary>Gets the resource names in the order that they were requested.</summary>
    internal IReadOnlyList<string> Requests => _requests;

    /// <summary>Gets the number of times that the cached resources were released.</summary>
    internal int ReleaseCount { get; private set; }

    /// <summary>Gets or sets the action that a release runs after it has been counted. A test sets it to throw, which simulates a failing release.</summary>
    internal Action? ReleaseBehavior { get; set; }

    /// <inheritdoc/>
    public Stream? GetStream(string resourceName, CultureInfo culture)
    {
        _requests.Add(resourceName);
        return _entries.TryGetValue(resourceName, out var content) ? new MemoryStream(content, writable: false) : null;
    }

    /// <inheritdoc/>
    public void ReleaseAllResources()
    {
        ReleaseCount++;
        ReleaseBehavior?.Invoke();
    }

    /// <summary>Adds a resource entry.</summary>
    /// <param name="resourceName">The exact resource name.</param>
    /// <param name="content">The resource bytes.</param>
    /// <returns>This provider, for chaining.</returns>
    internal SplashScreenParityResources Add(string resourceName, byte[] content)
    {
        _entries[resourceName] = content;
        return this;
    }
}
