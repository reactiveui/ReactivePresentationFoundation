// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.IO;

namespace RPF.FontOracle;

/// <summary>Keeps native font-cache source files alive through every observation.</summary>
public static class FixtureFileLifetime
{
    /// <summary>Gets the unique source files awaiting assembly-wide cleanup.</summary>
    internal static ConcurrentBag<string> CreatedPaths { get; } = [];

    /// <summary>Deletes source files only after all native font-cache observations have completed.</summary>
    [After(Assembly)]
    public static void DeleteFixtureFiles()
    {
        foreach (var path in CreatedPaths)
        {
            File.Delete(path);
            Directory.Delete(Path.GetDirectoryName(path)!);
        }
    }
}
