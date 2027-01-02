// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.ComponentModel;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the cursor and icon sizes of <see cref="SystemParameters"/> follow the desktop and keep their constants without a setting.</summary>
[NotInParallel]
public sealed class ShellMetricsTests
{
    /// <summary>The schema of the interface settings of GNOME.</summary>
    private const string Interface = "org.gnome.desktop.interface";

    /// <summary>The file with the general settings of KDE.</summary>
    private const string KdeGlobals = "kdeglobals";

    /// <summary>The file with the input settings of KDE.</summary>
    private const string KdeInput = "kcminputrc";

    /// <summary>The key of the icon size in a group of icon settings of KDE.</summary>
    private const string SizeKey = "Size";

    /// <summary>The key of the cursor size of GNOME and KDE.</summary>
    private const string CursorSizeKey = "cursor-size";

    /// <summary>The group of the desktop icons in the icon settings of KDE.</summary>
    private const string DesktopIconsGroup = "DesktopIcons";

    /// <summary>The group of the small icons in the icon settings of KDE.</summary>
    private const string SmallIconsGroup = "SmallIcons";

    /// <summary>The key of the icon sizes of GTK.</summary>
    private const string GtkIconSizes = "gtk-icon-sizes";

    /// <summary>The cursor size the tests give GNOME.</summary>
    private const double GnomeCursor = 32;

    /// <summary>The cursor size the tests give KDE.</summary>
    private const double KdeCursor = 48;

    /// <summary>The cursor size the tests give GTK.</summary>
    private const double GtkCursor = 36;

    /// <summary>The size of the desktop icons the tests give KDE.</summary>
    private const double KdeDesktopIcon = 64;

    /// <summary>The size of the small icons the tests give KDE.</summary>
    private const double KdeSmallIcon = 22;

    /// <summary>The width of the menu icon the tests give GTK.</summary>
    private const double GtkMenuWidth = 18;

    /// <summary>The height of the menu icon the tests give GTK.</summary>
    private const double GtkMenuHeight = 20;

    /// <summary>The size of a cursor in a Windows test, in pixels.</summary>
    private const int CursorPixels = 48;

    /// <summary>The size of a cursor in a Windows test on a display scaled to 150 percent, in device-independent units.</summary>
    private const double CursorUnits = 32;

    /// <summary>The resolution of a display scaled to 150 percent.</summary>
    private const int ScaledDpi = 144;

    /// <summary>The size the source of a host reports for the cursor.</summary>
    private const double HostCursor = 40;

    /// <summary>The size the source of a host reports for the icon.</summary>
    private const double HostIcon = 48;

    /// <summary>The size the source of a host reports for the small icon.</summary>
    private const double HostSmallIcon = 24;

    /// <summary>The portable default of the cursor size.</summary>
    private const double PortableCursor = 32;

    /// <summary>The portable default of the icon size.</summary>
    private const double PortableIcon = 32;

    /// <summary>The portable default of the small icon size.</summary>
    private const double PortableSmallIcon = 16;

    /// <summary>The number of parameters the change test changes.</summary>
    private const int ChangedParameters = 6;

    /// <summary>Verifies the cursor size of GNOME reaches the cursor metrics, and a zero means the default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GnomeCursorSizeMapsToTheCursor()
    {
        var source = new LinuxMetricsSource(new FakeSettings().Gnome(Interface, CursorSizeKey, "32"));
        var zero = new LinuxMetricsSource(new FakeSettings().Gnome(Interface, CursorSizeKey, "0"));

        await Assert.That(Metric(source, SystemMetric.CursorWidth)).IsEqualTo(GnomeCursor);
        await Assert.That(Metric(source, SystemMetric.CursorHeight)).IsEqualTo(GnomeCursor);
        await Assert.That(double.IsNaN(Metric(zero, SystemMetric.CursorWidth))).IsTrue();
    }

    /// <summary>Verifies the input and icon settings of KDE reach the cursor and icon metrics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KdeSettingsMapToTheCursorAndTheIcons()
    {
        var settings = new FakeSettings { IsKde = true }
            .Gnome(Interface, CursorSizeKey, "32")
            .Kde(KdeInput, "Mouse", "cursorSize", "48")
            .Kde(KdeGlobals, DesktopIconsGroup, SizeKey, "64")
            .Kde(KdeGlobals, SmallIconsGroup, SizeKey, "22");
        var source = new LinuxMetricsSource(settings);

        await Assert.That(Metric(source, SystemMetric.CursorWidth)).IsEqualTo(KdeCursor);
        await Assert.That(Metric(source, SystemMetric.IconWidth)).IsEqualTo(KdeDesktopIcon);
        await Assert.That(Metric(source, SystemMetric.IconHeight)).IsEqualTo(KdeDesktopIcon);
        await Assert.That(Metric(source, SystemMetric.SmallIconWidth)).IsEqualTo(KdeSmallIcon);
        await Assert.That(Metric(source, SystemMetric.SmallIconHeight)).IsEqualTo(KdeSmallIcon);
    }

    /// <summary>Checks that one metrics source follows activity changes, slider migration and global fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlasmaFilesSelectActiveLayoutAndRespectMigration()
    {
        const int fallback = 88;
        const int legacy = 256;
        const int expanded = 160;
        const int other = 48;
        const string activity = "[main]\ncurrentActivity=work\n";
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var config = root.CreateSubdirectory("config").FullName;
            var state = Path.Combine(root.FullName, "kactivitymanagerdstaterc");
            await File.WriteAllTextAsync(Path.Combine(config, "kactivitymanagerdrc"), "[main]\ncurrentActivity=home\n");
            await File.WriteAllTextAsync(Path.Combine(config, "plasma-org.kde.plasma.desktop-appletsrc"), """
                [Containments][12]
                activityId=work
                lastScreen=0
                plugin=org.kde.plasma.folder
                [Containments][12][General]
                iconSize=6
                [Containments][13]
                activityId=home
                lastScreen=0
                plugin=org.kde.plasma.folder
                [Containments][13][General]
                iconSize=2
                """);
            await File.WriteAllTextAsync(Path.Combine(config, KdeGlobals), "[DesktopIcons]\nSize=88\n");
            var source = new LinuxMetricsSource(new LinuxDesktopSettings(config, state, isKde: true));
            await Assert.That(Metric(source, SystemMetric.IconWidth)).IsEqualTo(other);
            await Assert.That(Metric(source, SystemMetric.IconHeight)).IsEqualTo(other);
            await File.WriteAllTextAsync(state, activity);

            // Sample another directory to expire the shared stamp without sleeping.
            _ = LinuxChangeStamp.Read(root.FullName, state);
            await Assert.That(Metric(source, SystemMetric.IconWidth)).IsEqualTo(legacy);
            await Assert.That(Metric(source, SystemMetric.IconHeight)).IsEqualTo(legacy);

            await File.WriteAllTextAsync(Path.Combine(config, "plasmashellrc"), "[Updates]\nperformed=/usr/share/plasma/shells/org.kde.plasma.desktop/contents/updates/maintain_max_icon_size.js\n");
            _ = LinuxChangeStamp.Read(root.FullName, state);
            await Assert.That(Metric(source, SystemMetric.IconHeight)).IsEqualTo(expanded);

            await File.WriteAllTextAsync(state, "[main]\ncurrentActivity=unrelated\n");
            File.SetLastWriteTimeUtc(state, File.GetLastWriteTimeUtc(state).AddMinutes(-1));
            _ = LinuxChangeStamp.Read(root.FullName, state);
            await Assert.That(Metric(source, SystemMetric.IconWidth)).IsEqualTo(fallback);
            var missingState = new LinuxDesktopSettings(config, Path.Combine(root.FullName, "missing"), isKde: true);
            await Assert.That(missingState.PlasmaIconSize).IsEqualTo(other);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>The Folder View stores the position of a slider, including zero, rather than a pixel count.</summary>
    /// <param name="setting">The saved slider position.</param>
    /// <param name="expanded">Whether the expanded scale has been installed.</param>
    /// <param name="pixels">The corresponding logical size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("", false, 64)]
    [Arguments("iconSize=0", false, 22)]
    [Arguments("iconSize=1", false, 32)]
    [Arguments("iconSize=2", false, 48)]
    [Arguments("iconSize=3", false, 64)]
    [Arguments("iconSize=4", false, 96)]
    [Arguments("iconSize=5", false, 128)]
    [Arguments("iconSize=6", false, 256)]
    [Arguments("iconSize=6", true, 160)]
    [Arguments("iconSize=7", true, 192)]
    [Arguments("iconSize=8", true, 224)]
    [Arguments("iconSize=9", true, 256)]
    public async Task PlasmaFolderSliderMapsToLogicalPixels(string setting, bool expanded, int pixels)
    {
        var layout = DesktopIniFile.Parse($"[Containments][12]\nplugin=org.kde.plasma.folder\n[Containments][12][General]\n{setting}");
        await Assert.That(layout.PlasmaIconSize(null, expanded)).IsEqualTo(pixels);
    }

    /// <summary>Only the current primary desktop supplies a size, and a desktop switch refreshes both axes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlasmaUsesCurrentPrimaryDesktop()
    {
        const double workSize = 96;
        const double homeSize = 48;
        var layout = DesktopIniFile.Parse("""
            [Containments][1]
            plugin=org.kde.panel
            [Containments][1][Applets][2]
            plugin=org.kde.plasma.folder
            [Containments][3]
            lastScreen=1
            activityId=work
            plugin=org.kde.plasma.folder
            [Containments][4]
            lastScreen=0
            activityId=home
            plugin=org.kde.plasma.folder
            [Containments][4][General]
            iconSize=2
            [Containments][5]
            activityId=work
            lastScreen=0
            plugin=org.kde.plasma.folder
            [Containments][5][General]
            iconSize=4
            """);
        await Assert.That(layout.PlasmaIconSize(null, false)).IsNull();
        await Assert.That(layout.PlasmaIconSize("other", false)).IsNull();
        var settings = new FakeSettings { IsKde = true, PlasmaIconSize = layout.PlasmaIconSize("work", false) }
            .Kde(KdeGlobals, DesktopIconsGroup, SizeKey, "64");
        var source = new LinuxMetricsSource(settings);
        await Assert.That(Metric(source, SystemMetric.IconWidth)).IsEqualTo(workSize);
        settings.PlasmaIconSize = layout.PlasmaIconSize("home", false);
        await Assert.That(Metric(source, SystemMetric.IconHeight)).IsEqualTo(workSize);
        settings.ChangeStamp++;
        await Assert.That(Metric(source, SystemMetric.IconWidth)).IsEqualTo(homeSize);
        await Assert.That(Metric(source, SystemMetric.IconHeight)).IsEqualTo(homeSize);
    }

    /// <summary>Unknown slider values leave the existing global setting in effect.</summary>
    /// <param name="position">The invalid slider position.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("-1")]
    [Arguments("7")]
    [Arguments("invalid")]
    public async Task InvalidPlasmaSizeUsesGlobalPreference(string position)
    {
        var layout = DesktopIniFile.Parse($"[Containments][12]\nplugin=org.kde.plasma.folder\n[Containments][12][General]\niconSize={position}");
        var settings = new FakeSettings { IsKde = true, PlasmaIconSize = layout.PlasmaIconSize(null, false) }
            .Kde(KdeGlobals, DesktopIconsGroup, SizeKey, "64");
        await Assert.That(Metric(new(settings), SystemMetric.IconWidth)).IsEqualTo(KdeDesktopIcon);
    }

    /// <summary>Verifies the cursor size and the menu icon size of the GTK settings file reach the metrics, with the width and the height apart.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GtkSettingsMapToTheCursorAndTheSmallIcon()
    {
        var settings = new FakeSettings()
            .Gtk("gtk-cursor-theme-size", "36")
            .Gtk(GtkIconSizes, "gtk-button=24,24 : gtk-menu = 18,20:gtk-dialog=48,48");
        var source = new LinuxMetricsSource(settings);

        await Assert.That(Metric(source, SystemMetric.CursorHeight)).IsEqualTo(GtkCursor);
        await Assert.That(Metric(source, SystemMetric.SmallIconWidth)).IsEqualTo(GtkMenuWidth);
        await Assert.That(Metric(source, SystemMetric.SmallIconHeight)).IsEqualTo(GtkMenuHeight);
        await Assert.That(double.IsNaN(Metric(source, SystemMetric.IconWidth))).IsTrue();
    }

    /// <summary>Verifies malformed icon sizes, a missing menu entry and settings that are not there give no metric.</summary>
    /// <param name="sizes">The value of the GTK setting.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("gtk-button=24,24")]
    [Arguments("gtk-menu=18")]
    [Arguments("gtk-menu=a,b")]
    [Arguments("gtk-menu=0,0")]
    [Arguments("gtk-menu")]
    [Arguments("")]
    public async Task MalformedIconSizesGiveNoMetric(string sizes)
    {
        var source = new LinuxMetricsSource(new FakeSettings().Gtk(GtkIconSizes, sizes));
        var empty = new LinuxMetricsSource(new FakeSettings());

        await Assert.That(double.IsNaN(Metric(source, SystemMetric.SmallIconWidth))).IsTrue();
        await Assert.That(double.IsNaN(Metric(source, SystemMetric.SmallIconHeight))).IsTrue();
        await Assert.That(double.IsNaN(Metric(empty, SystemMetric.CursorWidth))).IsTrue();
        await Assert.That(double.IsNaN(Metric(empty, SystemMetric.IconHeight))).IsTrue();
    }

    /// <summary>Verifies the desktop decides whether KDE or GTK answers the small icon size first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheDesktopDecidesWhichIconSettingComesFirst()
    {
        var kde = new FakeSettings { IsKde = true }
            .Kde(KdeGlobals, SmallIconsGroup, SizeKey, "22")
            .Gtk(GtkIconSizes, "gtk-menu=18,20");
        var other = new FakeSettings()
            .Kde(KdeGlobals, SmallIconsGroup, SizeKey, "22")
            .Gtk(GtkIconSizes, "gtk-menu=18,20");

        await Assert.That(Metric(new(kde), SystemMetric.SmallIconWidth)).IsEqualTo(KdeSmallIcon);
        await Assert.That(Metric(new(other), SystemMetric.SmallIconWidth)).IsEqualTo(GtkMenuWidth);
    }

    /// <summary>Verifies the snapshot of a desktop answers the new metrics, and a new change stamp reads them again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheSnapshotAnswersTheNewMetricsAndFollowsTheStamp()
    {
        var settings = new FakeSettings { IsKde = true }.Kde(KdeGlobals, DesktopIconsGroup, SizeKey, "64");
        var source = new LinuxMetricsSource(settings);
        var before = Metric(source, SystemMetric.IconWidth);
        _ = settings.Kde(KdeGlobals, DesktopIconsGroup, SizeKey, "48");
        var unchanged = Metric(source, SystemMetric.IconWidth);
        settings.ChangeStamp++;
        var after = Metric(source, SystemMetric.IconWidth);

        await Assert.That(before).IsEqualTo(KdeDesktopIcon);
        await Assert.That(unchanged).IsEqualTo(KdeDesktopIcon);
        await Assert.That(after).IsEqualTo(KdeCursor);
    }

    /// <summary>Verifies the cursor and icon sizes of Windows are the answers of GetSystemMetrics converted to device-independent units.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowsMapsTheCursorAndIconSizesToPixelMetrics()
    {
        var hasCursor = WindowsMetricMapping.TryGetCall(SystemMetric.CursorWidth, out var cursor);
        var hasCursorHeight = WindowsMetricMapping.TryGetCall(SystemMetric.CursorHeight, out var cursorHeight);
        var hasIcon = WindowsMetricMapping.TryGetCall(SystemMetric.IconWidth, out var icon);
        var hasIconHeight = WindowsMetricMapping.TryGetCall(SystemMetric.IconHeight, out var iconHeight);
        var hasSmall = WindowsMetricMapping.TryGetCall(SystemMetric.SmallIconWidth, out var small);
        var hasSmallHeight = WindowsMetricMapping.TryGetCall(SystemMetric.SmallIconHeight, out var smallHeight);

        await Assert.That(hasCursor && hasCursorHeight && hasIcon && hasIconHeight && hasSmall && hasSmallHeight).IsTrue();
        await Assert.That(cursor.Code).IsEqualTo((uint)WindowsMetricMapping.SM.CXCursor);
        await Assert.That(cursorHeight.Code).IsEqualTo((uint)WindowsMetricMapping.SM.CYCursor);
        await Assert.That(icon.Code).IsEqualTo((uint)WindowsMetricMapping.SM.CXIcon);
        await Assert.That(iconHeight.Code).IsEqualTo((uint)WindowsMetricMapping.SM.CYIcon);
        await Assert.That(small.Code).IsEqualTo((uint)WindowsMetricMapping.SM.CXSmallIcon);
        await Assert.That(smallHeight.Code).IsEqualTo((uint)WindowsMetricMapping.SM.CYSmallIcon);
        await Assert.That(cursor.Kind).IsEqualTo(WindowsMetricKind.Pixels);
        await Assert.That(WindowsMetricMapping.ToValue(cursor.Kind, CursorPixels, ScaledDpi)).IsEqualTo(CursorUnits);
    }

    /// <summary>Verifies the parameters follow the source of a host and announce a change of each of them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParametersFollowTheSourceAndAnnounceChanges()
    {
        var source = new FakeMetricsSource();
        List<string> names = [];
        (double Cursor, double CursorHeight, double Icon, double IconHeight, double Small, double SmallHeight) sizes;
        void OnChanged(object? _, PropertyChangedEventArgs e) => names.Add(e.PropertyName ?? string.Empty);
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            PresentationRuntime.NotifySystemSettingsChanged();
            SystemParameters.StaticPropertyChanged += OnChanged;
            source[SystemMetric.CursorWidth] = HostCursor;
            source[SystemMetric.CursorHeight] = HostCursor + 1;
            source[SystemMetric.IconWidth] = HostIcon;
            source[SystemMetric.IconHeight] = HostIcon + 1;
            source[SystemMetric.SmallIconWidth] = HostSmallIcon;
            source[SystemMetric.SmallIconHeight] = HostSmallIcon + 1;
            PresentationRuntime.NotifySystemSettingsChanged();
            sizes = Sizes();
        }
        finally
        {
            SystemParameters.StaticPropertyChanged -= OnChanged;
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(sizes).IsEqualTo((HostCursor, HostCursor + 1, HostIcon, HostIcon + 1, HostSmallIcon, HostSmallIcon + 1));
        await Assert.That(names.Count).IsEqualTo(ChangedParameters);
        await Assert.That(names.Contains(nameof(SystemParameters.SmallIconHeight))).IsTrue();
    }

    /// <summary>Verifies a source without the metrics leaves the constants.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutASettingTheConstantsStay()
    {
        (double, double, double, double, double, double) sizes;
        try
        {
            PresentationRuntime.SystemMetricsSource = new FakeMetricsSource();
            sizes = Sizes();
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(sizes).IsEqualTo((PortableCursor, PortableCursor, PortableIcon, PortableIcon, PortableSmallIcon, PortableSmallIcon));
    }

    /// <summary>Reads the six parameters of the cursor and icon sizes.</summary>
    /// <returns>The cursor width and height, the icon width and height, and the small icon width and height.</returns>
    private static (double Cursor, double CursorHeight, double Icon, double IconHeight, double Small, double SmallHeight) Sizes() => (
        SystemParameters.CursorWidth,
        SystemParameters.CursorHeight,
        SystemParameters.IconWidth,
        SystemParameters.IconHeight,
        SystemParameters.SmallIconWidth,
        SystemParameters.SmallIconHeight);

    /// <summary>Reads a metric.</summary>
    /// <param name="source">The source.</param>
    /// <param name="metric">The metric.</param>
    /// <returns>The value; NaN when the source does not have the metric.</returns>
    private static double Metric(LinuxMetricsSource source, SystemMetric metric) => source.TryGetMetric(metric, out var value) ? value : double.NaN;

    /// <summary>Settings a test composes.</summary>
    private sealed class FakeSettings : ILinuxSettings, ILinuxChangeStamp
    {
        /// <summary>The GSettings values by schema and key.</summary>
        private readonly Dictionary<(string Schema, string Key), string> _gnome = [];

        /// <summary>The KDE values by file, group and key.</summary>
        private readonly Dictionary<(string File, string Group, string Key), string> _kde = [];

        /// <summary>The GTK values by key.</summary>
        private readonly Dictionary<string, string> _gtk = [];

        /// <inheritdoc/>
        public bool IsKde { get; init; }

        /// <inheritdoc/>
        public int? PlasmaIconSize { get; set; }

        /// <inheritdoc/>
        public long ChangeStamp { get; set; }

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
