// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;
using OperationsDashboard.Controls;
#if WINDOWS
using TUnit.Core.Executors;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks the sample's actual storyboard against shared native WPF tests.</summary>
#if WINDOWS
[STAThreadExecutor]
#endif
public sealed class DashboardHeartbeatPreviewTests
{
    /// <summary>The independent expected interpolated midpoint.</summary>
    private const double MidpointOpacity = 0.65;

    /// <summary>The independently expected dim endpoint.</summary>
    private const double MinimumOpacity = 0.3;

    /// <summary>The independent tolerance for floating point interpolation.</summary>
    private const double Tolerance = 0.000001;

    /// <summary>The namescope entry used by both runtimes.</summary>
    private const string MarkerName = "Marker";

    /// <summary>Manual seek computes forward, reverse and repeated values.</summary>
    /// <param name="milliseconds">The independent playback position.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(400)]
    [Arguments(1200)]
    [Arguments(2000)]
    public async Task PreviewInterpolatesReversesAndRepeats(int milliseconds)
    {
        var owner = new Border();
        var marker = new Border();
        owner.Child = marker;
#if WINDOWS
        using var presentationSource = CreateNativeSource(owner);
#endif
        NameScope.SetNameScope(owner, new NameScope());
        owner.RegisterName(MarkerName, marker);
        var preview = new HeartbeatPreview(owner, MarkerName);
        preview.Start();
        preview.Start();
        preview.Animation.SeekAlignedToLastTick(owner, TimeSpan.FromMilliseconds(milliseconds), TimeSeekOrigin.BeginTime);
        var opacity = marker.Opacity;
        var running = preview.IsRunning;
        preview.Stop();
        DrainRemoval(marker);
        await Assert.That(Math.Abs(opacity - MidpointOpacity) < Tolerance).IsTrue();
        await Assert.That(running).IsTrue();
        await Assert.That(marker.Opacity).IsEqualTo(1);
        await Assert.That(preview.IsRunning).IsFalse();
    }

    /// <summary>Stopping before playback and restarting both preserve the base value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreviewStopAndRestartRestoreTheMarker()
    {
        var owner = new Border();
        var marker = new Border();
        owner.Child = marker;
#if WINDOWS
        using var presentationSource = CreateNativeSource(owner);
#endif
        NameScope.SetNameScope(owner, new NameScope());
        owner.RegisterName(MarkerName, marker);
        var preview = new HeartbeatPreview(owner, MarkerName);
        preview.Stop();
        preview.Stop();
        preview.Start();
        preview.Animation.SeekAlignedToLastTick(owner, TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        preview.Stop();
        preview.Start();
        preview.Animation.SeekAlignedToLastTick(owner, TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        var restartedOpacity = marker.Opacity;
        preview.Stop();
        DrainRemoval(marker);
        await Assert.That(restartedOpacity).IsEqualTo(MinimumOpacity);
        await Assert.That(marker.Opacity).IsEqualTo(1);
    }

    /// <summary>Pumps until the clock removal is observed, with a bounded failure timeout.</summary>
    /// <param name="marker">The animated marker.</param>
    private static void DrainRemoval(Border marker)
    {
        const int PollMilliseconds = 10;
        const int TimeoutSeconds = 2;
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PollMilliseconds) };
        timer.Tick += (_, _) =>
        {
            if (Math.Abs(marker.Opacity - 1) >= Tolerance && System.Diagnostics.Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(TimeoutSeconds))
            {
                return;
            }

            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

#if WINDOWS
    /// <summary>Provides the native timing manager a hidden rendering target.</summary>
    /// <param name="owner">The test visual root.</param>
    /// <returns>The disposable native presentation source.</returns>
    private static System.Windows.Interop.HwndSource CreateNativeSource(Border owner)
    {
        var source = new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters("Heartbeat oracle") { Width = 1, Height = 1 });
        source.RootVisual = owner;
        return source;
    }
#endif
}
