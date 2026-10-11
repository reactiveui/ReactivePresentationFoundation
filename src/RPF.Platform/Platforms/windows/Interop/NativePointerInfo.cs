// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>POINTER_INFO</c>: the state of a pointer that a window message reports.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativePointerInfo
{
    /// <summary>Gets or sets the kind of pointer: pen, touch, mouse or touch pad.</summary>
    internal uint PointerType { get; set; }

    /// <summary>Gets or sets the identifier of the pointer.</summary>
    internal uint PointerId { get; set; }

    /// <summary>Gets or sets the identifier of the frame the pointer belongs to.</summary>
    internal uint FrameId { get; set; }

    /// <summary>Gets or sets the POINTER_FLAG_ values.</summary>
    internal uint PointerFlags { get; set; }

    /// <summary>Gets or sets the handle of the source device.</summary>
    internal nint SourceDevice { get; set; }

    /// <summary>Gets or sets the window the pointer goes to.</summary>
    internal nint TargetWindow { get; set; }

    /// <summary>Gets or sets the location in screen pixels.</summary>
    internal NativePoint PixelLocation { get; set; }

    /// <summary>Gets or sets the location in HIMETRIC units.</summary>
    internal NativePoint HimetricLocation { get; set; }

    /// <summary>Gets or sets the raw location in screen pixels.</summary>
    internal NativePoint PixelLocationRaw { get; set; }

    /// <summary>Gets or sets the raw location in HIMETRIC units.</summary>
    internal NativePoint HimetricLocationRaw { get; set; }

    /// <summary>Gets or sets the time of the message in milliseconds.</summary>
    internal uint Time { get; set; }

    /// <summary>Gets or sets the number of history entries.</summary>
    internal uint HistoryCount { get; set; }

    /// <summary>Gets or sets the extra input data.</summary>
    internal int InputData { get; set; }

    /// <summary>Gets or sets the key states.</summary>
    internal uint KeyStates { get; set; }

    /// <summary>Gets or sets the performance counter value.</summary>
    internal ulong PerformanceCount { get; set; }

    /// <summary>Gets or sets the button that changed.</summary>
    internal int ButtonChangeType { get; set; }
}
