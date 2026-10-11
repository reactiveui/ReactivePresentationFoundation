// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Allows a presentation host to follow the border style, resize mode and taskbar setting of a window. This interface is an RPF addition to WPF.</summary>
public interface IWindowChromeHost
{
    /// <summary>Applies the current WindowStyle, ResizeMode and ShowInTaskbar of the window to its native window.</summary>
    void UpdateNativeChrome();
}
