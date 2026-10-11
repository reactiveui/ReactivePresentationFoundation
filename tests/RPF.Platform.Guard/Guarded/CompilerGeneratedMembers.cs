// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Platform.Guard.Guarded;

/// <summary>Loads libraries from lambda, async, iterator and local-function bodies under method-level Windows platform declarations, so the scanner must accept them.</summary>
internal static class CompilerGeneratedMembers
{
    /// <summary>The gdi32 library name.</summary>
    private const string Gdi32 = "gdi32.dll";

    /// <summary>Loads gdi32 from a static lambda on Windows only.</summary>
    /// <returns>The library handle.</returns>
    [SupportedOSPlatform("windows")]
    internal static nint LoadFromStaticLambda() => Invoke(static () => NativeLibrary.Load(Gdi32));

    /// <summary>Loads a captured library name from a capturing lambda on Windows only.</summary>
    /// <param name="name">The library name.</param>
    /// <returns>The library handle.</returns>
    [SupportedOSPlatform("windows")]
    internal static nint LoadFromCapturingLambda(string name) => Invoke(() => NativeLibrary.Load(name));

    /// <summary>Loads gdi32 after an await on Windows only.</summary>
    /// <returns>The library handle.</returns>
    [SupportedOSPlatform("windows")]
    internal static async Task<nint> LoadAsync()
    {
        await Task.Yield();
        return NativeLibrary.Load(Gdi32);
    }

    /// <summary>Loads gdi32 from an iterator on Windows only.</summary>
    /// <returns>The library handles.</returns>
    [SupportedOSPlatform("windows")]
    internal static IEnumerable<nint> LoadIterated()
    {
        yield return NativeLibrary.Load(Gdi32);
    }

    /// <summary>Loads gdi32 from a static local function on Windows only.</summary>
    /// <returns>The library handle.</returns>
    [SupportedOSPlatform("windows")]
    internal static nint LoadFromLocalFunction()
    {
        return Load();

        static nint Load() => NativeLibrary.Load(Gdi32);
    }

    /// <summary>Runs a load delegate.</summary>
    /// <param name="load">The load delegate.</param>
    /// <returns>The library handle.</returns>
    private static nint Invoke(Func<nint> load) => load();
}
