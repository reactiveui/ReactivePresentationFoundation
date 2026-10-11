namespace RPF.Platform.Rust;

[StructLayout(LayoutKind.Sequential)]
internal struct NativeWindowState
{
    internal uint Width;
    internal uint Height;
    internal float MouseX;
    internal float MouseY;
    internal uint LeftButton;
    internal uint Open;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativePointerEvent
{
    internal int Kind;
    internal float X;
    internal float Y;
    internal uint Button;
}

internal static partial class NativeMethods
{
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_is_main_thread")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories | DllImportSearchPath.AssemblyDirectory)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int IsMainThread();

    [LibraryImport("rpf_window", EntryPoint = "rpf_window_create")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories | DllImportSearchPath.AssemblyDirectory)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial ulong Create([In] byte[] title, uint length, uint width, uint height);

    [LibraryImport("rpf_window", EntryPoint = "rpf_window_poll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories | DllImportSearchPath.AssemblyDirectory)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Poll(ulong handle, out NativeWindowState state);

    [LibraryImport("rpf_window", EntryPoint = "rpf_window_present")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories | DllImportSearchPath.AssemblyDirectory)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Present(ulong handle, nint pixels, ulong count, uint width, uint height);

    [LibraryImport("rpf_window", EntryPoint = "rpf_window_close")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories | DllImportSearchPath.AssemblyDirectory)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Close(ulong handle);

    [LibraryImport("rpf_window", EntryPoint = "rpf_window_topmost")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories | DllImportSearchPath.AssemblyDirectory)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int SetTopmost(ulong handle, uint topmost);

    [LibraryImport("rpf_window", EntryPoint = "rpf_window_next_pointer")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories | DllImportSearchPath.AssemblyDirectory)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int NextPointer(ulong handle, out NativePointerEvent pointer);
}
