// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust;

/// <summary>Provides native methods behavior.</summary>
internal static partial class NativeMethods
{
    /// <summary>Initializes static members of the <see cref="NativeMethods"/> class.</summary>
    static NativeMethods() => RPF.Internal.NativeLibraryResolver.Initialize(typeof(NativeMethods).Assembly);

    /// <summary>Dequeues one native packet in captured input order.</summary>
    /// <param name="handle">The owning window handle.</param>
    /// <param name="version">The requested ABI version.</param>
    /// <param name="size">The destination packet size.</param>
    /// <param name="input">The captured input packet.</param>
    /// <returns>One for input, zero when empty, or a negative ABI or overflow error.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_next_event")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int NextEvent(ulong handle, uint version, uint size, out NativeWindowEvent input);

    /// <summary>Normalizes missing physical-key scan codes while preserving character packets.</summary>
    /// <param name="message">The Win32 message identity.</param>
    /// <param name="virtualKey">The virtual key identity.</param>
    /// <param name="flags">The original scan-code and transition flags.</param>
    /// <param name="mappedScanCode">The OS-mapped scan code.</param>
    /// <returns>The preserved flags with any missing scan code filled.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_normalize_key_message")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial long NormalizeKeyMessage(uint message, uint virtualKey, long flags, uint mappedScanCode);

    /// <summary>Drains one versioned keyboard packet.</summary>
    /// <param name="handle">The native window handle.</param>
    /// <param name="version">The requested ABI version.</param>
    /// <param name="size">The packet size.</param>
    /// <param name="input">The returned packet.</param>
    /// <returns>One for a packet, zero when empty, or a negative error.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_next_input")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int NextInput(ulong handle, uint version, uint size, out NativeInputEvent input);

    /// <summary>Reports native OS activation.</summary>
    /// <param name="handle">The native window handle.</param>
    /// <returns>One when active, zero when inactive, or a negative error.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_is_active")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int IsActive(ulong handle);

    /// <summary>Performs the is main thread operation.</summary>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_is_main_thread")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int IsMainThread();

    /// <summary>Performs the create operation.</summary>
    /// <param name="title">The title value.</param>
    /// <param name="length">The length value.</param>
    /// <param name="width">The width value.</param>
    /// <param name="height">The height value.</param>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_create")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial ulong Create([In] byte[] title, uint length, uint width, uint height);

    /// <summary>Loads an application icon when a separate executable hosts the window.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="path">The UTF-8 application executable path.</param>
    /// <param name="length">The path byte count.</param>
    /// <returns>Zero on success or a negative error.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_set_icon_path")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int SetIconPath(ulong handle, [In] byte[] path, uint length);

    /// <summary>Performs the poll operation.</summary>
    /// <param name="handle">The handle value.</param>
    /// <param name="state">The state value.</param>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_poll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Poll(ulong handle, out NativeWindowState state);

    /// <summary>Performs the present operation.</summary>
    /// <param name="handle">The handle value.</param>
    /// <param name="pixels">The pixels value.</param>
    /// <param name="count">The count value.</param>
    /// <param name="width">The width value.</param>
    /// <param name="height">The height value.</param>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_present")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Present(ulong handle, nint pixels, ulong count, uint width, uint height);

    /// <summary>Performs the close operation.</summary>
    /// <param name="handle">The handle value.</param>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_close")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Close(ulong handle);

    /// <summary>Performs the set topmost operation.</summary>
    /// <param name="handle">The handle value.</param>
    /// <param name="topmost">The topmost value.</param>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_topmost")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int SetTopmost(ulong handle, uint topmost);

    /// <summary>Performs the next pointer operation.</summary>
    /// <param name="handle">The handle value.</param>
    /// <param name="pointer">The pointer value.</param>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_next_pointer")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int NextPointer(ulong handle, out NativePointerEvent pointer);

    /// <summary>Reads the clipboard wire packet.</summary>
    /// <param name="data">The owned packet.</param>
    /// <param name="length">The packet length.</param>
    /// <returns>Zero on success.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_clipboard_get")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int GetClipboard(out nint data, out uint length);

    /// <summary>Publishes the clipboard wire packet.</summary>
    /// <param name="data">The packet.</param>
    /// <param name="length">The packet length.</param>
    /// <param name="copy">Whether exit persistence is required.</param>
    /// <returns>Zero on success.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_clipboard_set")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int SetClipboard([In] byte[] data, uint length, uint copy);

    /// <summary>Releases a clipboard packet.</summary>
    /// <param name="data">The packet.</param>
    /// <param name="length">The packet length.</param>
    [LibraryImport("rpf_window", EntryPoint = "rpf_clipboard_free")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void FreeClipboard(nint data, uint length);

    /// <summary>Clears the OS clipboard.</summary>
    /// <returns>Zero on success.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_clipboard_clear")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int ClearClipboard();

    /// <summary>Dequeues a versioned native wheel packet.</summary>
    /// <param name="handle">The window handle.</param>
    /// <param name="version">The requested ABI version.</param>
    /// <param name="size">The destination size.</param>
    /// <param name="wheel">The wheel packet.</param>
    /// <returns>One for a packet, zero when empty, or a negative ABI error.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_next_wheel")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int NextWheel(ulong handle, uint version, uint size, out NativeWheelEvent wheel);

    /// <summary>Reports whether the owner's backend supports absolute popup placement.</summary>
    /// <param name="owner">The owner window identity.</param>
    /// <returns>One for support, zero for unsupported, or a negative invalid-handle error.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_supports_popup")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int SupportsPopup(ulong owner);

    /// <summary>Creates an initially placed borderless popup without unsolicited activation.</summary>
    /// <param name="owner">The owner window identity.</param>
    /// <param name="title">The UTF-8 title.</param>
    /// <param name="length">The title byte count.</param>
    /// <param name="version">The requested ABI version.</param>
    /// <param name="size">The configuration size.</param>
    /// <param name="configuration">The logical screen client rectangle.</param>
    /// <param name="handle">The resulting private window identity.</param>
    /// <returns>Zero on success or a negative failure status.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_create_popup")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int CreatePopup(ulong owner, [In] byte[] title, uint length, uint version, uint size, in NativePopupConfiguration configuration, out ulong handle);

    /// <summary>Updates the popup rectangle on its creating thread.</summary>
    /// <param name="handle">The popup identity.</param>
    /// <param name="version">The requested ABI version.</param>
    /// <param name="size">The configuration size.</param>
    /// <param name="configuration">The logical screen client rectangle.</param>
    /// <returns>Zero on success or a negative failure status.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_configure_popup")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int ConfigurePopup(ulong handle, uint version, uint size, in NativePopupConfiguration configuration);

    /// <summary>Reads logical client and work-area screen geometry.</summary>
    /// <param name="handle">The window identity.</param>
    /// <param name="version">The requested ABI version.</param>
    /// <param name="size">The geometry size.</param>
    /// <param name="geometry">The native geometry.</param>
    /// <returns>Zero on success, minus four for unsupported positioning, or another negative error.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_geometry")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int GetGeometry(ulong handle, uint version, uint size, out NativeWindowGeometry geometry);
}
