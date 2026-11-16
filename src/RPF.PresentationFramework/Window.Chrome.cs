// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs (CoerceAllowsTransparency, CoerceWindowStyle, VerifyConsistencyWithAllowsTransparency).
using RPF.Presentation;

namespace System.Windows;

/// <summary>Provides the border style, resize mode, taskbar and transparency members of the window that reach the native window.</summary>
public partial class Window
{
    /// <summary>Applies the border style, resize mode and taskbar setting to the native window.</summary>
    private void UpdateNativeChrome()
    {
        if (_host is not IWindowChromeHost host)
        {
            return;
        }

        host.UpdateNativeChrome();
    }

    /// <summary>Rejects a change of AllowsTransparency once the window has a native window, because per-pixel alpha is fixed when it is created.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>The accepted value.</returns>
    /// <exception cref="InvalidOperationException">The window has a native window.</exception>
    private object CoerceAllowsTransparency(object value)
    {
        if (_host is not null)
        {
            throw new InvalidOperationException("Cannot change AllowsTransparency after a Window has been shown or WindowInteropHelper.EnsureHandle has been called.");
        }

        return value;
    }

    /// <summary>Rejects a border style other than None for a window with per-pixel alpha once the window has a native window.</summary>
    /// <param name="style">The requested style.</param>
    /// <returns>The accepted style.</returns>
    private object CoerceWindowStyle(WindowStyle style)
    {
        if (_host is not null)
        {
            VerifyConsistencyWithAllowsTransparency(style);
        }

        return style;
    }

    /// <summary>Rejects a window with per-pixel alpha that has a border.</summary>
    /// <param name="style">The border style.</param>
    /// <exception cref="InvalidOperationException">AllowsTransparency is true and the style is not None.</exception>
    private void VerifyConsistencyWithAllowsTransparency(WindowStyle style)
    {
        if (!AllowsTransparency || style == WindowStyle.None)
        {
            return;
        }

        throw new InvalidOperationException("WindowStyle.None is the only valid value for WindowStyle when AllowsTransparency is true.");
    }
}
