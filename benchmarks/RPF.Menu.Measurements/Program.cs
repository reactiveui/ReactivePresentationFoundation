// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Controls;
using System.Windows.Media;
using RPF.Wpf.Skia;

namespace RPF.DesktopMenuMeasurements;

/// <summary>Records real bounded owner-thread menu allocation workloads and actual shared sample rasters.</summary>
internal static partial class Program
{
    /// <summary>Defines the warmup operation count before each measured workload.</summary>
    private const int WarmupCount = 64;

    /// <summary>Defines the measured retained layout operation count.</summary>
    private const int LayoutCount = 4096;

    /// <summary>Defines the measured owned popup open/close operation count.</summary>
    private const int PopupCount = 128;

    /// <summary>Defines the largest constructed menu item count.</summary>
    private const int LargeMenuCount = 128;

    /// <summary>Defines the medium constructed menu item count.</summary>
    private const int MediumMenuCount = 32;

    /// <summary>Defines the small constructed menu item count.</summary>
    private const int SmallMenuCount = 4;

    /// <summary>Defines the layout surface width.</summary>
    private const int LayoutWidth = 640;

    /// <summary>Defines the layout surface height.</summary>
    private const int LayoutHeight = 40;

    /// <summary>Defines the retained action label used without per-operation string construction.</summary>
    private const string ActionHeader = "Action";

    /// <summary>Stores stable output formatting outside all measured operations.</summary>
    private static readonly JsonSerializerOptions OutputJsonOptions = new() { WriteIndented = true };

    /// <summary>Runs a fresh-process sample and writes exact workload, thread and lifetime observations.</summary>
    /// <param name="args">No arguments are accepted.</param>
    private static void Main(string[] args)
    {
        if (args.Length != 0)
        {
            throw new ArgumentException("No output path is accepted.", nameof(args));
        }

        var output = Directory.CreateTempSubdirectory("rpf-menu-").FullName;
        using var standardOutput = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
        standardOutput.WriteLine(output);
        var previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
        try
        {
            var samples = new List<Sample>();
            foreach (var count in new[] { SmallMenuCount, MediumMenuCount, LargeMenuCount })
            {
                samples.Add(Measure($"construct-{count}", WarmupCount, () => GC.KeepAlive(CreateMenu(count))));
            }

            var menu = CreateMenu(MediumMenuCount);
            var item = (MenuItem)menu.Items[0]!;
            samples.Add(Measure("retained-layout", LayoutCount, () => Layout(menu)));
            samples.Add(Measure("checked-layout", LayoutCount, () =>
            {
                item.IsChecked = !item.IsChecked;
                Layout(menu);
            }));
            samples.Add(Measure("header-layout", LayoutCount, () =>
            {
                item.Header = Equals(item.Header, ActionHeader) ? "Alternate action" : ActionHeader;
                Layout(menu);
            }));
            samples.Add(MeasurePopups());
            var threads = CheckOwnerThreadBurst();
            var lifetime = CheckClosedBranchLifetime();
            var sharedSample = CaptureSharedSample(output);
            var receipt = new
            {
                runtime = Environment.Version.ToString(),
                processId = Environment.ProcessId,
                operatingSystem = RuntimeInformation.OSDescription,
                architecture = RuntimeInformation.ProcessArchitecture.ToString(),
                ownerThread = Environment.CurrentManagedThreadId,
                warmup = WarmupCount,
                samples,
                threads,
                lifetime,
                sharedSample,
                limits = "Current software-Skia managed owner-thread observations with deterministic popup hosts. Allocation includes complete named operations. "
                    + "No baseline speedup, Microsoft WPF pixels, physical desktop input/FPS, native host or Windows/macOS execution claim.",
            };
            File.WriteAllText(Path.Combine(output, "measurement.json"), JsonSerializer.Serialize(receipt, OutputJsonOptions));
        }
        finally
        {
            TextServices.Measurer = previousMeasurer;
        }
    }

    /// <summary>Constructs retained command-shaped items through their public API.</summary>
    /// <param name="count">The fixed item count.</param>
    /// <returns>The independently owned menu.</returns>
    private static Menu CreateMenu(int count)
    {
        var menu = new Menu();
        for (var index = 0; index < count; index++)
        {
            _ = menu.Items.Add(new MenuItem { Header = ActionHeader, IsCheckable = true });
        }

        return menu;
    }

    /// <summary>Runs ordinary public retained measure/arrange calls with a fixed slot.</summary>
    /// <param name="menu">The already retained menu.</param>
    private static void Layout(Menu menu)
    {
        menu.Measure(new(LayoutWidth, LayoutHeight));
        menu.Arrange(new(0, 0, LayoutWidth, LayoutHeight));
    }

    /// <summary>Measures owner managed bytes and monotonic ticks after a named complete-operation warmup.</summary>
    /// <param name="name">The workload name.</param>
    /// <param name="count">The measured operation count.</param>
    /// <param name="action">The complete public operation.</param>
    /// <returns>The actual bounded observation.</returns>
    private static Sample Measure(string name, int count, Action action)
    {
        for (var index = 0; index < WarmupCount; index++)
        {
            action();
        }

        var bytes = GC.GetAllocatedBytesForCurrentThread();
        var ticks = Stopwatch.GetTimestamp();
        for (var index = 0; index < count; index++)
        {
            action();
        }

        ticks = Stopwatch.GetTimestamp() - ticks;
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        return new(name, count, bytes, ticks, Stopwatch.Frequency);
    }

    /// <summary>Records the complete operation without claiming a comparison or universal zero-allocation path.</summary>
    /// <param name="Name">The named workload.</param>
    /// <param name="Operations">The operation count.</param>
    /// <param name="OwnerBytes">The measured owner-thread bytes.</param>
    /// <param name="ElapsedTicks">The actual monotonic elapsed ticks.</param>
    /// <param name="Frequency">The monotonic clock frequency.</param>
    private sealed record Sample(string Name, int Operations, long OwnerBytes, long ElapsedTicks, long Frequency);
}
