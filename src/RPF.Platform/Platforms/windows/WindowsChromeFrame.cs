// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/WindowChromeWorker.cs (_HandleNCCalcSize, _HandleNCHitTest, _ExtendGlassFrame).
using System.Windows.Shell;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The arithmetic of the frame of a window with a <see cref="WindowChrome"/>: the client rectangle, the glass margins and the hit test codes. Nothing here calls into the system.</summary>
internal static class WindowsChromeFrame
{
    /// <summary>The <c>WM_SETTEXT</c> message.</summary>
    internal const uint SetText = 0x000C;

    /// <summary>The <c>WM_SETICON</c> message.</summary>
    internal const uint SetIcon = 0x0080;

    /// <summary>The <c>WM_NCCALCSIZE</c> message, which asks for the client rectangle of a window.</summary>
    internal const uint NonClientCalcSize = 0x0083;

    /// <summary>The <c>WM_NCHITTEST</c> message, which asks which part of the window is at a point.</summary>
    internal const uint NonClientHitTest = 0x0084;

    /// <summary>The <c>WM_NCACTIVATE</c> message.</summary>
    internal const uint NonClientActivate = 0x0086;

    /// <summary>The <c>WM_DWMCOMPOSITIONCHANGED</c> message.</summary>
    internal const uint CompositionChanged = 0x031E;

    /// <summary>The <c>WM_WINDOWPOSCHANGED</c> message, which tells that the size or position of a window changed.</summary>
    internal const uint WindowPositionChanged = 0x0047;

    /// <summary>The <c>WM_SIZE</c> message.</summary>
    internal const uint SizeChanged = 0x0005;

    /// <summary>The <c>WM_NCRBUTTONUP</c> message.</summary>
    internal const uint NonClientRightButtonUp = 0x00A5;

    /// <summary>The <c>WVR_REDRAW</c> result, which asks for the whole client area to be drawn again.</summary>
    internal const nint RedrawAll = 0x0300;

    /// <summary>The <c>HTCLIENT</c> hit test code.</summary>
    internal const nint HitClient = 1;

    /// <summary>The <c>HTCAPTION</c> hit test code.</summary>
    internal const nint HitCaption = 2;

    /// <summary>The <c>SM_CXSIZEFRAME</c> metric: the width of the sizing border.</summary>
    internal const int MetricSizeFrameWidth = 32;

    /// <summary>The <c>SM_CYSIZEFRAME</c> metric: the height of the sizing border.</summary>
    internal const int MetricSizeFrameHeight = 33;

    /// <summary>The <c>SM_CXPADDEDBORDER</c> metric: the extra width of a sizing border.</summary>
    internal const int MetricPaddedBorder = 92;

    /// <summary>The number of bits in a word of a message parameter.</summary>
    private const int WordBits = 16;

    /// <summary>Tells whether a message is one the frame of a window with a chrome answers itself.</summary>
    /// <param name="message">The message.</param>
    /// <returns>Whether the message is a frame message of the chrome: text, icon, client size, hit test, activation, composition, position, size or a right click on the caption.</returns>
    internal static bool IsFrameMessage(uint message) =>
        message is SetText or SetIcon or NonClientCalcSize or NonClientHitTest or NonClientActivate or CompositionChanged or WindowPositionChanged or SizeChanged or NonClientRightButtonUp;

    /// <summary>Gets the thickness of the sizing border that a flagged edge keeps.</summary>
    /// <param name="frameWidth">The <c>SM_CXSIZEFRAME</c> metric.</param>
    /// <param name="frameHeight">The <c>SM_CYSIZEFRAME</c> metric.</param>
    /// <param name="paddedBorder">The <c>SM_CXPADDEDBORDER</c> metric.</param>
    /// <returns>The border in device pixels, which is how the system sizes the invisible border of a window.</returns>
    internal static DwmMargins Border(int frameWidth, int frameHeight, int paddedBorder) =>
        new(frameWidth + paddedBorder, frameWidth + paddedBorder, frameHeight + paddedBorder, frameHeight + paddedBorder);

    /// <summary>Gets the client rectangle of a window: all of it, except the flagged edges, which keep the sizing border for the system to draw.</summary>
    /// <param name="window">The proposed rectangle of the window.</param>
    /// <param name="edges">The edges that keep the frame.</param>
    /// <param name="border">The thickness of the border.</param>
    /// <returns>The client rectangle.</returns>
    internal static NativeRect ClientRect(NativeRect window, NonClientFrameEdges edges, DwmMargins border)
    {
        var client = window;
        if (Has(edges, NonClientFrameEdges.Top))
        {
            client.Top += border.Top;
        }

        if (Has(edges, NonClientFrameEdges.Left))
        {
            client.Left += border.Left;
        }

        if (Has(edges, NonClientFrameEdges.Bottom))
        {
            client.Bottom -= border.Bottom;
        }

        if (Has(edges, NonClientFrameEdges.Right))
        {
            client.Right -= border.Right;
        }

        return client;
    }

    /// <summary>Gets the width and height that the flagged edges add around the client area.</summary>
    /// <param name="edges">The edges that keep the frame.</param>
    /// <param name="border">The thickness of the border.</param>
    /// <returns>The sum of the flagged borders: horizontal in X, vertical in Y.</returns>
    internal static NativePoint FrameSize(NonClientFrameEdges edges, DwmMargins border) => new()
    {
        X = (Has(edges, NonClientFrameEdges.Left) ? border.Left : 0) + (Has(edges, NonClientFrameEdges.Right) ? border.Right : 0),
        Y = (Has(edges, NonClientFrameEdges.Top) ? border.Top : 0) + (Has(edges, NonClientFrameEdges.Bottom) ? border.Bottom : 0),
    };

    /// <summary>Gets the result of <c>WM_NCCALCSIZE</c>.</summary>
    /// <param name="validRectangles">Whether the parameter says that the message carries the rectangles of the window (a nonzero word parameter).</param>
    /// <returns>Zero for one rectangle, as documented; for the rectangles of a window a request to redraw, because zero keeps the old client area aligned with the new top left corner.</returns>
    internal static nint CalcSizeResult(bool validRectangles) => validRectangles ? RedrawAll : 0;

    /// <summary>Converts the glass frame thickness of a chrome to the margins of the window manager.</summary>
    /// <param name="thickness">The thickness in device-independent units; a negative side asks for glass over the whole window.</param>
    /// <param name="scaleX">The horizontal device pixels per unit.</param>
    /// <param name="scaleY">The vertical device pixels per unit.</param>
    /// <param name="edges">The edges that keep the frame: the system draws the sizing border there, so the glass is that much thinner.</param>
    /// <param name="border">The thickness of the sizing border.</param>
    /// <returns>The margins. Each side is rounded up, to err on the side of pushing the glass in an extra pixel.</returns>
    internal static DwmMargins GlassMargins(Thickness thickness, double scaleX, double scaleY, NonClientFrameEdges edges, DwmMargins border)
    {
        if (thickness.Left < 0 || thickness.Top < 0 || thickness.Right < 0 || thickness.Bottom < 0)
        {
            return DwmMargins.SheetOfGlass;
        }

        return new(
            Side(thickness.Left * scaleX, Has(edges, NonClientFrameEdges.Left) ? border.Left : 0),
            Side(thickness.Right * scaleX, Has(edges, NonClientFrameEdges.Right) ? border.Right : 0),
            Side(thickness.Top * scaleY, Has(edges, NonClientFrameEdges.Top) ? border.Top : 0),
            Side(thickness.Bottom * scaleY, Has(edges, NonClientFrameEdges.Bottom) ? border.Bottom : 0));
    }

    /// <summary>Gets the hit test code of a region of the window.</summary>
    /// <param name="region">The region.</param>
    /// <param name="direction">The direction of the resize when the region is a resize border.</param>
    /// <returns>The <c>HT*</c> code: the client, the caption, or the edge or corner of the resize border.</returns>
    internal static nint HitCode(WindowChromeRegion region, ResizeGripDirection direction) => region switch
    {
        WindowChromeRegion.Caption => HitCaption,
        WindowChromeRegion.ResizeBorder => ResizeHit(direction),
        _ => HitClient,
    };

    /// <summary>Reads the screen point of a mouse message.</summary>
    /// <param name="longParameter">The parameter that holds the x position in its low word and the y position in its high word, both signed.</param>
    /// <returns>The point in screen pixels.</returns>
    internal static (int X, int Y) ScreenPoint(nint longParameter) => ((short)(longParameter & ushort.MaxValue), (short)((longParameter >> WordBits) & ushort.MaxValue));

    /// <summary>Gets the hit test code of an edge or corner.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The <c>HTLEFT</c> to <c>HTBOTTOMRIGHT</c> code, or the client code for no direction.</returns>
    private static nint ResizeHit(ResizeGripDirection direction)
    {
        var code = (nint)WindowsWindow.ToHitTest(direction);
        return code == 0 ? HitClient : code;
    }

    /// <summary>Tells whether an edge is flagged.</summary>
    /// <param name="edges">The flagged edges.</param>
    /// <param name="edge">The edge.</param>
    /// <returns>Whether the edge is in the flags.</returns>
    private static bool Has(NonClientFrameEdges edges, NonClientFrameEdges edge) => (edges & edge) != 0;

    /// <summary>Converts one side of the glass.</summary>
    /// <param name="device">The thickness in device pixels.</param>
    /// <param name="border">The sizing border the system draws on this side, or zero.</param>
    /// <returns>The width rounded up, never below zero.</returns>
    private static int Side(double device, int border) => (int)Math.Ceiling(Math.Max(0, device - border));
}
