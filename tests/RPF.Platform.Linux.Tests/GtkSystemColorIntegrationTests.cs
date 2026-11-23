// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace RPF.Platform.Linux.Tests;

/// <summary>Compares bootstrapped system colors to the actual GTK theme in an isolated Linux desktop process.</summary>
[NotInParallel]
public sealed partial class GtkSystemColorIntegrationTests
{
    /// <summary>The opt-in variable prevents GTK owner conflicts with unrelated desktop tests.</summary>
    private const string OptInVariable = "RPF_TEST_GTK_COLORS";

    /// <summary>The GTK symbolic color used for window backgrounds.</summary>
    private const string WindowColorSymbol = "theme_base_color";

    /// <summary>The test needs a separate process for each GTK_THEME value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BootstrapMatchesGtkThemeAndPumpsOnItsOwnerThread()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable(OptInVariable) != "1")
        {
            Skip.Test("Run in an isolated Linux desktop with RPF_TEST_GTK_COLORS=1 and GTK_THEME=Adwaita or Adwaita:dark.");
        }

        var result = await OnApplicationThread(Probe);
        await Assert.That(result.Installed).IsTrue();
        await Assert.That(result.Window).IsEqualTo(result.NativeWindow);
        await Assert.That(result.Selection).IsEqualTo(result.NativeSelection);
        await Assert.That(result.PumpedOnOwner).IsTrue();
        await Assert.That(PresentationRuntime.SystemColorSource).IsNull();
    }

    /// <summary>Checks a process-local GTK theme change updates an existing dynamic resource.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThemeChangeUpdatesExistingSystemResource()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_TEST_GTK_COLOR_CHANGES") != "1")
        {
            Skip.Test("Run in an isolated Linux desktop with RPF_TEST_GTK_COLOR_CHANGES=1 and GTK_THEME unset.");
        }

        var result = await OnApplicationThread(ProbeThemeChange);
        await Assert.That(result.Light).IsNotEqualTo(result.Dark);
        await Assert.That(result.Dynamic).IsEqualTo(result.Dark);
    }

    /// <summary>Compares the focused and unfocused border colors with Breeze's GTK symbols.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BorderColorsMatchGtkTheme()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_TEST_GTK_BORDER_COLORS") != "1")
        {
            Skip.Test("Run in an isolated Linux desktop with RPF_TEST_GTK_BORDER_COLORS=1 and GTK_THEME=Breeze or Breeze-Dark.");
        }

        var result = await OnApplicationThread(ProbeBorders);
        await Assert.That(result.Active).IsEqualTo(result.NativeActive);
        await Assert.That(result.Inactive).IsEqualTo(result.NativeInactive);
        await Assert.That(PresentationRuntime.SystemColorSource).IsNull();
    }

    /// <summary>Captures independent native and managed border colors on the GTK owner thread.</summary>
    /// <returns>The focused and unfocused color pairs.</returns>
    private static (Color Active, Color NativeActive, Color Inactive, Color NativeInactive) ProbeBorders()
    {
        LinuxWpfBootstrap.Initialize();
        var dispatcher = Dispatcher.CurrentDispatcher;
        var widget = OnGtkWorker(static () => NativeMethods.CreateWindow(0));
        try
        {
            var native = OnGtkWorker(() =>
            {
                var context = NativeMethods.GetStyleContext(widget);
                return (Active: Read(context, "borders"), Inactive: Read(context, "unfocused_borders"));
            });
            return (SystemColors.ActiveBorderColor, native.Active, SystemColors.InactiveBorderColor, native.Inactive);
        }
        finally
        {
            DestroyOnGtkWorker(widget);
            dispatcher.InvokeShutdown();
        }
    }

    /// <summary>Changes the theme only in this process and observes a live resource.</summary>
    /// <returns>The native light and dark values and final dynamic value.</returns>
    private static (Color Light, Color Dark, Color Dynamic) ProbeThemeChange()
    {
        LinuxWpfBootstrap.Initialize();
        var dispatcher = Dispatcher.CurrentDispatcher;
        var widget = OnGtkWorker(static () => NativeMethods.CreateWindow(0));
        try
        {
            SetTheme("Breeze");
            PumpDispatcher();
            var light = OnGtkWorker(() => Read(NativeMethods.GetStyleContext(widget), WindowColorSymbol));
            var border = new Border();
            border.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
            SetTheme("Breeze-Dark");
            PumpDispatcher();
            var dark = OnGtkWorker(() => Read(NativeMethods.GetStyleContext(widget), WindowColorSymbol));
            var brush = border.Background as SolidColorBrush ?? throw new InvalidOperationException("The system window resource did not resolve to a solid brush.");
            return (light, dark, brush.Color);
        }
        finally
        {
            DestroyOnGtkWorker(widget);
            dispatcher.InvokeShutdown();
        }
    }

    /// <summary>Pumps the owner dispatcher while the GTK palette timer processes a theme change.</summary>
    private static void PumpDispatcher()
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => frame.Continue = false;
        timer.Start();
        Dispatcher.PushFrame(frame);
        timer.Stop();
    }

    /// <summary>Captures GTK on its shared worker while retaining application dispatcher shutdown.</summary>
    /// <returns>The independently captured native and managed colors.</returns>
    private static (bool Installed, Color Window, Color NativeWindow, Color Selection, Color NativeSelection, bool PumpedOnOwner) Probe()
    {
        LinuxWpfBootstrap.Initialize();
        var installed = PresentationRuntime.SystemColorSource is not null;
        var dispatcher = Dispatcher.CurrentDispatcher;
        var widget = OnGtkWorker(static () => NativeMethods.CreateWindow(0));
        try
        {
            var native = OnGtkWorker(() =>
            {
                var context = NativeMethods.GetStyleContext(widget);
                return (Window: Read(context, WindowColorSymbol), Selection: Read(context, "theme_selected_bg_color"), Owner: Environment.CurrentManagedThreadId);
            });
            var applicationThread = Environment.CurrentManagedThreadId;
            var pumpedOnOwner = false;
            NativeMethods.IdleCallback callback = _ =>
            {
                Volatile.Write(ref pumpedOnOwner, Environment.CurrentManagedThreadId == native.Owner && native.Owner != applicationThread);
                return 0;
            };
            _ = OnGtkWorker(() => NativeMethods.AddIdle(Marshal.GetFunctionPointerForDelegate(callback), 0));
            var frame = new DispatcherFrame();
            var stop = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            stop.Tick += (_, _) => frame.Continue = false;
            stop.Start();
            Dispatcher.PushFrame(frame);
            stop.Stop();
            GC.KeepAlive(callback);
            return (installed, SystemColors.WindowColor, native.Window, SystemColors.HighlightColor, native.Selection, Volatile.Read(ref pumpedOnOwner));
        }
        finally
        {
            DestroyOnGtkWorker(widget);
            dispatcher.InvokeShutdown();
        }
    }

    /// <summary>Reads a native color independently from the production role mapping.</summary>
    /// <param name="context">The reference widget's context.</param>
    /// <param name="symbol">The native theme symbol.</param>
    /// <returns>The desktop color.</returns>
    private static Color Read(nint context, string symbol)
    {
        if (NativeMethods.LookupColor(context, symbol, out var color) == 0)
        {
            throw new InvalidOperationException($"The integration theme must define {symbol}.");
        }

        return Color.FromArgb(Channel(color.Alpha), Channel(color.Red), Channel(color.Green), Channel(color.Blue));
    }

    /// <summary>Converts a GTK color channel.</summary>
    /// <param name="channel">The normalized native value.</param>
    /// <returns>The nearest byte.</returns>
    private static byte Channel(double channel) => (byte)Math.Round(channel * byte.MaxValue);
}
