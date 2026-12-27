// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks that the screens, the key repeat and the pointer of a display server become system metrics, and that the desktop answers the rest.</summary>
public sealed class PlatformMetricsSourceTests
{
    /// <summary>The width of the primary screen the tests give.</summary>
    private const double PrimaryWidth = 1920;

    /// <summary>The height of the primary screen the tests give.</summary>
    private const double PrimaryHeight = 1080;

    /// <summary>The width of the second screen, which is left of the primary one.</summary>
    private const double SecondWidth = 1280;

    /// <summary>The height of the second screen.</summary>
    private const double SecondHeight = 1024;

    /// <summary>The key repeat delay the tests give, in milliseconds.</summary>
    private const int RepeatDelay = 600;

    /// <summary>The keyboard delay setting 600 milliseconds map to.</summary>
    private const double DelaySetting = 1;

    /// <summary>The key repeat rate the tests give, in repeats per second.</summary>
    private const int RepeatRate = 25;

    /// <summary>The keyboard speed setting 25 repeats per second map to.</summary>
    private const double SpeedSetting = 30;

    /// <summary>The value the desktop source answers every metric with.</summary>
    private const double DesktopValue = 77;

    /// <summary>Window chrome and scrollbars consume the dimensions of the running desktop.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [NotInParallel]
    public async Task DesktopFrameAndScrollBarDimensionsAgree()
    {
        var width = SystemParameters.ResizeFrameVerticalBorderWidth;
        var height = SystemParameters.ResizeFrameHorizontalBorderHeight;
        var caption = SystemParameters.WindowCaptionHeight;
        await Assert.That(caption).IsGreaterThan(0);
        await Assert.That(SystemParameters.WindowResizeBorderThickness).IsEqualTo(new(width, height, width, height));
        await Assert.That(SystemParameters.WindowNonClientFrameThickness).IsEqualTo(new(width, height + caption, width, height));
        await Assert.That(SystemParameters.VerticalScrollBarWidth).IsGreaterThan(0);
        await Assert.That(SystemParameters.HorizontalScrollBarHeight).IsGreaterThan(0);
        if (OperatingSystem.IsMacOS())
        {
            await Assert.That(SystemParameters.CaptionHeight).IsEqualTo(caption);
            await Assert.That(SystemParameters.ScrollWidth).IsEqualTo(SystemParameters.VerticalScrollBarWidth);
            await Assert.That(SystemParameters.ScrollHeight).IsEqualTo(SystemParameters.HorizontalScrollBarHeight);
            await Assert.That(SystemParameters.VerticalScrollBarWidth).IsEqualTo(SystemParameters.HorizontalScrollBarHeight);
        }
    }

    /// <summary>The screens of the primary screen alone map to the metrics of the screen and its work area, which is the screen.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SingleScreenGivesTheScreenMetrics()
    {
        var source = new PlatformMetricsSource(new FakeBackend([new(0, 0, PrimaryWidth, PrimaryHeight)]), new FakeDesktop());

        await Assert.That(Metric(source, SystemMetric.PrimaryScreenWidth)).IsEqualTo(PrimaryWidth);
        await Assert.That(Metric(source, SystemMetric.PrimaryScreenHeight)).IsEqualTo(PrimaryHeight);
        await Assert.That(Metric(source, SystemMetric.WorkAreaWidth)).IsEqualTo(PrimaryWidth);
        await Assert.That(Metric(source, SystemMetric.WorkAreaHeight)).IsEqualTo(PrimaryHeight);
        await Assert.That(Metric(source, SystemMetric.MaximizedPrimaryScreenWidth)).IsEqualTo(PrimaryWidth);
        await Assert.That(Metric(source, SystemMetric.FullPrimaryScreenHeight)).IsEqualTo(PrimaryHeight);
        await Assert.That(Metric(source, SystemMetric.VirtualScreenLeft)).IsEqualTo(0);
        await Assert.That(Metric(source, SystemMetric.VirtualScreenWidth)).IsEqualTo(PrimaryWidth);
    }

    /// <summary>A second screen to the left makes the virtual screen start left of the origin and the primary screen stay the first one.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SecondScreenExtendsTheVirtualScreen()
    {
        var source = new PlatformMetricsSource(
            new FakeBackend([new(0, 0, PrimaryWidth, PrimaryHeight), new(-SecondWidth, 0, SecondWidth, SecondHeight)]),
            new FakeDesktop());

        await Assert.That(Metric(source, SystemMetric.PrimaryScreenWidth)).IsEqualTo(PrimaryWidth);
        await Assert.That(Metric(source, SystemMetric.VirtualScreenLeft)).IsEqualTo(-SecondWidth);
        await Assert.That(Metric(source, SystemMetric.VirtualScreenTop)).IsEqualTo(0);
        await Assert.That(Metric(source, SystemMetric.VirtualScreenWidth)).IsEqualTo(PrimaryWidth + SecondWidth);
        await Assert.That(Metric(source, SystemMetric.VirtualScreenHeight)).IsEqualTo(PrimaryHeight);
    }

    /// <summary>Without a screen the desktop answers the screen metrics.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NoScreenLeavesTheScreenMetricsToTheDesktop()
    {
        var source = new PlatformMetricsSource(new FakeBackend([]), new FakeDesktop());

        await Assert.That(Metric(source, SystemMetric.PrimaryScreenWidth)).IsEqualTo(DesktopValue);
    }

    /// <summary>The key repeat of the seat maps to the keyboard delay and speed settings of Windows.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyRepeatMapsToTheKeyboardSettings()
    {
        var source = new PlatformMetricsSource(new FakeBackend([]) { HasKeyboard = true, Delay = RepeatDelay, Rate = RepeatRate }, new FakeDesktop());

        await Assert.That(Metric(source, SystemMetric.KeyboardDelay)).IsEqualTo(DelaySetting);
        await Assert.That(Metric(source, SystemMetric.KeyboardSpeed)).IsEqualTo(SpeedSetting);
    }

    /// <summary>A seat without a keyboard, or with the repeat turned off, leaves the key repeat to the desktop.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NoKeyboardOrNoRepeatLeavesTheKeyRepeatToTheDesktop()
    {
        var none = new PlatformMetricsSource(new FakeBackend([]), new FakeDesktop());
        var off = new PlatformMetricsSource(new FakeBackend([]) { HasKeyboard = true, Delay = RepeatDelay, Rate = 0 }, new FakeDesktop());

        await Assert.That(Metric(none, SystemMetric.KeyboardDelay)).IsEqualTo(DesktopValue);
        await Assert.That(Metric(off, SystemMetric.KeyboardSpeed)).IsEqualTo(DesktopValue);
        await Assert.That(Metric(off, SystemMetric.KeyboardDelay)).IsEqualTo(DelaySetting);
    }

    /// <summary>The pointer capability of the seat is whether a mouse is present, and the other metrics and the fonts are the desktop's.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PointerCapabilityAndTheRestComeFromTheRightPlace()
    {
        var withPointer = new PlatformMetricsSource(new FakeBackend([]) { HasPointer = true }, new FakeDesktop());
        var withoutPointer = new PlatformMetricsSource(new FakeBackend([]), new FakeDesktop());

        await Assert.That(Metric(withPointer, SystemMetric.IsMousePresent)).IsEqualTo(1);
        await Assert.That(Metric(withoutPointer, SystemMetric.IsMousePresent)).IsEqualTo(0);
        await Assert.That(Metric(withPointer, SystemMetric.WheelScrollLines)).IsEqualTo(DesktopValue);
        await Assert.That(withPointer.TryGetFont(SystemFontRole.Message, out var font)).IsTrue();
        await Assert.That(font.Family).IsEqualTo("Desktop Font");
    }

    /// <summary>Reads a metric of a source that must have it.</summary>
    /// <param name="source">The source.</param>
    /// <param name="metric">The metric.</param>
    /// <returns>The value; NaN when the source does not have the metric.</returns>
    private static double Metric(PlatformMetricsSource source, SystemMetric metric) => source.TryGetMetric(metric, out var value) ? value : double.NaN;

    /// <summary>A display server a test composes.</summary>
    /// <param name="screens">The screens.</param>
    private sealed class FakeBackend(NativeScreen[] screens) : INativeMetricsBackend
    {
        /// <inheritdoc/>
        public event EventHandler? MetricsChanged
        {
            add { }
            remove { }
        }

        /// <summary>Gets or sets a value indicating whether the seat has a keyboard.</summary>
        public bool HasKeyboard { get; set; }

        /// <summary>Gets or sets a value indicating whether the seat has a pointer.</summary>
        public bool HasPointer { get; set; }

        /// <summary>Gets or sets the key repeat delay.</summary>
        public int Delay { get; set; }

        /// <summary>Gets or sets the key repeat rate.</summary>
        public int Rate { get; set; }

        /// <inheritdoc/>
        public IReadOnlyList<NativeScreen> GetScreens() => screens;

        /// <inheritdoc/>
        public bool TryGetKeyRepeat(out int delayMilliseconds, out int ratePerSecond)
        {
            delayMilliseconds = Delay;
            ratePerSecond = Rate;
            return HasKeyboard;
        }

        /// <inheritdoc/>
        public bool TryGetPointerPresent(out bool present)
        {
            present = HasPointer;
            return true;
        }
    }

    /// <summary>A desktop that answers every metric with the same value and every font with one font.</summary>
    private sealed class FakeDesktop : ISystemMetricsSource
    {
        /// <inheritdoc/>
        public bool TryGetMetric(SystemMetric metric, out double value)
        {
            value = DesktopValue;
            return true;
        }

        /// <inheritdoc/>
        public bool TryGetFont(SystemFontRole role, out SystemFontDescription font)
        {
            font = new("Desktop Font", 1, FontWeights.Normal, FontStyles.Normal);
            return true;
        }
    }
}
