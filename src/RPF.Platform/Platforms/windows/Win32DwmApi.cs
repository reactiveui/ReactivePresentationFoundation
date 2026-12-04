// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The Win32 implementation of <see cref="IWindowsDwmApi"/>.</summary>
internal sealed unsafe class Win32DwmApi : IWindowsDwmApi
{
    /// <inheritdoc />
    public int BuildNumber => Environment.OSVersion.Version.Build;

    /// <summary>Gets the shared instance.</summary>
    internal static Win32DwmApi Instance { get; } = new();

    /// <inheritdoc />
    public int SetWindowAttribute(nint window, uint attribute, int value) =>
        UnsafeNativeMethods.DwmSetWindowAttribute(window, attribute, &value, sizeof(int));

    /// <inheritdoc />
    public int ExtendFrameIntoClientArea(nint window, DwmMargins margins) =>
        UnsafeNativeMethods.DwmExtendFrameIntoClientArea(window, &margins);
}
