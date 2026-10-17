// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <content>Checks indirect application and direct dispatcher shutdown during dialog responses.</content>
public sealed partial class TUnitBrowserLifetimeTests
{
    /// <summary>Rejects a close that would automatically shut down another presenting browser.</summary>
    /// <param name="mainWindowPolicy">Whether closing the main window triggers shutdown despite another open window.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AutomaticShutdownDuringDialogPreservesWindowBeforeClose(bool mainWindowPolicy)
    {
        var result = await OnUiThread(() =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            var window = new Window();
            var application = new Application { MainWindow = window };
            if (mainWindowPolicy)
            {
                application.ShutdownMode = ShutdownMode.OnMainWindowClose;
            }

            using var session = PresentationRuntime.StartExternalApplication(application);
            _ = session.Pump(); // Complete deferred startup before shown-window lifetime assertions.
            var secondary = mainWindowPolicy ? new Window { Content = browser } : null;
            secondary?.Show();
            var windowCount = application.Windows.Count;
            var host = (TestHost)window.NativeHost!;
            var closing = 0;
            window.Closing += (_, _) => closing++;
            browser.SetBrowserDialogHandler(_ =>
            {
                window.Close();
                return new(true);
            });
            var rejected = DialogLifetimeMutationIsRejected(backend);
            var preserved = window.IsVisible && host.IsOpen && ReferenceEquals(window.NativeHost, host)
                && application.Windows.Count == windowCount && session.Pump();
            var before = backend.DisposeCount;
            var notificationsBefore = closing;
            window.Close();
            return (rejected, preserved, before, notificationsBefore, backend.DisposeCount, closing, Stopped: !session.Pump());
        });
        await Assert.That(result.rejected).IsTrue();
        await Assert.That(result.preserved).IsTrue();
        await Assert.That(result.before).IsEqualTo(0);
        await Assert.That(result.notificationsBefore).IsEqualTo(0);
        await Assert.That(result.DisposeCount).IsEqualTo(1);
        await Assert.That(result.closing).IsEqualTo(1);
        await Assert.That(result.Stopped).IsTrue();
    }

    /// <summary>Rejects direct dispatcher shutdown before flags, queued work, hosts or browsers change.</summary>
    /// <param name="attached">Whether the browser is attached to the main window.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DispatcherShutdownDuringDialogPreservesQueueAndOwner(bool attached)
    {
        var result = await OnUiThread(() =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            var window = new Window { Content = attached ? browser : null };
            using var session = PresentationRuntime.StartExternalApplication(new Application { MainWindow = window, ShutdownMode = ShutdownMode.OnExplicitShutdown });
            _ = session.Pump(); // Complete deferred startup before shown-window lifetime assertions.
            var dispatcher = window.Dispatcher;
            var host = (TestHost)window.NativeHost!;
            var phases = 0;
            dispatcher.ShutdownStarted += (_, _) => phases++;
            dispatcher.ShutdownFinished += (_, _) => phases++;
            var operation = dispatcher.BeginInvoke(static () => { });
            browser.SetBrowserDialogHandler(_ =>
            {
                dispatcher.InvokeShutdown();
                return new(true);
            });
            var rejected = DialogLifetimeMutationIsRejected(backend);
            var preserved = !dispatcher.HasShutdownStarted && !dispatcher.HasShutdownFinished && phases == 0
                && operation.Status == System.Windows.Threading.DispatcherOperationStatus.Pending
                && window.IsVisible && host.IsOpen && backend.DisposeCount == 0;
            dispatcher.InvokeShutdown();
            session.Dispose();
            return (rejected, preserved, dispatcher.HasShutdownFinished, backend.DisposeCount, host.IsOpen, operation.Status);
        });
        await Assert.That(result.rejected).IsTrue();
        await Assert.That(result.preserved).IsTrue();
        await Assert.That(result.HasShutdownFinished).IsTrue();
        await Assert.That(result.DisposeCount).IsEqualTo(1);
        await Assert.That(result.IsOpen).IsFalse();
        await Assert.That(result.Status).IsEqualTo(System.Windows.Threading.DispatcherOperationStatus.Aborted);
    }
}
