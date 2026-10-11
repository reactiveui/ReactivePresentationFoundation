// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Threading;

namespace System.IO.Packaging;

/// <summary>Holds packages by URI so pack URIs can resolve them.</summary>
public static class PackageStore
{
    /// <summary>Guards the package table.</summary>
    private static readonly Lock Gate = new();

    /// <summary>Stores the packages by URI.</summary>
    private static readonly Dictionary<Uri, Package> Packages = [];

    /// <summary>Adds a package under a URI.</summary>
    /// <param name="uri">The URI that identifies the package.</param>
    /// <param name="package">The package to add.</param>
    /// <exception cref="ArgumentException">A package is already stored under the URI.</exception>
    public static void AddPackage(Uri uri, Package package)
    {
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentNullException.ThrowIfNull(package);
        lock (Gate)
        {
            if (Packages.ContainsKey(uri))
            {
                throw new ArgumentException("A package is already stored under this URI.", nameof(uri));
            }

            Packages.Add(uri, package);
        }
    }

    /// <summary>Gets the package stored under a URI.</summary>
    /// <param name="uri">The URI that identifies the package.</param>
    /// <returns>The package, or null when none is stored under the URI.</returns>
    public static Package? GetPackage(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        lock (Gate)
        {
            return Packages.TryGetValue(uri, out var package) ? package : null;
        }
    }

    /// <summary>Removes the package stored under a URI.</summary>
    /// <param name="uri">The URI that identifies the package.</param>
    public static void RemovePackage(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        lock (Gate)
        {
            _ = Packages.Remove(uri);
        }
    }
}
