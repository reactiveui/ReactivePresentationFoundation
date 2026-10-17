// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <content>Checks that deferred automatic shutdown respects subsequent application lifetime choices.</content>
public sealed partial class TUnitBrowserLifetimeTests
{
    /// <summary>A replacement window or explicit shutdown policy can cancel a deferred close request.</summary>
    /// <param name="openReplacement">Whether to show a new main window instead of selecting explicit shutdown.</param>
    /// <param name="closingMode">The automatic policy chosen by the closed window callback.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, ShutdownMode.OnLastWindowClose)]
    [Arguments(true, ShutdownMode.OnLastWindowClose)]
    [Arguments(true, ShutdownMode.OnMainWindowClose)]
    public async Task DeferredShutdownDuringDialogHonorsLaterLifetimeChoice(bool openReplacement, ShutdownMode closingMode)
    {
        var result = await OnUiThread(() =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            var window = new Window();
            var application = new Application { MainWindow = window, ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var session = PresentationRuntime.StartExternalApplication(application);
            window.Closed += (_, _) => application.ShutdownMode = closingMode;
            browser.SetBrowserDialogHandler(_ =>
            {
                window.Close();
                if (openReplacement)
                {
                    var replacement = new Window();
                    replacement.Show();
                    application.MainWindow = replacement;
                }
                else
                {
                    application.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                }

                return new(true);
            });
            backend.OnPump = () =>
            {
                backend.OnPump = null;
                _ = backend.DialogHandler?.Invoke(new(BrowserDialogKind.Confirm, "test", string.Empty));
            };
            var running = session.Pump();
            var retained = backend.DisposeCount == 0;
            var count = application.Windows.Count;
            application.Shutdown();
            return (running, retained, count, backend.DisposeCount);
        });
        await Assert.That(result.running).IsTrue();
        await Assert.That(result.retained).IsTrue();
        await Assert.That(result.count).IsEqualTo(openReplacement ? 1 : 0);
        await Assert.That(result.DisposeCount).IsEqualTo(1);
    }
}
