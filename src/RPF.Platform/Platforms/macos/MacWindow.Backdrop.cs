// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using RPF.Presentation;

namespace RPF.Platform.MacOS;

/// <summary>Draws a visual effect behind the content of the window and switches its appearance between light and dark.</summary>
internal sealed partial class MacWindow
{
    /// <summary>The visual effect view behind the content, or null when the window has no backdrop.</summary>
    private NSVisualEffectView? _backdropView;

    /// <summary>Gets a value indicating whether what is behind the window shows through the transparent pixels of its frames: a backdrop or per-pixel alpha.</summary>
    internal bool ShowsBehind => _transparent || _backdropView is not null;

    /// <summary>Draws a backdrop behind the content or removes it: a visual effect view that blends with what is behind the window, below the content view.</summary>
    /// <param name="kind">The backdrop.</param>
    /// <returns>Whether the backdrop was set.</returns>
    internal bool SetBackdrop(WindowBackdropKind kind)
    {
        var plan = MacBackdropPlan.Of(kind);
        if (!plan.Visible)
        {
            RemoveBackdrop();
            return true;
        }

        var content = _window.ContentView;
        var parent = content?.Superview;
        if (content is null || parent is null)
        {
            return false;
        }

        if (_backdropView is null)
        {
            _backdropView = new(content.Frame)
            {
                BlendingMode = NSVisualEffectBlendingMode.BehindWindow,
                State = NSVisualEffectState.Active,
                AutoresizingMask = NSViewResizingMask.WidthSizable | NSViewResizingMask.HeightSizable,
            };
            parent.AddSubview(_backdropView, NSWindowOrderingMode.Below, content);
        }

        _backdropView.Material = (NSVisualEffectMaterial)plan.Material;

        // The frames the window presents keep their alpha, so the effect shows where the content is transparent.
        _window.IsOpaque = false;
        _window.BackgroundColor = NSColor.Clear;
        return true;
    }

    /// <summary>Switches the appearance of the window to dark aqua or to aqua, which gives the title bar and the system controls their dark or light look.</summary>
    /// <remarks>A window starts light even in the dark mode of the system, as on Windows, because the themes other than Fluent draw light content.</remarks>
    /// <param name="useDarkMode">Whether to use the dark mode.</param>
    /// <returns>Whether the appearance was set.</returns>
    internal bool SetImmersiveDarkMode(bool useDarkMode)
    {
        var appearance = NSAppearance.GetAppearance(useDarkMode ? NSAppearance.NameDarkAqua : NSAppearance.NameAqua);
        if (appearance is null)
        {
            return false;
        }

        _window.Appearance = appearance;
        return true;
    }

    /// <summary>Removes the visual effect view and gives the window back the opacity its chrome asks for.</summary>
    private void RemoveBackdrop()
    {
        if (_backdropView is null)
        {
            return;
        }

        _backdropView.RemoveFromSuperview();
        _backdropView.Dispose();
        _backdropView = null;
        _window.IsOpaque = !_transparent;
        _window.BackgroundColor = _transparent ? NSColor.Clear : NSColor.WindowBackground;
    }
}
