// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a mouse capture requested while the capture events are being raised is honoured, as in WPF.</summary>
[NotInParallel]
public sealed class MouseCaptureInsideCaptureHandlerTests
{
    /// <summary>The width and the height of the elements that take the capture.</summary>
    private const double ElementSize = 20;

    /// <summary>The name of the first element in the event log.</summary>
    private const string FirstName = "first";

    /// <summary>The name of the second element in the event log.</summary>
    private const string SecondName = "second";

    /// <summary>A capture taken back by the lost capture handler of the owner stays with the owner, also once the queued work ran.</summary>
    /// <param name="native">Whether the host supplies native capture instead of managed capture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CaptureTakenInsideTheLostHandlerSticks(bool native)
    {
        var result = await PopupTests.OnUiThread(factory =>
        {
            var (window, first, _) = CreateScene(native);
            var retaken = false;
            first.LostMouseCapture += (_, _) =>
            {
                if (retaken)
                {
                    return;
                }

                retaken = true;
                _ = Mouse.Capture(first, CaptureMode.SubTree);
            };
            _ = Mouse.Capture(first, CaptureMode.SubTree);
            _ = Mouse.Capture(null);
            var immediate = (ReferenceEquals(Mouse.Captured, first), first.IsMouseCaptured, window.IsMouseCaptureWithin);
            Pump();
            var queued = (ReferenceEquals(Mouse.Captured, first), first.IsMouseCaptured, window.IsMouseCaptureWithin);
            _ = Mouse.Capture(null);
            window.Close();
            return (immediate, queued);
        });

        await Assert.That(result.immediate).IsEqualTo((true, true, true));
        await Assert.That(result.queued).IsEqualTo((true, true, true));
    }

    /// <summary>A capture taken back while the source is deactivating sees no active source, and stays with its owner.</summary>
    /// <param name="native">Whether the host supplies native capture instead of managed capture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CaptureTakenBackWhileTheSourceDeactivatesSticks(bool native)
    {
        var result = await PopupTests.OnUiThread(factory =>
        {
            var (window, first, _) = CreateScene(native);
            var activeSourceSeen = true;
            var retaken = false;
            first.LostMouseCapture += (_, _) =>
            {
                if (retaken)
                {
                    return;
                }

                retaken = true;
                activeSourceSeen = Mouse.PrimaryDevice.ActiveSource is not null;
                _ = Mouse.Capture(first, CaptureMode.SubTree);
            };
            _ = Mouse.Capture(first, CaptureMode.SubTree);
            _ = WindowPointerRouter.SourceDeactivated(window);
            var immediate = (ReferenceEquals(Mouse.Captured, first), first.IsMouseCaptured);
            Pump();
            var queued = (ReferenceEquals(Mouse.Captured, first), first.IsMouseCaptured);
            _ = Mouse.Capture(null);
            window.Close();
            return (activeSourceSeen, immediate, queued);
        });

        await Assert.That(result.activeSourceSeen).IsFalse();
        await Assert.That(result.immediate).IsEqualTo((true, true));
        await Assert.That(result.queued).IsEqualTo((true, true));
    }

    /// <summary>A capture handed to another element by the got capture handler wins, and the events come in the order WPF raises them.</summary>
    /// <param name="native">Whether the host supplies native capture instead of managed capture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CaptureTakenInsideTheGotHandlerWins(bool native)
    {
        var result = await PopupTests.OnUiThread(factory =>
        {
            var (window, first, second) = CreateScene(native);
            var log = new List<string>();
            var handedOver = false;
            first.GotMouseCapture += (_, _) =>
            {
                log.Add($"got:{FirstName}");
                if (handedOver)
                {
                    return;
                }

                handedOver = true;
                _ = Mouse.Capture(second, CaptureMode.Element);
            };
            first.LostMouseCapture += (_, _) => log.Add($"lost:{FirstName}");
            second.GotMouseCapture += (_, _) => log.Add($"got:{SecondName}");
            _ = Mouse.Capture(first, CaptureMode.Element);
            Pump();
            var final = (ReferenceEquals(Mouse.Captured, second), first.IsMouseCaptured, second.IsMouseCaptured);
            _ = Mouse.Capture(null);
            window.Close();
            return (final, Log: string.Join(',', log));
        });

        await Assert.That(result.final).IsEqualTo((true, false, true));
        await Assert.That(result.Log.StartsWith("got:first,lost:first,got:second", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Runs the work the dispatcher has queued at input priority and below.</summary>
    private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);

    /// <summary>Shows a window with two elements that can take the capture.</summary>
    /// <param name="native">Whether the host supplies native capture instead of managed capture.</param>
    /// <returns>The window and the two elements.</returns>
    private static (Window Window, Border First, Border Second) CreateScene(bool native)
    {
        PresentationRuntime.HostFactory = new CaptureHostFactory(native);
        var first = new Border { Width = ElementSize, Height = ElementSize, Background = System.Windows.Media.Brushes.Red };
        var second = new Border { Width = ElementSize, Height = ElementSize, Background = System.Windows.Media.Brushes.Blue };
        var panel = new StackPanel();
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        var window = new Window { Content = panel };
        window.Show();
        return (window, first, second);
    }

    /// <summary>Creates hosts that optionally support native mouse capture.</summary>
    /// <param name="native">Whether the hosts support native capture.</param>
    private sealed class CaptureHostFactory(bool native) : IPresentationHostFactory
    {
        /// <summary>Creates a host for a window.</summary>
        /// <param name="window">The window to host.</param>
        /// <returns>The host.</returns>
        public IWindowHost Create(Window window)
        {
            ArgumentNullException.ThrowIfNull(window);
            return new CaptureHost(native);
        }
    }

    /// <summary>A host without a desktop surface that accepts every capture request.</summary>
    /// <param name="native">Whether the host reports native capture support.</param>
    private sealed class CaptureHost(bool native) : IWindowHost, IMouseCaptureWindowHost
    {
        /// <summary>Gets whether this host is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Gets or sets whether the surface stays above other windows.</summary>
        public bool Topmost { get; set; }

        /// <summary>Gets whether this host implements native explicit mouse capture.</summary>
        public bool SupportsMouseCapture => native;

        /// <summary>Opens the host.</summary>
        public void Show() => IsOpen = true;

        /// <summary>Processes no frame.</summary>
        public void Pump()
        {
        }

        /// <summary>Accepts invalidation without rasterization.</summary>
        public void Invalidate()
        {
        }

        /// <summary>Acquires the capture.</summary>
        /// <returns>Always true.</returns>
        public bool TryCaptureMouse() => true;

        /// <summary>Releases the capture.</summary>
        public void ReleaseMouseCapture()
        {
        }

        /// <summary>Closes the host.</summary>
        public void Dispose() => IsOpen = false;
    }
}
#endif
