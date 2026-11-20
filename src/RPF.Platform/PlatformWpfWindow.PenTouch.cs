// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Presentation.Input;

namespace RPF.Platform;

/// <summary>Routes the pen and touch packets of the native window to the stylus and touch pipeline.</summary>
public sealed partial class PlatformWpfWindow
{
    /// <summary>Stores the pipeline that turns pen and touch packets into stylus and touch events, which exists once the window received one.</summary>
    private HostPointerProcessor? _penTouch;

    /// <summary>Routes a pen or touch packet through the stylus and touch pipeline, which promotes unhandled input to the mouse.</summary>
    /// <param name="pointer">The packet.</param>
    private void DispatchPenTouch(NativePointerEvent pointer)
    {
        if (!CanPump || !PenTouchMapping.TryCreateReport(pointer, _scale, Environment.TickCount, out var report))
        {
            return;
        }

        (_penTouch ??= new(_window, new PenTouchPromotion(this))).Process(report);
    }

    /// <summary>Hands the mouse input that the stylus and touch pipeline promotes to the mouse path of the window.</summary>
    /// <param name="window">The window.</param>
    private sealed class PenTouchPromotion(PlatformWpfWindow window) : IHostPointerPromotion
    {
        /// <inheritdoc />
        public void MouseMove(Point position) => window.DispatchPointerMove(position);

        /// <inheritdoc />
        public void MouseDown(Point position, MouseButton button)
        {
            // The window routes only the primary button of a pointer; a secondary button press is not routed, as the secondary button of a mouse is not.
            if (button != MouseButton.Left)
            {
                return;
            }

            window.DispatchPointerPress(position);
        }

        /// <inheritdoc />
        public void MouseUp(Point position, MouseButton button)
        {
            if (button != MouseButton.Left)
            {
                return;
            }

            window.DispatchPointerRelease(position);
        }

        /// <inheritdoc />
        public void MouseCancel() => window._input.PointerCanceled();

        /// <inheritdoc />
        public void MouseLeave() => window.DispatchPointerExit();
    }
}
