// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Appearance/WindowBackdropManager.cs (RemoveBackground, RestoreBackground).
using System.Windows;

namespace RPF.Platform;

/// <summary>Chooses the colour the frame of the window is cleared to, which is the background colour of the composition target of WPF.</summary>
public sealed partial class PlatformWpfWindow
{
    /// <summary>The colour the next frame is cleared to.</summary>
    private SKColor _clearColor = SKColors.Transparent;

    /// <summary>Whether the frames keep their alpha, so what is behind the window shows where the content is transparent.</summary>
    private bool _seeThrough;

    /// <summary>Chooses the clear colour and the alpha of the frame: transparent where the window shows a backdrop, extended glass or per-pixel alpha, the window colour otherwise.</summary>
    private void UpdateCompositionBackground()
    {
        var through = _window.AllowsTransparency
            || (HasNativeWindow && _backend is INativeWindowBackdropBackend backend && backend.ShowsBehind(_handle));
        _seeThrough = through;
        if (through)
        {
            _clearColor = SKColors.Transparent;
            return;
        }

        var color = SystemColors.WindowColor;
        _clearColor = new(color.R, color.G, color.B, byte.MaxValue);
    }

    /// <summary>Gets the alpha type of the frame bitmap for the current clear colour.</summary>
    /// <returns>Premultiplied alpha when the frames keep their alpha; otherwise opaque.</returns>
    private SKAlphaType FrameAlphaType() => _seeThrough ? SKAlphaType.Premul : SKAlphaType.Opaque;
}
