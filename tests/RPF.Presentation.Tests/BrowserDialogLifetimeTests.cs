// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <content>Verifies dialog responses protect enclosing presentation lifetimes.</content>
public sealed partial class TUnitBrowserLifetimeTests
{
    /// <summary>The exit code requested while a dialog response is pending.</summary>
    private const int RejectedDialogExitCode = 17;

    /// <summary>The exit code accepted after the dialog response completes.</summary>
    private const int AcceptedDialogExitCode = 23;

    /// <summary>Rejects owner close before notifications, host retirement, or browser disposal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowCloseDuringDialogPreservesOwnerUntilResponse()
    {
        var result = await OnUiThread(static () =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            var window = new Window { Content = browser };
            var application = new Application { MainWindow = window, ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var session = PresentationRuntime.StartExternalApplication(application);
            _ = session.Pump(); // Complete deferred startup before shown-window lifetime assertions.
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
                && application.Windows.Count == 1 && session.Pump();
            var before = backend.DisposeCount;
            var notificationsBefore = closing;
            window.Close();
            return (rejected, preserved, before, notificationsBefore, backend.DisposeCount, closing, window.IsVisible, host.IsOpen);
        });
        await Assert.That(result.rejected).IsTrue();
        await Assert.That(result.preserved).IsTrue();
        await Assert.That(result.before).IsEqualTo(0);
        await Assert.That(result.notificationsBefore).IsEqualTo(0);
        await Assert.That(result.DisposeCount).IsEqualTo(1);
        await Assert.That(result.closing).IsEqualTo(1);
        await Assert.That(result.IsVisible).IsFalse();
        await Assert.That(result.IsOpen).IsFalse();
    }

    /// <summary>Protects every window ancestor of a browser retained in an inactive tab.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AncestorCloseDuringRetainedTabDialogPreservesOwnedWindows()
    {
        var result = await OnUiThread(static () =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            var ancestor = new Window();
            using var session = PresentationRuntime.StartExternalApplication(new Application { MainWindow = ancestor, ShutdownMode = ShutdownMode.OnExplicitShutdown });
            _ = session.Pump(); // Complete deferred startup before shown-window lifetime assertions.
            var parent = new Window { Owner = ancestor };
            parent.Show();
            var tabs = new TabControl { RetainsContent = true };
            _ = tabs.Items.Add(new TabItem { Content = browser });
            _ = tabs.Items.Add(new TabItem { Content = new Border() });
            var owner = new Window { Owner = parent, Content = tabs };
            owner.Show();
            _ = session.Pump();
            tabs.SelectedIndex = 1;
            var closing = 0;
            ancestor.Closing += (_, _) => closing++;
            browser.SetBrowserDialogHandler(_ =>
            {
                ancestor.Close();
                return new(true);
            });
            var rejected = DialogLifetimeMutationIsRejected(backend);
            var preserved = ancestor.IsVisible && parent.IsVisible && owner.IsVisible
                && ReferenceEquals(parent.Owner, ancestor) && ReferenceEquals(owner.Owner, parent);
            var before = backend.DisposeCount;
            var notificationsBefore = closing;
            ancestor.Close();
            return (rejected, preserved, before, notificationsBefore, backend.DisposeCount, parent.IsVisible, OwnerVisible: owner.IsVisible);
        });
        await Assert.That(result.rejected).IsTrue();
        await Assert.That(result.preserved).IsTrue();
        await Assert.That(result.before).IsEqualTo(0);
        await Assert.That(result.notificationsBefore).IsEqualTo(0);
        await Assert.That(result.DisposeCount).IsEqualTo(1);
        await Assert.That(result.IsVisible).IsFalse();
        await Assert.That(result.OwnerVisible).IsFalse();
    }

    /// <summary>Application shutdown preserves its state and exit code while any browser responds.</summary>
    /// <param name="attached">Whether the presenting browser belongs to the main window.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ApplicationShutdownDuringDialogPreservesStateUntilResponse(bool attached)
    {
        var result = await OnUiThread(() =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            var window = new Window { Content = attached ? browser : null };
            var application = new Application { MainWindow = window, ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var session = PresentationRuntime.StartExternalApplication(application);
            _ = session.Pump(); // Complete deferred startup before shown-window lifetime assertions.
            var host = (TestHost)window.NativeHost!;
            var closing = 0;
            window.Closing += (_, _) => closing++;
            browser.SetBrowserDialogHandler(_ =>
            {
                application.Shutdown(RejectedDialogExitCode);
                return new(true);
            });
            var rejected = DialogLifetimeMutationIsRejected(backend);
            var preserved = session.Pump() && session.ExitCode == 0 && application.Windows.Count == 1
                && window.IsVisible && host.IsOpen && ReferenceEquals(window.NativeHost, host);
            var before = backend.DisposeCount;
            var notificationsBefore = closing;
            application.Shutdown(AcceptedDialogExitCode);
            return (rejected, preserved, before, notificationsBefore, backend.DisposeCount, Stopped: !session.Pump(), session.ExitCode, window.IsVisible, host.IsOpen);
        });
        await Assert.That(result.rejected).IsTrue();
        await Assert.That(result.preserved).IsTrue();
        await Assert.That(result.before).IsEqualTo(0);
        await Assert.That(result.notificationsBefore).IsEqualTo(0);
        await Assert.That(result.DisposeCount).IsEqualTo(1);
        await Assert.That(result.Stopped).IsTrue();
        await Assert.That(result.ExitCode).IsEqualTo(AcceptedDialogExitCode);
        await Assert.That(result.IsVisible).IsFalse();
        await Assert.That(result.IsOpen).IsFalse();
    }

    /// <summary>Session rejection keeps unattached views and shared runtimes available for later cleanup.</summary>
    /// <param name="dispose">Whether the callback disposes instead of shutting down the session.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SessionShutdownDuringUnattachedDialogPreservesViewsAndRuntime(bool dispose)
    {
        var result = await OnUiThread(() =>
        {
            using var browser = new WebBrowser();
            using var sibling = new WebBrowser();
            using var added = new WebBrowser();
            var backend = new TestBrowserBackend();
            var runtime = new TestRuntime();
            var siblingBackend = new RuntimeBrowserBackend { RuntimeLifetime = runtime };
            browser.AttachBackend(backend);
            sibling.AttachBackend(siblingBackend);
            var window = new Window();
            using var session = PresentationRuntime.StartExternalApplication(new Application { MainWindow = window, ShutdownMode = ShutdownMode.OnExplicitShutdown });
            _ = session.Pump(); // Complete deferred startup before shown-window lifetime assertions.
            browser.SetBrowserDialogHandler(_ =>
            {
                if (dispose)
                {
                    session.Dispose();
                }
                else
                {
                    session.Shutdown(RejectedDialogExitCode);
                }

                return new(true);
            });
            var rejected = DialogLifetimeMutationIsRejected(backend);
            var preserved = backend.DisposeCount == 0 && siblingBackend.DisposeCount == 0 && runtime.ShutdownCount == 0
                && window.IsVisible && session.ExitCode == 0 && session.Pump();
            var addedBackend = new TestBrowserBackend();
            added.AttachBackend(addedBackend);
            session.Shutdown(AcceptedDialogExitCode);
            return (rejected, preserved, backend.DisposeCount, Sibling: siblingBackend.DisposeCount, Added: addedBackend.DisposeCount,
                runtime.ShutdownCount, session.ExitCode, Stopped: !session.Pump());
        });
        await Assert.That(result.rejected).IsTrue();
        await Assert.That(result.preserved).IsTrue();
        await Assert.That(result.DisposeCount).IsEqualTo(1);
        await Assert.That(result.Sibling).IsEqualTo(1);
        await Assert.That(result.Added).IsEqualTo(1);
        await Assert.That(result.ShutdownCount).IsEqualTo(1);
        await Assert.That(result.ExitCode).IsEqualTo(AcceptedDialogExitCode);
        await Assert.That(result.Stopped).IsTrue();
    }

    /// <summary>Dialog presentation permits unrelated and privately owned response windows to close.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OtherWindowCloseDuringDialogAllowsUnrelatedAndOwnedResponseWindows()
    {
        var result = await OnUiThread(static () =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            var owner = new Window { Content = browser };
            using var session = PresentationRuntime.StartExternalApplication(new Application { MainWindow = owner, ShutdownMode = ShutdownMode.OnExplicitShutdown });
            _ = session.Pump(); // Complete deferred startup before shown-window lifetime assertions.
            var unrelated = new Window();
            unrelated.Show();
            var responseWindow = new Window { Owner = owner };
            responseWindow.Show();
            var unrelatedHost = (TestHost)unrelated.NativeHost!;
            var responseHost = (TestHost)responseWindow.NativeHost!;
            browser.SetBrowserDialogHandler(_ =>
            {
                responseWindow.Close();
                unrelated.Close();
                return new(true);
            });
            var response = backend.DialogHandler?.Invoke(new(BrowserDialogKind.Confirm, "test", string.Empty))
                ?? throw new InvalidOperationException("The dialog handler is missing.");
            var preserved = owner.IsVisible && backend.DisposeCount == 0;
            return (response.Accepted, preserved, unrelated.IsVisible, ResponseVisible: responseWindow.IsVisible, unrelatedHost.IsOpen, ResponseOpen: responseHost.IsOpen);
        });
        await Assert.That(result.Accepted).IsTrue();
        await Assert.That(result.preserved).IsTrue();
        await Assert.That(result.IsVisible).IsFalse();
        await Assert.That(result.ResponseVisible).IsFalse();
        await Assert.That(result.IsOpen).IsFalse();
        await Assert.That(result.ResponseOpen).IsFalse();
    }

    /// <summary>Invokes the composed frontend callback and records the lifetime preflight rejection.</summary>
    /// <param name="backend">The backend retaining the composed callback.</param>
    /// <returns>Whether the callback rejected its lifetime mutation.</returns>
    private static bool DialogLifetimeMutationIsRejected(TestBrowserBackend backend)
    {
        try
        {
            _ = backend.DialogHandler?.Invoke(new(BrowserDialogKind.Confirm, "test", string.Empty));
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }
}
