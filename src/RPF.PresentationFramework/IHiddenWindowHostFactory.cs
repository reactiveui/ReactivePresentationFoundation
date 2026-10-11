// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Optionally prepares a native window without making it visible.</summary>
/// <remarks>A returned host owns a live native window and can later be shown through <see cref="IWindowHost.Show"/>.</remarks>
public interface IHiddenWindowHostFactory
{
    /// <summary>Creates a hidden host for a window when this platform supports one.</summary>
    /// <param name="window">The window to host.</param>
    /// <returns>A prepared host, or <see langword="null"/> when hidden preparation is unavailable.</returns>
    IWindowHost? CreateHidden(Window window);
}
