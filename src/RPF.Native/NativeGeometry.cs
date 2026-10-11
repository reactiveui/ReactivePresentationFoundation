namespace RPF.Native;

/// <summary>Calls the portable native geometry ABI. Requires rpf_native in the library search path.</summary>
public static class NativeGeometry
{
    /// <summary>Gets the native ABI version.</summary>
    public static uint AbiVersion => NativeMethods.GetAbiVersion();

    /// <summary>Gets capability flags. Bit 0 means rectangle hit testing; bit 1 is reserved for rendering.</summary>
    public static uint Capabilities => NativeMethods.GetCapabilities();

    /// <summary>Tests half-open rectangle containment. Returns -1 for invalid geometry, 0 outside, or 1 inside.</summary>
    public static int Contains(double x, double y, double width, double height, double pointX, double pointY) =>
        NativeMethods.RectContains(x, y, width, height, pointX, pointY);
}

internal static partial class NativeMethods
{

    [LibraryImport("rpf_native", EntryPoint = "rpf_abi_version")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories | DllImportSearchPath.AssemblyDirectory)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial uint GetAbiVersion();

    [LibraryImport("rpf_native", EntryPoint = "rpf_capabilities")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories | DllImportSearchPath.AssemblyDirectory)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial uint GetCapabilities();

    [LibraryImport("rpf_native", EntryPoint = "rpf_rect_contains")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories | DllImportSearchPath.AssemblyDirectory)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int RectContains(double x, double y, double width, double height, double pointX, double pointY);
}
