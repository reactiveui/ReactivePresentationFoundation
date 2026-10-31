// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Platform.Guard.Unguarded;

/// <summary>
/// Loads libraries from lambda, async, iterator and local-function bodies with no platform declaration, so the scanner must report each body.
/// The Windows-only sibling shares the static lambda closure class and must stay unreported.
/// </summary>
internal static class CompilerGeneratedMembers
{
    /// <summary>The gdi32 library name.</summary>
    private const string Gdi32 = "gdi32.dll";

    /// <summary>The user32 library name.</summary>
    private const string User32 = "user32.dll";

    /// <summary>Loads gdi32 from a static lambda.</summary>
    /// <returns>The library handle.</returns>
    internal static nint LoadFromStaticLambda() => Invoke(static () => NativeLibrary.Load(Gdi32));

    /// <summary>Loads a captured library name from a capturing lambda.</summary>
    /// <param name="name">The library name.</param>
    /// <returns>The library handle.</returns>
    internal static nint LoadFromCapturingLambda(string name) => Invoke(() => NativeLibrary.Load(name));

    /// <summary>Loads gdi32 after an await.</summary>
    /// <returns>The library handle.</returns>
    internal static async Task<nint> LoadAsync()
    {
        await Task.Yield();
        return NativeLibrary.Load(Gdi32);
    }

    /// <summary>Loads gdi32 from an iterator.</summary>
    /// <returns>The library handles.</returns>
    internal static IEnumerable<nint> LoadIterated()
    {
        yield return NativeLibrary.Load(Gdi32);
    }

    /// <summary>Loads gdi32 from a static local function.</summary>
    /// <returns>The library handle.</returns>
    internal static nint LoadFromLocalFunction()
    {
        return Load();

        static nint Load() => NativeLibrary.Load(Gdi32);
    }

    /// <summary>Loads user32 from a lambda inside a Windows-only member.</summary>
    /// <returns>The library handle.</returns>
    [SupportedOSPlatform("windows")]
    internal static nint LoadFromWindowsOnlyLambda() => Invoke(static () => NativeLibrary.Load(User32));

    /// <summary>Runs a load delegate.</summary>
    /// <param name="load">The load delegate.</param>
    /// <returns>The library handle.</returns>
    private static nint Invoke(Func<nint> load) => load();
}
