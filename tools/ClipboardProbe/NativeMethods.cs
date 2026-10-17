// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RPF.Tools;

/// <summary>Provides the minimal native window ABI needed by the clipboard probe.</summary>
internal static partial class NativeMethods
{
    /// <summary>Registers exact-path resolution for the first-party native library.</summary>
    static NativeMethods() => RPF.Internal.NativeLibraryResolver.Initialize(typeof(NativeMethods).Assembly);

    /// <summary>Reads the current clipboard image packet.</summary>
    /// <param name="data">The returned native allocation.</param>
    /// <param name="length">The returned allocation length.</param>
    /// <returns>Zero on success.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_clipboard_get_image")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int GetImage(out nint data, out uint length);

    /// <summary>Releases a native clipboard allocation.</summary>
    /// <param name="data">The allocation address.</param>
    /// <param name="length">The exact allocation length.</param>
    [LibraryImport("rpf_window", EntryPoint = "rpf_clipboard_free")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Free(nint data, uint length);

    /// <summary>Creates a native test surface.</summary>
    /// <param name="title">The UTF-8 title.</param>
    /// <param name="length">The title byte count.</param>
    /// <param name="width">The surface width.</param>
    /// <param name="height">The surface height.</param>
    /// <returns>The native identity, or zero on failure.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_create")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial ulong Create([In] byte[] title, uint length, uint width, uint height);

    /// <summary>Reads the current native test-surface state.</summary>
    /// <param name="handle">The native identity.</param>
    /// <param name="state">The returned state.</param>
    /// <returns>Zero on success.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_poll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Poll(ulong handle, out ProbeWindowState state);

    /// <summary>Reads the next ordered native input packet.</summary>
    /// <param name="handle">The native identity.</param>
    /// <param name="version">The input ABI version.</param>
    /// <param name="size">The destination packet size.</param>
    /// <param name="input">The captured input packet.</param>
    /// <returns>One for input, zero when empty, or a negative ABI or overflow error.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_next_event")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int NextEvent(ulong handle, uint version, uint size, out ProbeWindowEvent input);

    /// <summary>Presents the activation surface.</summary>
    /// <param name="handle">The native identity.</param>
    /// <param name="pixels">The pixel buffer.</param>
    /// <param name="count">The pixel count.</param>
    /// <param name="width">The surface width.</param>
    /// <param name="height">The surface height.</param>
    /// <returns>Zero on success.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_present")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Present(ulong handle, nint pixels, ulong count, uint width, uint height);

    /// <summary>Closes the native test surface.</summary>
    /// <param name="handle">The native identity.</param>
    /// <returns>Zero on success.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_close")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Close(ulong handle);

    /// <summary>Represents the fixed native window-state packet.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly struct ProbeWindowState : IEquatable<ProbeWindowState>
    {
        /// <summary>The current physical width.</summary>
        private readonly uint _width;

        /// <summary>The current physical height.</summary>
        private readonly uint _height;

        /// <summary>The pointer X coordinate.</summary>
        private readonly float _mouseX;

        /// <summary>The pointer Y coordinate.</summary>
        private readonly float _mouseY;

        /// <summary>One while the primary pointer button is pressed.</summary>
        private readonly uint _leftButton;

        /// <summary>One while the surface remains open.</summary>
        private readonly uint _open;

        /// <summary>Gets whether the primary pointer button is pressed.</summary>
        internal uint LeftButton => _leftButton;

        /// <summary>Gets whether the surface remains open.</summary>
        internal uint Open => _open;

        /// <summary>Determines whether two packets contain the same native values.</summary>
        /// <param name="left">The first packet.</param>
        /// <param name="right">The second packet.</param>
        /// <returns><see langword="true"/> when every field matches.</returns>
        public static bool operator ==(ProbeWindowState left, ProbeWindowState right) => left.Equals(right);

        /// <summary>Determines whether two packets contain different native values.</summary>
        /// <param name="left">The first packet.</param>
        /// <param name="right">The second packet.</param>
        /// <returns><see langword="true"/> when any field differs.</returns>
        public static bool operator !=(ProbeWindowState left, ProbeWindowState right) => !left.Equals(right);

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is ProbeWindowState other && Equals(other);

        /// <inheritdoc/>
        public bool Equals(ProbeWindowState other) => _width == other._width
            && _height == other._height
            && BitConverter.SingleToInt32Bits(_mouseX) == BitConverter.SingleToInt32Bits(other._mouseX)
            && BitConverter.SingleToInt32Bits(_mouseY) == BitConverter.SingleToInt32Bits(other._mouseY)
            && _leftButton == other._leftButton
            && _open == other._open;

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(_width, _height, _mouseX, _mouseY, _leftButton, _open);
    }

    /// <summary>Represents the fixed native ordered-input packet.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal record struct ProbeWindowEvent
    {
        /// <summary>Gets or sets the ABI version.</summary>
        internal uint Version { get; set; }

        /// <summary>Gets or sets the event category.</summary>
        internal uint Category { get; set; }

        /// <summary>Gets or sets the category-specific event kind.</summary>
        internal uint Kind { get; set; }

        /// <summary>Gets or sets the portable physical-key code.</summary>
        internal uint Key { get; set; }

        /// <summary>Gets or sets the committed Unicode scalar.</summary>
        internal uint Scalar { get; set; }

        /// <summary>Gets or sets the held modifier flags.</summary>
        internal uint Modifiers { get; set; }

        /// <summary>Gets or sets whether the key press repeats.</summary>
        internal uint Repeat { get; set; }

        /// <summary>Gets or sets the client horizontal coordinate.</summary>
        internal float X { get; set; }

        /// <summary>Gets or sets the client vertical coordinate.</summary>
        internal float Y { get; set; }

        /// <summary>Gets or sets the pointer button identity.</summary>
        internal uint Button { get; set; }

        /// <summary>Gets or sets the horizontal wheel delta.</summary>
        internal int Horizontal { get; set; }

        /// <summary>Gets or sets the vertical wheel delta.</summary>
        internal int Vertical { get; set; }
    }
}
