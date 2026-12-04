// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows;

/// <summary>Gives a window the source that answers the system gesture queries of Windows.</summary>
internal sealed partial class WindowsNativeWindowBackend : INativeSystemGestureBackend
{
    /// <inheritdoc />
    public int SetSystemGestureStatusSource(ulong handle, INativeSystemGestureStatusSource? source)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return InvalidHandle;
        }

        window.SystemGestureSource = source;
        return 0;
    }
}
