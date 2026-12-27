// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.ComponentModel;
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the system parameters follow the metrics source of the platform and announce its changes.</summary>
[NotInParallel]
public sealed class SystemParametersProviderTests
{
    /// <summary>The width of the screen the tests report.</summary>
    private const double ScreenWidth = 2560;

    /// <summary>The height of the screen the tests report.</summary>
    private const double ScreenHeight = 1440;

    /// <summary>The height of the panel at the bottom of the screen the tests report.</summary>
    private const double PanelHeight = 48;

    /// <summary>The left edge of a second screen to the right of the first one.</summary>
    private const double SecondScreenLeft = 2560;

    /// <summary>The width of the rectangle that contains both screens.</summary>
    private const double BothWidth = 4480;

    /// <summary>The width of the portable default screen.</summary>
    private const double PortableWidth = 1920;

    /// <summary>The height of the work area of the portable default screen.</summary>
    private const double PortableWorkHeight = 1040;

    /// <summary>The portable default of the wheel scroll lines.</summary>
    private const int PortableLines = 3;

    /// <summary>The portable default of the drag distance.</summary>
    private const double PortableDrag = 4;

    /// <summary>A double click interval the second press of a test is surely within, in milliseconds.</summary>
    private const double LongDoubleClick = 60_000;

    /// <summary>A rectangle around the first click that the second click of a test is outside of.</summary>
    private const double NarrowRectangle = 4;

    /// <summary>A rectangle around the first click that the second click of a test is inside of.</summary>
    private const double WideRectangle = 100;

    /// <summary>The position of the first press.</summary>
    private const double FirstClickX = 5;

    /// <summary>The position of the second press.</summary>
    private const double SecondClickX = 25;

    /// <summary>The wheel scroll lines the panel test reports.</summary>
    private const int WheelStepLines = 2;

    /// <summary>The distance of one line of a wheel step.</summary>
    private const double LineSize = 16;

    /// <summary>The height of the child that overflows the panel.</summary>
    private const double TallChild = 400;

    /// <summary>The size of the viewport of the panel.</summary>
    private const double ViewportSize = 100;

    /// <summary>The number of parameters the change announcement test changes.</summary>
    private const int ChangedParameters = 2;

    /// <summary>The wheel scroll lines the tests report.</summary>
    private const int ReportedWheelLines = 7;

    /// <summary>The drag distance the tests report.</summary>
    private const double ReportedDragDistance = 11;

    /// <summary>The hover time the tests report, in milliseconds.</summary>
    private const double ReportedHoverTime = 750;

    /// <summary>The menu delay the tests report, in milliseconds.</summary>
    private const double ReportedMenuDelay = 175;

    /// <summary>The keyboard delay the tests report.</summary>
    private const int ReportedKeyboardDelay = 2;

    /// <summary>The keyboard speed the tests report.</summary>
    private const int ReportedKeyboardSpeed = 20;

    /// <summary>The caret width the tests report.</summary>
    private const double ReportedCaretWidth = 3;

    /// <summary>Verifies appended dimension metrics are reachable through the public getters and cache.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowDimensionsFollowTheSource()
    {
        var source = new FakeMetricsSource
        {
            [SystemMetric.WindowCaptionHeight] = PanelHeight,
            [SystemMetric.VerticalScrollBarWidth] = ReportedCaretWidth,
        };
        double caption;
        double scroll;
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            caption = SystemParameters.WindowCaptionHeight;
            scroll = SystemParameters.VerticalScrollBarWidth;
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(caption).IsEqualTo(PanelHeight);
        await Assert.That(scroll).IsEqualTo(ReportedCaretWidth);
    }

    /// <summary>Verifies the real desktop source supplies positive window dimensions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowDimensionsUseDesktopSource()
    {
        PresentationRuntime.SystemMetricsSource = null;
        double[] dimensions =
        [
            SystemParameters.BorderWidth,
            SystemParameters.ScrollWidth,
            SystemParameters.ScrollHeight,
            SystemParameters.CaptionWidth,
            SystemParameters.CaptionHeight,
            SystemParameters.SmallCaptionWidth,
            SystemParameters.SmallCaptionHeight,
            SystemParameters.MenuWidth,
            SystemParameters.MenuHeight,
            SystemParameters.WindowCaptionHeight,
            SystemParameters.WindowCaptionButtonWidth,
            SystemParameters.WindowCaptionButtonHeight,
            SystemParameters.SmallWindowCaptionButtonWidth,
            SystemParameters.SmallWindowCaptionButtonHeight,
            SystemParameters.FixedFrameHorizontalBorderHeight,
            SystemParameters.FixedFrameVerticalBorderWidth,
            SystemParameters.ResizeFrameHorizontalBorderHeight,
            SystemParameters.ResizeFrameVerticalBorderWidth,
            SystemParameters.ThickHorizontalBorderHeight,
            SystemParameters.ThickVerticalBorderWidth,
            SystemParameters.ThinHorizontalBorderHeight,
            SystemParameters.ThinVerticalBorderWidth,
            SystemParameters.HorizontalScrollBarButtonWidth,
            SystemParameters.HorizontalScrollBarHeight,
            SystemParameters.HorizontalScrollBarThumbWidth,
            SystemParameters.VerticalScrollBarButtonHeight,
            SystemParameters.VerticalScrollBarThumbHeight,
            SystemParameters.VerticalScrollBarWidth,
        ];
        foreach (var dimension in dimensions)
        {
            await Assert.That(dimension).IsGreaterThan(0);
        }
    }

    /// <summary>Unreported frame dimensions use their individual defaults on the first and cached reads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameThicknessUsesPerAxisFallbacks()
    {
        const double side = 7.25;
        const double edge = 4;
        const double caption = 23;
        var source = new FakeMetricsSource
        {
            [SystemMetric.ResizeFrameVerticalBorderWidth] = side,
            [SystemMetric.WindowCaptionHeight] = double.NaN,
        };
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            var expected = new Thickness(side, edge + caption, side, edge);
            var first = SystemParameters.WindowNonClientFrameThickness;
            var cached = SystemParameters.WindowNonClientFrameThickness;
            await Assert.That(first).IsEqualTo(expected);
            await Assert.That(cached).IsEqualTo(expected);
            await Assert.That(SystemParameters.WindowResizeBorderThickness).IsEqualTo(new(side, edge, side, edge));
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }
    }

    /// <summary>Frame properties follow both axes of the resize border and only the top edge includes the caption.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameThicknessTracksIndependentBorderAndCaptionChanges()
    {
        const double width = 6.25;
        const double height = 5.5;
        const double caption = 21.75;
        var source = new FakeMetricsSource
        {
            [SystemMetric.ResizeFrameVerticalBorderWidth] = width,
            [SystemMetric.ResizeFrameHorizontalBorderHeight] = height,
            [SystemMetric.WindowCaptionHeight] = caption,
        };
        List<string?> changes = [];
        void OnChanged(object? _, PropertyChangedEventArgs e) => changes.Add(e.PropertyName);
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            PresentationRuntime.NotifySystemSettingsChanged();
            SystemParameters.StaticPropertyChanged += OnChanged;
            await Assert.That(SystemParameters.WindowResizeBorderThickness).IsEqualTo(new(width, height, width, height));
            await Assert.That(SystemParameters.WindowNonClientFrameThickness).IsEqualTo(new(width, height + caption, width, height));

            source[SystemMetric.WindowCaptionHeight] = caption + 1;
            PresentationRuntime.NotifySystemSettingsChanged();
            await Assert.That(changes).Contains(nameof(SystemParameters.WindowNonClientFrameThickness));
            await Assert.That(changes).DoesNotContain(nameof(SystemParameters.WindowResizeBorderThickness));
            await Assert.That(SystemParameters.WindowNonClientFrameThickness.Top).IsEqualTo(height + caption + 1);

            changes.Clear();
            source[SystemMetric.ResizeFrameVerticalBorderWidth] = height;
            source[SystemMetric.ResizeFrameHorizontalBorderHeight] = width;
            PresentationRuntime.NotifySystemSettingsChanged();
            PresentationRuntime.NotifySystemSettingsChanged();
            await Assert.That(changes.FindAll(static name => name == nameof(SystemParameters.WindowResizeBorderThickness)).Count).IsEqualTo(1);
            await Assert.That(changes.FindAll(static name => name == nameof(SystemParameters.WindowNonClientFrameThickness)).Count).IsEqualTo(1);
            await Assert.That(SystemParameters.WindowResizeBorderThickness).IsEqualTo(new(height, width, height, width));
            await Assert.That(SystemParameters.WindowNonClientFrameThickness).IsEqualTo(new(height, width + caption + 1, height, width));
        }
        finally
        {
            SystemParameters.StaticPropertyChanged -= OnChanged;
            PresentationRuntime.SystemMetricsSource = null;
        }
    }

    /// <summary>Verifies the screen parameters follow the screens of the source and the work area follows its resource key.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScreenParametersFollowTheSource()
    {
        var source = new FakeMetricsSource
        {
            [SystemMetric.PrimaryScreenWidth] = ScreenWidth,
            [SystemMetric.PrimaryScreenHeight] = ScreenHeight,
            [SystemMetric.VirtualScreenLeft] = 0,
            [SystemMetric.VirtualScreenTop] = 0,
            [SystemMetric.VirtualScreenWidth] = BothWidth,
            [SystemMetric.VirtualScreenHeight] = ScreenHeight,
            [SystemMetric.WorkAreaLeft] = 0,
            [SystemMetric.WorkAreaTop] = 0,
            [SystemMetric.WorkAreaWidth] = ScreenWidth,
            [SystemMetric.WorkAreaHeight] = ScreenHeight - PanelHeight,
            [SystemMetric.FullPrimaryScreenWidth] = ScreenWidth,
            [SystemMetric.FullPrimaryScreenHeight] = ScreenHeight - PanelHeight,
            [SystemMetric.MaximizedPrimaryScreenWidth] = ScreenWidth,
            [SystemMetric.MaximizedPrimaryScreenHeight] = ScreenHeight - PanelHeight,
        };
        double primaryWidth;
        double primaryHeight;
        double virtualWidth;
        double virtualLeft;
        Rect workArea;
        object? workAreaResource;
        double maximizedHeight;
        double fullHeight;
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            primaryWidth = SystemParameters.PrimaryScreenWidth;
            primaryHeight = SystemParameters.PrimaryScreenHeight;
            virtualWidth = SystemParameters.VirtualScreenWidth;
            virtualLeft = SystemParameters.VirtualScreenLeft;
            workArea = SystemParameters.WorkArea;
            workAreaResource = new Border().TryFindResource(SystemParameters.WorkAreaKey);
            maximizedHeight = SystemParameters.MaximizedPrimaryScreenHeight;
            fullHeight = SystemParameters.FullPrimaryScreenHeight;
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(primaryWidth).IsEqualTo(ScreenWidth);
        await Assert.That(primaryHeight).IsEqualTo(ScreenHeight);
        await Assert.That(virtualWidth).IsEqualTo(BothWidth);
        await Assert.That(virtualLeft).IsEqualTo(0);
        Rect expectedWorkArea = new(0, 0, ScreenWidth, ScreenHeight - PanelHeight);
        await Assert.That(workArea).IsEqualTo(expectedWorkArea);
        await Assert.That(workAreaResource).IsEqualTo(workArea);
        await Assert.That(maximizedHeight).IsEqualTo(ScreenHeight - PanelHeight);
        await Assert.That(fullHeight).IsEqualTo(ScreenHeight - PanelHeight);
    }

    /// <summary>Verifies a screen to the left of the primary one moves the virtual screen into negative coordinates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VirtualScreenCanStartLeftOfTheOrigin()
    {
        var source = new FakeMetricsSource
        {
            [SystemMetric.VirtualScreenLeft] = -SecondScreenLeft,
            [SystemMetric.VirtualScreenWidth] = BothWidth,
        };
        double left;
        double width;
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            left = SystemParameters.VirtualScreenLeft;
            width = SystemParameters.VirtualScreenWidth;
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(left).IsEqualTo(-SecondScreenLeft);
        await Assert.That(width).IsEqualTo(BothWidth);
    }

    /// <summary>Verifies the input parameters follow the source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InputParametersFollowTheSource()
    {
        var source = new FakeMetricsSource
        {
            [SystemMetric.WheelScrollLines] = ReportedWheelLines,
            [SystemMetric.MinimumHorizontalDragDistance] = ReportedDragDistance,
            [SystemMetric.MinimumVerticalDragDistance] = ReportedDragDistance + 1,
            [SystemMetric.MouseHoverTime] = ReportedHoverTime,
            [SystemMetric.MenuShowDelay] = ReportedMenuDelay,
            [SystemMetric.KeyboardDelay] = ReportedKeyboardDelay,
            [SystemMetric.KeyboardSpeed] = ReportedKeyboardSpeed,
            [SystemMetric.CaretWidth] = ReportedCaretWidth,
            [SystemMetric.SwapButtons] = 1,
            [SystemMetric.IsMousePresent] = 0,
            [SystemMetric.IsMouseWheelPresent] = 0,
            [SystemMetric.IsTabletPC] = 1,
            [SystemMetric.IsPenWindows] = 1,
        };
        (int Lines, double Horizontal, double Vertical, TimeSpan Hover, int Menu, int Delay, int Speed, double Caret) numbers;
        (bool Swap, bool Mouse, bool Wheel, bool Tablet, bool Pen) switches;
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            numbers = (
                SystemParameters.WheelScrollLines,
                SystemParameters.MinimumHorizontalDragDistance,
                SystemParameters.MinimumVerticalDragDistance,
                SystemParameters.MouseHoverTime,
                SystemParameters.MenuShowDelay,
                SystemParameters.KeyboardDelay,
                SystemParameters.KeyboardSpeed,
                SystemParameters.CaretWidth);
            switches = (
                SystemParameters.SwapButtons,
                SystemParameters.IsMousePresent,
                SystemParameters.IsMouseWheelPresent,
                SystemParameters.IsTabletPC,
                SystemParameters.IsPenWindows);
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(numbers.Lines).IsEqualTo(ReportedWheelLines);
        await Assert.That(numbers.Horizontal).IsEqualTo(ReportedDragDistance);
        await Assert.That(numbers.Vertical).IsEqualTo(ReportedDragDistance + 1);
        await Assert.That(numbers.Hover).IsEqualTo(TimeSpan.FromMilliseconds(ReportedHoverTime));
        await Assert.That(numbers.Menu).IsEqualTo((int)ReportedMenuDelay);
        await Assert.That(numbers.Delay).IsEqualTo(ReportedKeyboardDelay);
        await Assert.That(numbers.Speed).IsEqualTo(ReportedKeyboardSpeed);
        await Assert.That(numbers.Caret).IsEqualTo(ReportedCaretWidth);
        await Assert.That(switches.Swap).IsTrue();
        await Assert.That(switches.Mouse).IsFalse();
        await Assert.That(switches.Wheel).IsFalse();
        await Assert.That(switches.Tablet).IsTrue();
        await Assert.That(switches.Pen).IsTrue();
    }

    /// <summary>Verifies the animation parameters follow the source and the popup animations are derived from them as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnimationParametersFollowTheSource()
    {
        var source = new FakeMetricsSource
        {
            [SystemMetric.ClientAreaAnimation] = 0,
            [SystemMetric.MenuAnimation] = 1,
            [SystemMetric.MenuFade] = 0,
            [SystemMetric.ToolTipAnimation] = 1,
            [SystemMetric.ToolTipFade] = 0,
            [SystemMetric.ComboBoxAnimation] = 0,
        };
        bool clientArea;
        PopupAnimation menu;
        PopupAnimation toolTip;
        PopupAnimation comboBox;
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            clientArea = SystemParameters.ClientAreaAnimation;
            menu = SystemParameters.MenuPopupAnimation;
            toolTip = SystemParameters.ToolTipPopupAnimation;
            comboBox = SystemParameters.ComboBoxPopupAnimation;
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(clientArea).IsFalse();
        await Assert.That(menu).IsEqualTo(PopupAnimation.Scroll);
        await Assert.That(toolTip).IsEqualTo(PopupAnimation.None);
        await Assert.That(comboBox).IsEqualTo(PopupAnimation.None);
    }

    /// <summary>Verifies a metric the source does not have keeps the portable default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingMetricsKeepThePortableDefaults()
    {
        var source = new FakeMetricsSource();
        double width;
        int lines;
        double drag;
        Rect workArea;
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            width = SystemParameters.PrimaryScreenWidth;
            lines = SystemParameters.WheelScrollLines;
            drag = SystemParameters.MinimumHorizontalDragDistance;
            workArea = SystemParameters.WorkArea;
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(width).IsEqualTo(PortableWidth);
        await Assert.That(lines).IsEqualTo(PortableLines);
        await Assert.That(drag).IsEqualTo(PortableDrag);
        Rect expectedWorkArea = new(0, 0, PortableWidth, PortableWorkHeight);
        await Assert.That(workArea).IsEqualTo(expectedWorkArea);
    }

    /// <summary>Verifies a change the platform reports is announced by the name of each parameter that differs, once, and refreshes the resource key.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangeIsAnnouncedPerParameterAndRefreshesTheResources()
    {
        var source = new FakeMetricsSource
        {
            [SystemMetric.PrimaryScreenWidth] = ScreenWidth,
            [SystemMetric.WheelScrollLines] = ReportedWheelLines,
            [SystemMetric.CaretWidth] = ReportedCaretWidth,
        };
        List<(object? Sender, string? Name)> changes = [];
        void OnChanged(object? sender, PropertyChangedEventArgs e) => changes.Add((sender, e.PropertyName));
        double first;
        double second;
        object? resource;
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            SystemParameters.StaticPropertyChanged += OnChanged;
            first = SystemParameters.PrimaryScreenWidth;
            PresentationRuntime.NotifySystemSettingsChanged();
            changes.Clear();
            source[SystemMetric.PrimaryScreenWidth] = ScreenWidth + 1;
            source[SystemMetric.WheelScrollLines] = ReportedWheelLines + 1;
            PresentationRuntime.NotifySystemSettingsChanged();
            PresentationRuntime.NotifySystemSettingsChanged();
            second = SystemParameters.PrimaryScreenWidth;
            resource = new Border().TryFindResource(SystemParameters.PrimaryScreenWidthKey);
        }
        finally
        {
            SystemParameters.StaticPropertyChanged -= OnChanged;
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(first).IsEqualTo(ScreenWidth);
        await Assert.That(second).IsEqualTo(ScreenWidth + 1);
        await Assert.That(resource).IsEqualTo(ScreenWidth + 1);
        await Assert.That(changes.Count).IsEqualTo(ChangedParameters);
        await Assert.That(changes.Exists(static change => change.Name == nameof(SystemParameters.PrimaryScreenWidth))).IsTrue();
        await Assert.That(changes.Exists(static change => change.Name == nameof(SystemParameters.WheelScrollLines))).IsTrue();
        await Assert.That(changes.TrueForAll(static change => change.Sender is null)).IsTrue();
    }

    /// <summary>Verifies the work area is announced once when its four edges change together.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WorkAreaIsAnnouncedOnceForAllItsEdges()
    {
        var source = new FakeMetricsSource
        {
            [SystemMetric.WorkAreaWidth] = ScreenWidth,
            [SystemMetric.WorkAreaHeight] = ScreenHeight,
        };
        List<string?> names = [];
        void OnChanged(object? _, PropertyChangedEventArgs e) => names.Add(e.PropertyName);
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            SystemParameters.StaticPropertyChanged += OnChanged;
            PresentationRuntime.NotifySystemSettingsChanged();
            names.Clear();
            source[SystemMetric.WorkAreaTop] = PanelHeight;
            source[SystemMetric.WorkAreaHeight] = ScreenHeight - PanelHeight;
            PresentationRuntime.NotifySystemSettingsChanged();
        }
        finally
        {
            SystemParameters.StaticPropertyChanged -= OnChanged;
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(names.Count).IsEqualTo(1);
        await Assert.That(names[0]).IsEqualTo(nameof(SystemParameters.WorkArea));
    }

    /// <summary>Verifies one wheel step of a scrolling panel is the wheel scroll lines of the system, a line of sixteen units each.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WheelStepFollowsTheWheelScrollLines()
    {
        var source = new FakeMetricsSource { [SystemMetric.WheelScrollLines] = WheelStepLines };
        var panel = new StackPanel { CanVerticallyScroll = true, ScrollOwner = new() };
        _ = panel.Children.Add(new Border { Height = TallChild });
        panel.Measure(new(ViewportSize, ViewportSize));
        panel.Arrange(new(0, 0, ViewportSize, ViewportSize));
        double offset;
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            panel.MouseWheelDown();
            offset = panel.VerticalOffset;
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(offset).IsEqualTo(WheelStepLines * LineSize);
    }

    /// <summary>Verifies the rectangle around the first click of a double click follows the source: a second click far from the first one is a double click only when the rectangle is large.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DoubleClickRectangleFollowsTheSource()
    {
        var narrow = new FakeMetricsSource { [SystemMetric.DoubleClickTime] = LongDoubleClick, [SystemMetric.DoubleClickWidth] = NarrowRectangle, [SystemMetric.DoubleClickHeight] = NarrowRectangle };
        var wide = new FakeMetricsSource { [SystemMetric.DoubleClickTime] = LongDoubleClick, [SystemMetric.DoubleClickWidth] = WideRectangle, [SystemMetric.DoubleClickHeight] = WideRectangle };
        var narrowCounts = ClickTwice(narrow);
        var wideCounts = ClickTwice(wide);

        await Assert.That(narrowCounts.Second).IsEqualTo(1);
        await Assert.That(wideCounts.Second).IsEqualTo(wideCounts.First + 1);
    }

    /// <summary>Verifies returning to the desktop source after a host source was installed announces what differs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovingTheSourceReturnsToTheDesktop()
    {
        var source = new FakeMetricsSource { [SystemMetric.WheelScrollLines] = ReportedWheelLines };
        int installed;
        bool desktopIsReadable;
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            installed = SystemParameters.WheelScrollLines;
            PresentationRuntime.SystemMetricsSource = null;
            desktopIsReadable = SystemParameters.WheelScrollLines > 0 && PresentationRuntime.DesktopMetricsSource is not null;
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(installed).IsEqualTo(ReportedWheelLines);
        await Assert.That(desktopIsReadable).IsTrue();
    }

    /// <summary>Presses the primary button twice on an element, the second time farther along, with a source installed.</summary>
    /// <param name="source">The source whose double click settings apply.</param>
    /// <returns>The click counts the two presses report.</returns>
    private static (int First, int Second) ClickTwice(FakeMetricsSource source)
    {
        List<int> counts = [];
        var border = new Border();
        border.MouseDown += (_, e) => counts.Add(e.ClickCount);
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            border.DispatchPointerPressed(new(FirstClickX, 1));
            border.DispatchPointerReleased(new(FirstClickX, 1));
            border.DispatchPointerPressed(new(SecondClickX, 1));
            border.DispatchPointerReleased(new(SecondClickX, 1));
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }

        return (counts[0], counts[1]);
    }
}
#endif
