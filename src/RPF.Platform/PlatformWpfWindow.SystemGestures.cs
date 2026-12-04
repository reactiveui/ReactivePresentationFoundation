// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Platform;

/// <summary>Answers the system gesture queries of the native window from the inherited stylus properties of the element under the position.</summary>
public sealed partial class PlatformWpfWindow
{
    /// <summary>Gives the native window the source that answers its system gesture queries, when the backend asks such queries.</summary>
    private void SynchronizeSystemGestureSource()
    {
        if (_handle == 0 || _backend is not INativeSystemGestureBackend backend)
        {
            return;
        }

        _ = backend.SetSystemGestureStatusSource(_handle, new SystemGestureSource(_window));
    }

    /// <summary>Reads the stylus feature properties of the element under a position of the window.</summary>
    /// <param name="window">The window whose elements are queried.</param>
    private sealed class SystemGestureSource(Window window) : INativeSystemGestureStatusSource
    {
        /// <inheritdoc />
        public NativeSystemGestureOptions Query(Point position)
        {
            if (window.InputHitTest(position) is not DependencyObject element)
            {
                return NativeSystemGestureOptions.All;
            }

            var options = NativeSystemGestureOptions.None;
            if (Stylus.GetIsPressAndHoldEnabled(element))
            {
                options |= NativeSystemGestureOptions.PressAndHold;
            }

            if (Stylus.GetIsFlicksEnabled(element))
            {
                options |= NativeSystemGestureOptions.Flicks;
            }

            if (Stylus.GetIsTapFeedbackEnabled(element))
            {
                options |= NativeSystemGestureOptions.TapFeedback;
            }

            if (Stylus.GetIsTouchFeedbackEnabled(element))
            {
                options |= NativeSystemGestureOptions.TouchFeedback;
            }

            return options;
        }
    }
}
