// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using RPF.Presentation;

namespace RPF.DesktopMenuValidation;

/// <summary>Creates actual independently owned popup windows with deterministic screen geometry.</summary>
internal sealed class MenuRasterHost : IPresentationHostFactory
{
    /// <summary>Gets the actual created window roots for rasterization.</summary>
    internal List<Window> Windows { get; } = [];

    /// <summary>Gets actual created host lifetimes.</summary>
    internal List<Host> Hosts { get; } = [];

    /// <inheritdoc/>
    public IWindowHost Create(Window window)
    {
        Windows.Add(window);
        var host = new Host();
        Hosts.Add(host);
        return host;
    }

    /// <summary>Provides fixed work-area geometry without native windows or a display server.</summary>
    internal sealed class Host : IPopupWindowHost
    {
        /// <summary>Defines the available deterministic work area width.</summary>
        private const int DesktopWidth = 1280;

        /// <summary>Defines the available deterministic work area height.</summary>
        private const int DesktopHeight = 900;

        /// <inheritdoc/>
        public bool IsOpen { get; private set; } = true;

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public Point ClientOrigin { get; private set; }

        /// <inheritdoc/>
        public Rect WorkArea => new(0, 0, DesktopWidth, DesktopHeight);

        /// <inheritdoc/>
        public void ConfigurePopup(Rect bounds, bool activate) => ClientOrigin = new(bounds.X, bounds.Y);

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Show()
        {
        }
    }
}
