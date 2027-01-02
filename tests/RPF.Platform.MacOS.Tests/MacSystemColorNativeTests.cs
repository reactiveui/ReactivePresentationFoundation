// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using AppKit;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Checks that system colors, the accent color and the dark mode follow AppKit.</summary>
[NotInParallel]
public sealed class MacSystemColorNativeTests
{
    /// <summary>The system color of a window background.</summary>
    private const string WindowColor = "WindowColor";

    /// <summary>A change between light and dark is reported once it happens, while the classic palette stays light.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AppearanceChangesAreReportedAndKeepTheLightPalette()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            var application = NSApplication.SharedApplication;
            var previous = application.Appearance;
            var changes = 0;
            using var source = new MacSystemColorSource(() => changes++);
            try
            {
                application.Appearance = NSAppearance.GetAppearance(NSAppearance.NameAqua);
                source.Start();
                source.Refresh();
                _ = source.TryGetColor(WindowColor, out var lightWindow);
                var light = source.PrefersLightColors;
                changes = 0;
                application.Appearance = NSAppearance.GetAppearance(NSAppearance.NameDarkAqua);
                var dark = source.PrefersLightColors;
                var reported = changes;
                _ = source.TryGetColor(WindowColor, out var darkWindow);
                return (light, dark, reported, lightWindow, darkWindow, Contrast: NSWorkspace.SharedWorkspace.AccessibilityDisplayShouldIncreaseContrast);
            }
            finally
            {
                application.Appearance = previous;
            }
        });

        await Assert.That(result.light).IsTrue();
        await Assert.That(result.dark).IsFalse();
        await Assert.That(result.reported).IsGreaterThan(0);
        await Assert.That(result.lightWindow).IsEqualTo(Colors.White);
        await Assert.That(result.darkWindow == Colors.White).IsNotEqualTo(result.Contrast);
    }

    /// <summary>A disposed source no longer reports changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposalStopsReports()
    {
        var changes = await AppKitThread.RunAsync(static () =>
        {
            var application = NSApplication.SharedApplication;
            var previous = application.Appearance;
            var count = 0;
            var source = new MacSystemColorSource(() => count++);
            source.Start();
            source.Dispose();
            try
            {
                application.Appearance = NSAppearance.GetAppearance(NSAppearance.NameDarkAqua);
                application.Appearance = NSAppearance.GetAppearance(NSAppearance.NameAqua);
                return count;
            }
            finally
            {
                application.Appearance = previous;
            }
        });

        await Assert.That(changes).IsEqualTo(0);
    }

    /// <summary>The published system colors are the ones AppKit has for the accent, the selection and the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemColorsMatchAppKit()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            _ = WpfSession.Application;
            return (Accent: SystemColors.AccentColor, NativeAccent: Read(NSColor.ControlAccent), Selection: SystemColors.HighlightColor, NativeSelection: Read(NSColor.SelectedContentBackground),
                Link: SystemColors.HotTrackColor, NativeLink: Read(NSColor.Link), Window: SystemColors.WindowColor, NativeWindow: Read(NSColor.TextBackground),
                Lighter: SystemColors.AccentColorLight1, Darker: SystemColors.AccentColorDark1);
        });

        await Assert.That(result.Accent).IsEqualTo(result.NativeAccent);
        await Assert.That(result.Selection).IsEqualTo(result.NativeSelection);
        await Assert.That(result.Link).IsEqualTo(result.NativeLink);
        await Assert.That(result.Window).IsEqualTo(result.NativeWindow);
        await Assert.That(result.Lighter).IsNotEqualTo(result.Accent);
        await Assert.That(result.Darker).IsNotEqualTo(result.Accent);
    }

    /// <summary>A window with the system theme mode changes its resources and its title bar with the dark mode, and any other window stays light.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemThemeModeFollowsTheDarkMode()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            var application = NSApplication.SharedApplication;
            var previous = application.Appearance;
            _ = WpfSession.Application;
            application.Appearance = NSAppearance.GetAppearance(NSAppearance.NameAqua);
            var plain = new Window { Title = "Plain" };
            var themed = new Window { Title = "System theme", ThemeMode = ThemeMode.System };
            try
            {
                var plainNative = WpfSession.Show(plain);
                var themedNative = WpfSession.Show(themed);
                var light = (Text: TextColor(themed), Dark: IsDark(themedNative));
                application.Appearance = NSAppearance.GetAppearance(NSAppearance.NameDarkAqua);
                WpfSession.Pump();
                var dark = (Text: TextColor(themed), Dark: IsDark(themedNative), PlainDark: IsDark(plainNative));
                application.Appearance = NSAppearance.GetAppearance(NSAppearance.NameAqua);
                WpfSession.Pump();
                var restored = (Text: TextColor(themed), Dark: IsDark(themedNative));
                return (light, dark, restored);
            }
            finally
            {
                themed.Close();
                plain.Close();
                application.Appearance = previous;
            }
        });

        await Assert.That(result.light.Dark).IsFalse();
        await Assert.That(result.dark.Dark).IsTrue();
        await Assert.That(result.dark.PlainDark).IsFalse();
        await Assert.That(result.dark.Text).IsNotEqualTo(result.light.Text);
        await Assert.That(result.restored).IsEqualTo(result.light);
    }

    /// <summary>Reads the primary text color of the Fluent theme from a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The color.</returns>
    private static Color TextColor(Window window) => ((SolidColorBrush)window.FindResource("TextFillColorPrimaryBrush")).Color;

    /// <summary>Checks whether a Cocoa window draws its title bar dark.</summary>
    /// <param name="window">The Cocoa window.</param>
    /// <returns>Whether the appearance is dark.</returns>
    private static bool IsDark(NSWindow window)
    {
        string light = NSAppearance.NameAqua;
        string dark = NSAppearance.NameDarkAqua;
        return window.EffectiveAppearance.FindBestMatch([light, dark]) == dark;
    }

    /// <summary>Reads an opaque AppKit color in the light appearance.</summary>
    /// <param name="color">The dynamic color.</param>
    /// <returns>The WPF color.</returns>
    private static Color Read(NSColor color)
    {
        var result = default(Color);
        NSAppearance.GetAppearance(NSAppearance.NameAqua)!.PerformAsCurrentDrawingAppearance(() =>
        {
            using var converted = color.UsingColorSpace(NSColorSpace.SRGBColorSpace)!;
            converted.GetRgba(out var red, out var green, out var blue, out _);
            result = Color.FromRgb(MacPalette.ToByte(red), MacPalette.ToByte(green), MacPalette.ToByte(blue));
        });
        return result;
    }
}
