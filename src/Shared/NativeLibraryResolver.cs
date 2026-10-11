namespace RPF.Internal;

internal static class NativeLibraryResolver
{
    internal static void Initialize(Assembly assembly) => NativeLibrary.SetDllImportResolver(assembly, Resolve);

    private static nint Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (libraryName is not ("rpf_native" or "rpf_window"))
        {
            return 0;
        }

        var directory = Path.GetDirectoryName(assembly.Location);
        if (string.IsNullOrEmpty(directory))
        {
            return 0;
        }

        var filename = OperatingSystem.IsWindows() ? libraryName + ".dll"
            : "lib" + libraryName + (OperatingSystem.IsMacOS() ? ".dylib" : ".so");
        var path = Path.Combine(directory, filename);
        // Only the known first-party library beside its owning assembly is considered.
        // Returning zero preserves normal NuGet runtime-asset resolution.
        return File.Exists(path) && NativeLibrary.TryLoad(path, out var handle) ? handle : 0;
    }
}
