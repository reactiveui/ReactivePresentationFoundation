// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks the arithmetic of the frame of a window with a <see cref="WindowChrome"/>: the client rectangle, the glass margins and the hit test codes.</summary>
public sealed class WindowsChromeFrameTests
{
    /// <summary>The width of the sizing border of the checks.</summary>
    private const int BorderWidth = 8;

    /// <summary>The height of the sizing border of the checks.</summary>
    private const int BorderHeight = 6;

    /// <summary>The window width of the checks.</summary>
    private const int WindowWidth = 800;

    /// <summary>The window height of the checks.</summary>
    private const int WindowHeight = 600;

    /// <summary>The left side of the glass thickness of the checks.</summary>
    private const double GlassLeft = 2;

    /// <summary>The top side of the glass thickness of the checks.</summary>
    private const double GlassTop = 3;

    /// <summary>The right side of the glass thickness of the checks.</summary>
    private const double GlassRight = 4;

    /// <summary>The bottom side of the glass thickness of the checks.</summary>
    private const double GlassBottom = 5;

    /// <summary>The device pixels per unit of the checks that round the glass up.</summary>
    private const double FractionalScale = 1.25;

    /// <summary>The device pixels per unit of the checks that need a scale other than 1.</summary>
    private const double DoubleScale = 2;

    /// <summary>The distance of a pointer from the edge of the monitor in the checks of the signed point.</summary>
    private const int NearEdge = 15;

    /// <summary>The width of a monitor left of the primary one.</summary>
    private const int MonitorWidth = 1920;

    /// <summary>The y position of the pointer on a monitor above the primary one.</summary>
    private const int AboveOrigin = -30;

    /// <summary>The bits in a word of a message parameter.</summary>
    private const int WordBits = 16;

    /// <summary>The sizing border of the checks, which has different sides so that a mix-up shows.</summary>
    private static readonly DwmMargins Border = new(BorderWidth, BorderWidth + 1, BorderHeight, BorderHeight + 1);

    /// <summary>The messages that the frame of a chrome answers.</summary>
    private static readonly uint[] FrameMessages =
    [
        WindowsChromeFrame.SetText,
        WindowsChromeFrame.SetIcon,
        WindowsChromeFrame.NonClientCalcSize,
        WindowsChromeFrame.NonClientHitTest,
        WindowsChromeFrame.NonClientActivate,
        WindowsChromeFrame.CompositionChanged,
        WindowsChromeFrame.WindowPositionChanged,
    ];

    /// <summary>A window without flagged edges is all client area.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowWithoutFlaggedEdgesIsAllClient()
    {
        var window = WindowRect();

        await Assert.That(WindowsChromeFrame.ClientRect(window, NonClientFrameEdges.None, Border)).IsEqualTo(window);
    }

    /// <summary>Each flagged edge keeps the border of its side and no other side changes.</summary>
    /// <param name="edge">The flagged edge.</param>
    /// <param name="left">The expected left edge.</param>
    /// <param name="top">The expected top edge.</param>
    /// <param name="right">The expected right edge.</param>
    /// <param name="bottom">The expected bottom edge.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(NonClientFrameEdges.Left, BorderWidth, 0, WindowWidth, WindowHeight)]
    [Arguments(NonClientFrameEdges.Top, 0, BorderHeight, WindowWidth, WindowHeight)]
    [Arguments(NonClientFrameEdges.Right, 0, 0, WindowWidth - BorderWidth - 1, WindowHeight)]
    [Arguments(NonClientFrameEdges.Bottom, 0, 0, WindowWidth, WindowHeight - BorderHeight - 1)]
    public async Task FlaggedEdgeKeepsItsBorder(NonClientFrameEdges edge, int left, int top, int right, int bottom)
    {
        var client = WindowsChromeFrame.ClientRect(WindowRect(), edge, Border);

        using (Assert.Multiple())
        {
            await Assert.That(client.Left).IsEqualTo(left);
            await Assert.That(client.Top).IsEqualTo(top);
            await Assert.That(client.Right).IsEqualTo(right);
            await Assert.That(client.Bottom).IsEqualTo(bottom);
        }
    }

    /// <summary>The frame that the flagged edges add is the sum of their borders.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameSizeSumsTheFlaggedBorders()
    {
        var none = WindowsChromeFrame.FrameSize(NonClientFrameEdges.None, Border);
        var some = WindowsChromeFrame.FrameSize(NonClientFrameEdges.Left | NonClientFrameEdges.Right | NonClientFrameEdges.Top, Border);

        using (Assert.Multiple())
        {
            await Assert.That(none.X).IsEqualTo(0);
            await Assert.That(none.Y).IsEqualTo(0);
            await Assert.That(some.X).IsEqualTo(BorderWidth + BorderWidth + 1);
            await Assert.That(some.Y).IsEqualTo(BorderHeight);
        }
    }

    /// <summary>The sizing border adds the padded border to the frame of each direction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BorderAddsThePaddedBorder()
    {
        var border = WindowsChromeFrame.Border(WindowWidth, WindowHeight, BorderWidth);

        using (Assert.Multiple())
        {
            await Assert.That(border.Left).IsEqualTo(WindowWidth + BorderWidth);
            await Assert.That(border.Right).IsEqualTo(WindowWidth + BorderWidth);
            await Assert.That(border.Top).IsEqualTo(WindowHeight + BorderWidth);
            await Assert.That(border.Bottom).IsEqualTo(WindowHeight + BorderWidth);
        }
    }

    /// <summary>A message that carries the rectangles asks to draw the client area again, any other answers zero.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CalcSizeAsksForARedrawOnlyWithRectangles()
    {
        await Assert.That(WindowsChromeFrame.CalcSizeResult(true)).IsEqualTo(WindowsChromeFrame.RedrawAll);
        await Assert.That(WindowsChromeFrame.CalcSizeResult(false)).IsEqualTo(0);
    }

    /// <summary>The glass thickness is converted to device pixels and rounded up on each side.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GlassThicknessIsRoundedUpInDevicePixels()
    {
        Thickness glass = new(GlassLeft, GlassTop, GlassRight, GlassBottom);

        var margins = WindowsChromeFrame.GlassMargins(glass, FractionalScale, FractionalScale, NonClientFrameEdges.None, Border);

        using (Assert.Multiple())
        {
            await Assert.That(margins.Left).IsEqualTo((int)Math.Ceiling(GlassLeft * FractionalScale));
            await Assert.That(margins.Top).IsEqualTo((int)Math.Ceiling(GlassTop * FractionalScale));
            await Assert.That(margins.Right).IsEqualTo((int)Math.Ceiling(GlassRight * FractionalScale));
            await Assert.That(margins.Bottom).IsEqualTo((int)Math.Ceiling(GlassBottom * FractionalScale));
        }
    }

    /// <summary>A negative thickness extends the glass over the whole window, whatever the edges and the scale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NegativeThicknessIsASheetOfGlass()
    {
        var margins = WindowsChromeFrame.GlassMargins(WindowChrome.GlassFrameCompleteThickness, DoubleScale, DoubleScale, NonClientFrameEdges.Top, Border);

        using (Assert.Multiple())
        {
            await Assert.That(margins).IsEqualTo(DwmMargins.SheetOfGlass);
            await Assert.That(margins.Left).IsEqualTo(DwmMargins.Sheet);
            await Assert.That(margins.Right).IsEqualTo(DwmMargins.Sheet);
            await Assert.That(margins.Top).IsEqualTo(DwmMargins.Sheet);
            await Assert.That(margins.Bottom).IsEqualTo(DwmMargins.Sheet);
        }
    }

    /// <summary>A flagged edge keeps the border of the system, so the glass there is that much thinner but never negative.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlaggedEdgeThinsTheGlass()
    {
        const double thin = 3;
        const double wide = 20;
        Thickness glass = new(thin, thin, wide, thin);

        var margins = WindowsChromeFrame.GlassMargins(glass, 1, 1, NonClientFrameEdges.Left | NonClientFrameEdges.Top | NonClientFrameEdges.Right, Border);

        using (Assert.Multiple())
        {
            await Assert.That(margins.Left).IsEqualTo(0);
            await Assert.That(margins.Top).IsEqualTo(0);
            await Assert.That(margins.Right).IsEqualTo((int)wide - BorderWidth - 1);
            await Assert.That(margins.Bottom).IsEqualTo((int)thin);
        }
    }

    /// <summary>The region and the direction become the hit test code the system expects.</summary>
    /// <param name="region">The region.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="expected">The code.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(WindowChromeRegion.Client, ResizeGripDirection.None, 1)]
    [Arguments(WindowChromeRegion.Caption, ResizeGripDirection.None, 2)]
    [Arguments(WindowChromeRegion.ResizeBorder, ResizeGripDirection.Left, 10)]
    [Arguments(WindowChromeRegion.ResizeBorder, ResizeGripDirection.Right, 11)]
    [Arguments(WindowChromeRegion.ResizeBorder, ResizeGripDirection.Top, 12)]
    [Arguments(WindowChromeRegion.ResizeBorder, ResizeGripDirection.TopLeft, 13)]
    [Arguments(WindowChromeRegion.ResizeBorder, ResizeGripDirection.TopRight, 14)]
    [Arguments(WindowChromeRegion.ResizeBorder, ResizeGripDirection.Bottom, 15)]
    [Arguments(WindowChromeRegion.ResizeBorder, ResizeGripDirection.BottomLeft, 16)]
    [Arguments(WindowChromeRegion.ResizeBorder, ResizeGripDirection.BottomRight, 17)]
    [Arguments(WindowChromeRegion.ResizeBorder, ResizeGripDirection.None, 1)]
    public async Task RegionBecomesAHitTestCode(WindowChromeRegion region, ResizeGripDirection direction, int expected) =>
        await Assert.That(WindowsChromeFrame.HitCode(region, direction)).IsEqualTo((nint)expected);

    /// <summary>The screen point of a mouse message is read with its sign, which a monitor left of or above the primary one has.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScreenPointKeepsTheSign()
    {
        const int x = NearEdge - MonitorWidth;
        const int y = AboveOrigin;
        var packed = (nint)(((y & ushort.MaxValue) << WordBits) | (x & ushort.MaxValue));

        var point = WindowsChromeFrame.ScreenPoint(packed);

        using (Assert.Multiple())
        {
            await Assert.That(point.X).IsEqualTo(x);
            await Assert.That(point.Y).IsEqualTo(y);
        }
    }

    /// <summary>The messages of the frame are the ones the chrome answers and no others.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyFrameMessagesAreAnswered()
    {
        foreach (var message in FrameMessages)
        {
            await Assert.That(WindowsChromeFrame.IsFrameMessage(message)).IsTrue();
        }

        // The size message is answered since the system menu items follow the window state.
        await Assert.That(WindowsChromeFrame.IsFrameMessage(Win32.WmSize)).IsTrue();
        await Assert.That(WindowsChromeFrame.IsFrameMessage(Win32.WmKeyDown)).IsFalse();
    }

    /// <summary>A chrome becomes the frame values of the host and no chrome is the standard frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChromeBecomesFrameValues()
    {
        Thickness glass = new(GlassLeft, GlassTop, GlassRight, GlassBottom);
        WindowChrome chrome = new() { GlassFrameThickness = glass, NonClientFrameEdges = NonClientFrameEdges.Bottom, UseAeroCaptionButtons = false };
        NoHits tester = new();

        var frame = NativeWindowFrame.Of(chrome, tester);
        var standard = NativeWindowFrame.Of(null, tester);

        using (Assert.Multiple())
        {
            await Assert.That(frame).IsNotNull();
            await Assert.That(frame!.HitTester).IsSameReferenceAs(tester);
            await Assert.That(frame.GlassFrameThickness).IsEqualTo(glass);
            await Assert.That(frame.NonClientFrameEdges).IsEqualTo(NonClientFrameEdges.Bottom);
            await Assert.That(frame.UseAeroCaptionButtons).IsFalse();
            await Assert.That(standard).IsNull();
        }
    }

    /// <summary>Gets the window rectangle of the checks.</summary>
    /// <returns>A rectangle at the origin.</returns>
    private static NativeRect WindowRect() => new() { Right = WindowWidth, Bottom = WindowHeight };

    /// <summary>A hit tester that answers nothing, for the checks that only read the values of the frame.</summary>
    private sealed class NoHits : INativeChromeHitTester
    {
        /// <inheritdoc/>
        public bool ElementDecides(Point position) => false;

        /// <inheritdoc/>
        public WindowChromeRegion HitTest(Point position, out ResizeGripDirection direction)
        {
            direction = ResizeGripDirection.None;
            return WindowChromeRegion.Client;
        }
    }
}
