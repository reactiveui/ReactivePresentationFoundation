// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.Presentation;

/// <summary>Holds the platform services of <see cref="HwndSource"/>.</summary>
public static class HwndSourceRuntime
{
    /// <summary>Gets or sets the factory that creates native windows for sources. Null, the default, gives a source a synthetic handle without a window.</summary>
    public static IHwndSourceWindowFactory? WindowFactory { get; set; }

    /// <summary>Runs one step of every live source that has a native window: window events, input, layout and drawing. The application calls this from its window pump.</summary>
    public static void PumpWindows() => HwndSource.PumpNativeWindows();
}
