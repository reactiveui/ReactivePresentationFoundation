// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Allows a presentation host to show the icon of a window on its native window. This interface is an RPF addition to WPF.</summary>
public interface IWindowIconHost
{
    /// <summary>Shows an icon for the native window.</summary>
    /// <param name="icon">The image to show, or null for the default icon of the application.</param>
    void SetNativeIcon(ImageSource? icon);
}
