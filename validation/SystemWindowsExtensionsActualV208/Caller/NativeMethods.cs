using System.Runtime.InteropServices;

namespace ExtensionsBoundaryCallerV208;

internal static partial class NativeMethods
{
    [LibraryImport("v208_missing_native", EntryPoint = "getpid")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int MissingNative();

    [LibraryImport("v208native", EntryPoint = "getpid")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int NativePid();
}
