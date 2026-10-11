// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <content>Checks owned-window cascades and shutdown policy changes during close callbacks.</content>
public sealed partial class TUnitBrowserLifetimeTests
{
    /// <summary>Closing an owner cannot implicitly close the main window and shut down a different presenting view.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnedMainWindowCloseDuringDialogPreservesEntireCascade()
    {
        var result = await OnUiThread(static () =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            var owner = new Window();
            var application = new Application { MainWindow = owner, ShutdownMode = ShutdownMode.OnMainWindowClose };
            using var session = PresentationRuntime.StartExternalApplication(application);
            _ = session.Pump(); // Complete deferred startup before shown-window lifetime assertions.
            var main = new Window { Owner = owner };
            main.Show();
            application.MainWindow = main;
            var other = new Window { Content = browser };
            other.Show();
            var count = application.Windows.Count;
            browser.SetBrowserDialogHandler(_ =>
            {
                owner.Close();
                return new(true);
            });
            var rejected = DialogLifetimeMutationIsRejected(backend);
            var preserved = owner.IsVisible && main.IsVisible && other.IsVisible && ReferenceEquals(main.Owner, owner)
                && application.Windows.Count == count && backend.DisposeCount == 0;
            owner.Close();
            return (rejected, preserved, backend.DisposeCount, Stopped: !session.Pump());
        });
        await Assert.That(result.rejected).IsTrue();
        await Assert.That(result.preserved).IsTrue();
        await Assert.That(result.DisposeCount).IsEqualTo(1);
        await Assert.That(result.Stopped).IsTrue();
    }

    /// <summary>Policy changes in Closing are rechecked before the host or window state changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosingPolicyChangeDuringDialogIsCheckedBeforeCommit()
    {
        var result = await OnUiThread(static () =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            var window = new Window();
            var application = new Application { MainWindow = window, ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var session = PresentationRuntime.StartExternalApplication(application);
            _ = session.Pump(); // Complete deferred startup before shown-window lifetime assertions.
            var host = (TestHost)window.NativeHost!;
            window.Closing += (_, _) => application.ShutdownMode = ShutdownMode.OnLastWindowClose;
            browser.SetBrowserDialogHandler(_ =>
            {
                window.Close();
                return new(true);
            });
            var rejected = DialogLifetimeMutationIsRejected(backend);
            var preserved = window.IsVisible && host.IsOpen && ReferenceEquals(window.NativeHost, host) && backend.DisposeCount == 0;
            window.Close();
            return (rejected, preserved, backend.DisposeCount, Stopped: !session.Pump());
        });
        await Assert.That(result.rejected).IsTrue();
        await Assert.That(result.preserved).IsTrue();
        await Assert.That(result.DisposeCount).IsEqualTo(1);
        await Assert.That(result.Stopped).IsTrue();
    }

    /// <summary>Policy changes after close commitment defer automatic shutdown until the native pump returns.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosedPolicyChangeDuringDialogWaitsForNativePump()
    {
        var result = await OnUiThread(static () =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            var window = new Window();
            var application = new Application { MainWindow = window, ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var session = PresentationRuntime.StartExternalApplication(application);
            window.Closed += (_, _) => application.ShutdownMode = ShutdownMode.OnLastWindowClose;
            var pumping = false;
            var disposedDuringPump = false;
            var aliveAfterResponse = false;
            Exception? error = null;
            backend.OnDispose = () => disposedDuringPump |= pumping;
            browser.SetBrowserDialogHandler(_ =>
            {
                window.Close();
                return new(true);
            });
            backend.OnPump = () =>
            {
                backend.OnPump = null;
                pumping = true;
                try
                {
                    _ = backend.DialogHandler?.Invoke(new(BrowserDialogKind.Confirm, "test", string.Empty));
                    aliveAfterResponse = backend.DisposeCount == 0;
                }
                catch (Exception caught)
                {
                    error = caught;
                }
                finally
                {
                    pumping = false;
                }
            };
            var stopped = !session.Pump();
            return (error, aliveAfterResponse, disposedDuringPump, stopped, backend.DisposeCount);
        });
        await Assert.That(result.error).IsNull();
        await Assert.That(result.aliveAfterResponse).IsTrue();
        await Assert.That(result.disposedDuringPump).IsFalse();
        await Assert.That(result.stopped).IsTrue();
        await Assert.That(result.DisposeCount).IsEqualTo(1);
    }
}
