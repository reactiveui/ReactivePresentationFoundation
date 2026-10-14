// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Internal;

/// <summary>Provides native library resolver behavior.</summary>
internal static class NativeLibraryResolver
{
    /// <summary>Performs the initialize operation.</summary>
    /// <param name = "assembly">The assembly value.</param>
    internal static void Initialize(Assembly assembly) => NativeLibrary.SetDllImportResolver(assembly, Resolve);

    /// <summary>Performs the resolve operation.</summary>
    /// <param name = "libraryName">The libraryName value.</param>
    /// <param name = "assembly">The assembly value.</param>
    /// <param name = "searchPath">The searchPath value.</param>
    /// <returns>The operation result.</returns>
    private static nint Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (libraryName is not ("rpf_native" or "rpf_window" or "rpf_media" or "rpf_viewport_native"))
        {
            return 0;
        }

        var directory = Path.GetDirectoryName(assembly.Location);
        if (string.IsNullOrEmpty(directory))
        {
            return 0;
        }

        var filename = OperatingSystem.IsWindows() ? $"{libraryName}.dll" : $"lib{libraryName}{(OperatingSystem.IsMacOS() ? ".dylib" : ".so")}";
        var path = Path.Combine(directory, filename);

        // Only the known first-party library beside its owning assembly is considered.
        // Returning zero preserves normal NuGet runtime-asset resolution.
        return File.Exists(path) && NativeLibrary.TryLoad(path, out var handle) ? handle : 0;
    }
}
