// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using BenchmarkDotNet.Attributes;
using RPF.Platform;
using RPF.Platform.Linux;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures real window presentation with the selected desktop renderer.</summary>
public class DesktopRenderingBenchmarks
{
    /// <summary>The ratio between the height and width at both resolutions.</summary>
    private const double AspectRatio = 9D / 16D;

    /// <summary>The maximum wait for compositor feedback.</summary>
    private static readonly TimeSpan PresentTimeout = TimeSpan.FromSeconds(5);

    /// <summary>The direct presentation result, when supported by the build under test.</summary>
    private static readonly PropertyInfo? NativeGpuFrame = typeof(PlatformWpfWindow).GetProperty("PresentedNativeGpuFrame", BindingFlags.Instance | BindingFlags.NonPublic);

    /// <summary>The representative dark and light update states.</summary>
    private readonly Border _content = new() { Background = Brushes.CornflowerBlue };

    /// <summary>The retained window for the update workload.</summary>
    private Window? _window;

    /// <summary>The retained platform host for the update workload.</summary>
    private PlatformWpfWindow? _host;

    /// <summary>Gets or sets the requested width of the window.</summary>
    [Params(1920, 3840)]
    public int Width { get; set; }

    /// <summary>Gets whether the measured window allocated a GPU surface.</summary>
    internal bool HasGpuSurface => typeof(PlatformWpfWindow).GetField("_gpuSurface", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(_host) is not null;

    /// <summary>Gets whether the compositor received a GPU buffer directly.</summary>
    internal bool HasDirectGpuFrame => NativeGpuFrame?.GetValue(_host) is true;

    /// <summary>Shows and presents a new window for cold-process comparisons.</summary>
    /// <returns>The number of observed presentations.</returns>
    [Benchmark]
    public long ShowAndPresent()
    {
        LinuxWpfBootstrap.Initialize();
        var window = NewWindow(new Border { Background = Brushes.CornflowerBlue });
        try
        {
            return Show(window).PresentedFrames;
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Prepares an already presented desktop window for updates.</summary>
    [GlobalSetup(Target = nameof(PresentUpdate))]
    public void SetUpUpdate()
    {
        LinuxWpfBootstrap.Initialize();
        _window = NewWindow(_content);
        _host = Show(_window);
        if (Environment.GetEnvironmentVariable("RPF_BENCHMARK_REQUIRE_DMABUF") == "1" && !HasDirectGpuFrame)
        {
            CloseWindow();
            throw new InvalidOperationException("The compositor did not accept direct GPU frames.");
        }
    }

    /// <summary>Closes the retained window on its owner thread.</summary>
    [GlobalCleanup(Target = nameof(PresentUpdate))]
    public void CloseWindow() => _window?.Close();

    /// <summary>Updates and presents the existing window.</summary>
    /// <returns>The latest presentation count.</returns>
    [Benchmark]
    public long PresentUpdate()
    {
        var host = _host ?? throw new InvalidOperationException("The workload has not been set up.");
        var previous = host.PresentedFrames;
        _content.Background = ReferenceEquals(_content.Background, Brushes.CornflowerBlue) ? Brushes.DarkSlateBlue : Brushes.CornflowerBlue;
        host.Invalidate();
        return Present(host, previous);
    }

    /// <summary>Uses the native entry point and waits for its first real presentation.</summary>
    /// <param name="window">The window to show.</param>
    /// <returns>The platform host.</returns>
    private static PlatformWpfWindow Show(Window window)
    {
        window.Show();
        var host = (PlatformWpfWindow)(window.NativeHost ?? throw new InvalidOperationException("The window has no platform host."));
        _ = Present(host, 0);
        return host;
    }

    /// <summary>Pumps the owner thread until the compositor receives the next frame.</summary>
    /// <param name="host">The native host.</param>
    /// <param name="previous">The preceding frame count.</param>
    /// <returns>The frame count after presentation.</returns>
    private static long Present(PlatformWpfWindow host, long previous)
    {
        var start = Stopwatch.GetTimestamp();
        while (host.PresentedFrames <= previous)
        {
            if (Stopwatch.GetElapsedTime(start) > PresentTimeout)
            {
                throw new TimeoutException("The desktop benchmark did not present a frame.");
            }

            host.Pump();
            Dispatcher.CurrentDispatcher.Pump();
        }

        return host.PresentedFrames;
    }

    /// <summary>Creates the measured window.</summary>
    /// <param name="content">The content owned by the window.</param>
    /// <returns>The unshown window.</returns>
    private Window NewWindow(Border content) => new() { Width = Width, Height = Width * AspectRatio, Content = content };
}
