// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides the touch frame notification for the current process.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "WPF exposes a custom touch frame delegate that must keep its canonical name.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "WPF exposes a custom touch frame delegate that must keep its canonical name.")]
public static class Touch
{
    /// <summary>Stores the frame subscribers.</summary>
    private static TouchFrameEventHandler _frameReported;

    /// <summary>Occurs when a touch frame is reported.</summary>
    public static event TouchFrameEventHandler FrameReported
    {
        add => _frameReported += value;
        remove => _frameReported -= value;
    }

    /// <summary>Gets whether any handler listens to the touch frame event.</summary>
    internal static bool HasFrameSubscribers => _frameReported is not null;

    /// <summary>Reports a touch frame to the subscribers.</summary>
    /// <param name="frame">The frame to report.</param>
    internal static void ReportFrame(TouchFrameEventArgs frame) => _frameReported?.Invoke(null, frame);
}

#nullable restore annotations
