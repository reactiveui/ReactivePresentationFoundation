// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Interop;
using TUnit.Core.Executors;

namespace WindowReentrantCloseOracle;

/// <summary>Checks reentrant close against the genuine Microsoft WPF 10.0.13 runtime.</summary>
[STAThreadExecutor]
[NotInParallel]
public sealed class WindowReentrantCloseTests
{
    /// <summary>The source initialization callback label.</summary>
    private const string SourceLabel = "source";

    /// <summary>The window retirement callback label.</summary>
    private const string ClosedLabel = "closed";

    /// <summary>Checks that execution uses genuine WPF and the pinned runtime.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RuntimeIsGenuinePinnedWpf()
    {
        await Assert.That(typeof(Window).Assembly.Location).Contains("Microsoft.WindowsDesktop.App");
        await Assert.That(typeof(Window).Assembly.Location).Contains("10.0.13");
        await Assert.That(Environment.Version.ToString()).IsEqualTo("10.0.13");
        await Assert.That(Thread.CurrentThread.GetApartmentState()).IsEqualTo(ApartmentState.STA);
    }

    /// <summary>Checks acquisition, callback order and successful Show completion when initialization or layout closes the window.</summary>
    /// <param name="closeDuringInitialization">Whether Initialized closes the window instead of measurement.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ShowReturnsNormallyAfterReentrantClose(bool closeDuringInitialization)
    {
        var calls = new List<string>();
        var window = new ClosingWindow(calls, closeDuringInitialization);
        window.Initialized += (_, _) =>
        {
            calls.Add($"initialized:handle={HasHandle(window)}");
            if (!closeDuringInitialization)
            {
                return;
            }

            window.Close();
        };
        window.SourceInitialized += (_, _) => calls.Add(SourceLabel);
        window.Closed += (_, _) => calls.Add(ClosedLabel);
        var failure = CaptureFailure(window.Show);
        var initialized = window.IsInitialized;
        var visible = window.IsVisible;
        window.Close();

        await Assert.That(failure).IsNull();
        await Assert.That(initialized).IsTrue();
        await Assert.That(visible).IsFalse();
        string[] expected = closeDuringInitialization
            ? ["initialized:handle=True", ClosedLabel, SourceLabel]
            : ["initialized:handle=True", "measure:handle=True", ClosedLabel, SourceLabel];
        await Assert.That(calls).IsEquivalentTo(expected, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Observes an existing HWND without creating one through EnsureHandle.</summary>
    /// <param name="window">The observed window.</param>
    /// <returns>Whether WPF has already acquired its native window.</returns>
    private static bool HasHandle(Window window) => new WindowInteropHelper(window).Handle != IntPtr.Zero;

    /// <summary>Captures the real Show exception for assertions after window cleanup.</summary>
    /// <param name="operation">The Show operation.</param>
    /// <returns>The actual exception, or null on successful completion.</returns>
    private static Exception? CaptureFailure(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Closes from measurement while recording the native handle before retirement.</summary>
    /// <param name="calls">The observed callback sequence.</param>
    /// <param name="closeDuringInitialization">Whether initialization already performs the close.</param>
    private sealed class ClosingWindow(List<string> calls, bool closeDuringInitialization) : Window
    {
        /// <summary>The finite desired layout extent.</summary>
        private const double LayoutExtent = 100;

        /// <summary>Tracks the first measurement so any reentry remains finite.</summary>
        private bool _measured;

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            if (!_measured)
            {
                _measured = true;
                calls.Add($"measure:handle={HasHandle(this)}");
                if (!closeDuringInitialization)
                {
                    Close();
                }
            }

            // Calling Window.MeasureOverride after Close enters a native WPF fatal invariant.
            // A fixed desired size isolates the reentrant-close behavior under observation.
            return new(LayoutExtent, LayoutExtent);
        }
    }
}
