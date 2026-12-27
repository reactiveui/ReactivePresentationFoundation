// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF

namespace RPF.Presentation.Tests;

/// <summary>Verifies how the settings of GNOME, KDE and GTK map to the metrics and fonts of WPF.</summary>
public sealed class LinuxMetricsSourceTests
{
    /// <summary>The schema of the interface settings of GNOME.</summary>
    private const string Interface = "org.gnome.desktop.interface";

    /// <summary>The schema of the mouse settings of GNOME.</summary>
    private const string Mouse = "org.gnome.desktop.peripherals.mouse";

    /// <summary>The schema of the keyboard settings of GNOME.</summary>
    private const string Keyboard = "org.gnome.desktop.peripherals.keyboard";

    /// <summary>The file with the general settings of KDE.</summary>
    private const string KdeGlobals = "kdeglobals";

    /// <summary>The double click interval the tests give GNOME, in milliseconds.</summary>
    private const double GnomeDoubleClick = 400;

    /// <summary>The double click interval the tests give KDE, in milliseconds.</summary>
    private const double KdeDoubleClick = 650;

    /// <summary>The name of the double click setting of GNOME.</summary>
    private const string DoubleClickKey = "double-click";

    /// <summary>The size of the rectangle around the first click that a GTK distance of 5 gives.</summary>
    private const double DoubleClickSize = 10;

    /// <summary>The drag threshold the tests report.</summary>
    private const double DragThreshold = 8;

    /// <summary>The GTK double click distance the tests report.</summary>
    private const double GtkDistance = 5;

    /// <summary>The menu delay the tests report.</summary>
    private const double MenuDelay = 225;

    /// <summary>The key repeat delay the tests report, in milliseconds.</summary>
    private const string RepeatDelay = "500";

    /// <summary>The key repeat interval the tests report, in milliseconds.</summary>
    private const string RepeatInterval = "30";

    /// <summary>The keyboard delay setting 500 milliseconds map to.</summary>
    private const double DelayOfFiveHundred = 1;

    /// <summary>The keyboard speed setting an interval of 30 milliseconds maps to: the fastest.</summary>
    private const double FastestSpeed = 31;

    /// <summary>The keyboard speed setting a KDE rate of 25 repeats per second maps to.</summary>
    private const double SpeedOfTwentyFive = 30;

    /// <summary>The size of a font of 11 points in device-independent units.</summary>
    private const double ElevenPoints = 11 * 4.0 / 3;

    /// <summary>The largest difference between two sizes that are the same size.</summary>
    private const double SizeTolerance = 0.000001;

    /// <summary>The size of a font of 10 points in device-independent units.</summary>
    private const double TenPoints = 10 * 4.0 / 3;

    /// <summary>The text scaling factor the tests report.</summary>
    private const double TextScale = 1.25;

    /// <summary>Verifies the GNOME settings map to the pointer, keyboard and caret metrics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GnomeSettingsMapToTheMetrics()
    {
        var settings = new FakeSettings()
            .Gnome(Mouse, DoubleClickKey, "400")
            .Gnome(Mouse, "drag-threshold", "8")
            .Gnome(Mouse, "left-handed", "true")
            .Gnome(Keyboard, "delay", RepeatDelay)
            .Gnome(Keyboard, "repeat-interval", RepeatInterval)
            .Gnome(Interface, "cursor-blink", "false");
        var source = new LinuxMetricsSource(settings);

        await Assert.That(Metric(source, SystemMetric.DoubleClickTime)).IsEqualTo(GnomeDoubleClick);
        await Assert.That(Metric(source, SystemMetric.MinimumHorizontalDragDistance)).IsEqualTo(DragThreshold);
        await Assert.That(Metric(source, SystemMetric.MinimumVerticalDragDistance)).IsEqualTo(DragThreshold);
        await Assert.That(Metric(source, SystemMetric.SwapButtons)).IsEqualTo(1);
        await Assert.That(Metric(source, SystemMetric.KeyboardDelay)).IsEqualTo(DelayOfFiveHundred);
        await Assert.That(Metric(source, SystemMetric.KeyboardSpeed)).IsEqualTo(FastestSpeed);
        await Assert.That(Metric(source, SystemMetric.CaretBlinkTime)).IsEqualTo(0);
    }

    /// <summary>Verifies a setting that is not there is not invented.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingSettingsGiveNoMetric()
    {
        var source = new LinuxMetricsSource(new FakeSettings());

        await Assert.That(source.TryGetMetric(SystemMetric.DoubleClickTime, out _)).IsFalse();
        await Assert.That(source.TryGetMetric(SystemMetric.KeyboardSpeed, out _)).IsFalse();
        await Assert.That(source.TryGetMetric(SystemMetric.ClientAreaAnimation, out _)).IsFalse();
        await Assert.That(source.TryGetMetric(SystemMetric.PrimaryScreenWidth, out _)).IsFalse();
        await Assert.That(source.TryGetFont(SystemFontRole.Message, out _)).IsFalse();
    }

    /// <summary>Verifies KDE comes before GNOME on a KDE desktop and after it on others.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheDesktopDecidesWhichSettingsComeFirst()
    {
        var kde = new FakeSettings { IsKde = true }
            .Gnome(Mouse, DoubleClickKey, "400")
            .Kde(KdeGlobals, "KDE", "DoubleClickInterval", "650");
        var other = new FakeSettings()
            .Gnome(Mouse, DoubleClickKey, "400")
            .Kde(KdeGlobals, "KDE", "DoubleClickInterval", "650");

        await Assert.That(Metric(new(kde), SystemMetric.DoubleClickTime)).IsEqualTo(KdeDoubleClick);
        await Assert.That(Metric(new(other), SystemMetric.DoubleClickTime)).IsEqualTo(GnomeDoubleClick);
    }

    /// <summary>Verifies the settings of GTK map to the double click distance, the menu delay and the animations, and the key repeat of KDE to the speed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GtkAndKdeSettingsMapToTheMetrics()
    {
        var settings = new FakeSettings()
            .Gtk("gtk-double-click-distance", "5")
            .Gtk("gtk-menu-popup-delay", "225")
            .Gtk("gtk-enable-animations", "false")
            .Kde("kcminputrc", "Keyboard", "RepeatRate", "25.0")
            .Kde("kcminputrc", "Mouse", "MouseButtonMapping", "LeftHanded")
            .Kde(KdeGlobals, "KDE", "WheelScrollLines", "5");
        var source = new LinuxMetricsSource(settings);

        await Assert.That(Metric(source, SystemMetric.DoubleClickWidth)).IsEqualTo(DoubleClickSize);
        await Assert.That(Metric(source, SystemMetric.DoubleClickHeight)).IsEqualTo(DoubleClickSize);
        await Assert.That(Metric(source, SystemMetric.MenuShowDelay)).IsEqualTo(MenuDelay);
        await Assert.That(Metric(source, SystemMetric.MenuAnimation)).IsEqualTo(0);
        await Assert.That(Metric(source, SystemMetric.UIEffects)).IsEqualTo(0);
        await Assert.That(Metric(source, SystemMetric.KeyboardSpeed)).IsEqualTo(SpeedOfTwentyFive);
        await Assert.That(Metric(source, SystemMetric.SwapButtons)).IsEqualTo(1);
        await Assert.That(Metric(source, SystemMetric.WheelScrollLines)).IsEqualTo(GtkDistance);
    }

    /// <summary>Verifies KDE turns the animations off with an animation factor of zero.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KdeAnimationFactorZeroTurnsAnimationsOff()
    {
        var off = new FakeSettings { IsKde = true }.Kde(KdeGlobals, "KDE", "AnimationDurationFactor", "0");
        var on = new FakeSettings { IsKde = true }.Kde(KdeGlobals, "KDE", "AnimationDurationFactor", "1");

        await Assert.That(Metric(new(off), SystemMetric.ToolTipAnimation)).IsEqualTo(0);
        await Assert.That(Metric(new(on), SystemMetric.ToolTipAnimation)).IsEqualTo(1);
    }

    /// <summary>Verifies the interface font of GNOME is scaled by the text scaling factor and the title bar font has its weight.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GnomeFontsMapToTheFonts()
    {
        var settings = new FakeSettings()
            .Gnome(Interface, "font-name", "Cantarell 11")
            .Gnome(Interface, "text-scaling-factor", "1.25")
            .Gnome("org.gnome.desktop.wm.preferences", "titlebar-font", "Cantarell Bold 11");
        var source = new LinuxMetricsSource(settings);

        var hasMessage = source.TryGetFont(SystemFontRole.Message, out var message);
        var hasCaption = source.TryGetFont(SystemFontRole.Caption, out var caption);
        var hasMenu = source.TryGetFont(SystemFontRole.Menu, out var menu);

        await Assert.That(hasMessage && hasCaption && hasMenu).IsTrue();
        await Assert.That(message.Family).IsEqualTo("Cantarell");
        await Assert.That(message.Size).IsEqualTo(ElevenPoints * TextScale).Within(SizeTolerance);
        await Assert.That(message.Weight).IsEqualTo(FontWeights.Normal);
        await Assert.That(caption.Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(menu).IsEqualTo(message);
    }

    /// <summary>Verifies the fonts of KDE map with their weight, style and decorations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KdeFontsMapToTheFonts()
    {
        var settings = new FakeSettings { IsKde = true }
            .Kde(KdeGlobals, "General", "font", "Noto Sans,10,-1,5,50,0,0,0,0,0")
            .Kde(KdeGlobals, "General", "menuFont", "Noto Sans,10,-1,5,50,1,1,0,0,0")
            .Kde(KdeGlobals, "WM", "activeFont", "Noto Sans,10,-1,5,75,0,0,0,0,0");
        var source = new LinuxMetricsSource(settings);

        _ = source.TryGetFont(SystemFontRole.Message, out var message);
        _ = source.TryGetFont(SystemFontRole.Menu, out var menu);
        _ = source.TryGetFont(SystemFontRole.Caption, out var caption);

        await Assert.That(message.Family).IsEqualTo("Noto Sans");
        await Assert.That(message.Size).IsEqualTo(TenPoints).Within(SizeTolerance);
        await Assert.That(menu.Style).IsEqualTo(FontStyles.Italic);
        await Assert.That(menu.IsUnderlined).IsTrue();
        await Assert.That(caption.Weight).IsEqualTo(FontWeights.Bold);
    }

    /// <summary>Verifies the settings file of GTK is the font source when nothing else has one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GtkSettingsFileGivesTheFont()
    {
        var source = new LinuxMetricsSource(new FakeSettings().Gtk("gtk-font-name", "DejaVu Sans 10"));

        var found = source.TryGetFont(SystemFontRole.Status, out var status);

        await Assert.That(found).IsTrue();
        await Assert.That(status.Family).IsEqualTo("DejaVu Sans");
        await Assert.That(status.Size).IsEqualTo(TenPoints).Within(SizeTolerance);
    }

    /// <summary>Reads a metric of a source that must have it.</summary>
    /// <param name="source">The source.</param>
    /// <param name="metric">The metric.</param>
    /// <returns>The value; NaN when the source does not have the metric.</returns>
    private static double Metric(LinuxMetricsSource source, SystemMetric metric) => source.TryGetMetric(metric, out var value) ? value : double.NaN;

    /// <summary>Settings a test composes.</summary>
    private sealed class FakeSettings : ILinuxSettings
    {
        /// <summary>The GSettings values by schema and key.</summary>
        private readonly Dictionary<(string Schema, string Key), string> _gnome = [];

        /// <summary>The KDE values by file, group and key.</summary>
        private readonly Dictionary<(string File, string Group, string Key), string> _kde = [];

        /// <summary>The GTK values by key.</summary>
        private readonly Dictionary<string, string> _gtk = [];

        /// <inheritdoc/>
        public bool IsKde { get; init; }

        /// <summary>Adds a GSettings value.</summary>
        /// <param name="schema">The schema.</param>
        /// <param name="settingName">The key.</param>
        /// <param name="value">The value.</param>
        /// <returns>The settings.</returns>
        public FakeSettings Gnome(string schema, string settingName, string value)
        {
            _gnome[(schema, settingName)] = value;
            return this;
        }

        /// <summary>Adds a KDE value.</summary>
        /// <param name="file">The file.</param>
        /// <param name="group">The group.</param>
        /// <param name="settingName">The key.</param>
        /// <param name="value">The value.</param>
        /// <returns>The settings.</returns>
        public FakeSettings Kde(string file, string group, string settingName, string value)
        {
            _kde[(file, group, settingName)] = value;
            return this;
        }

        /// <summary>Adds a GTK value.</summary>
        /// <param name="settingName">The key.</param>
        /// <param name="value">The value.</param>
        /// <returns>The settings.</returns>
        public FakeSettings Gtk(string settingName, string value)
        {
            _gtk[settingName] = value;
            return this;
        }

        /// <inheritdoc/>
        public string? ReadGSetting(string schema, string key) => _gnome.GetValueOrDefault((schema, key));

        /// <inheritdoc/>
        public string? ReadKdeSetting(string file, string group, string key) => _kde.GetValueOrDefault((file, group, key));

        /// <inheritdoc/>
        public string? ReadGtkSetting(string key) => _gtk.GetValueOrDefault(key);
    }
}
#endif
