// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d (WindowsBase SplashScreen.cs).
using System.Reflection;

namespace System.Windows;

/// <summary>Connects splash screens to the platform window backend, which sits above WindowsBase.</summary>
/// <remarks>
/// Platform backends register <see cref="Presenter"/> so that <see cref="SplashScreen"/> can show its image. The public
/// <see cref="SplashScreen"/> type exposes no finalizer, so a surface releases its native resources when it is disposed
/// and also from its own finalizer.
/// </remarks>
internal static class SplashScreenPresentation
{
    /// <summary>Shows encoded splash screen images in layered windows.</summary>
    internal interface IPresenter
    {
        /// <summary>Decodes the image and shows it centred on the primary display.</summary>
        /// <param name="encodedImage">The encoded image bytes, whose first frame is shown.</param>
        /// <param name="resourceAssembly">The assembly that supplied the image.</param>
        /// <param name="topMost">Whether the window stays above other windows.</param>
        /// <returns>The presented window, which the caller disposes to close it, or null when no window was created. Null is reported as a presentation failure.</returns>
        ISurface? Present(ReadOnlySpan<byte> encodedImage, Assembly resourceAssembly, bool topMost);
    }

    /// <summary>A splash screen window that a presenter has shown.</summary>
    internal interface ISurface : IDisposable
    {
        /// <summary>Makes the window active so that a fade is visible.</summary>
        /// <returns>True when a previous active window existed, or false when the application is not in the foreground.</returns>
        bool TryActivate();

        /// <summary>Sets the constant opacity of the layered window.</summary>
        /// <param name="alpha">The opacity, where 255 is fully opaque.</param>
        void SetOpacity(byte alpha);
    }

    /// <summary>Gets or sets the presenter, or null when the platform does not provide one.</summary>
    internal static IPresenter? Presenter { get; set; }
}
