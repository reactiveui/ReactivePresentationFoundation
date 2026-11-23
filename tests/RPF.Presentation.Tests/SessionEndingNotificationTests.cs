// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the end of the session that a platform host reports reaches the handlers of <c>Application.SessionEnding</c>.</summary>
[NotInParallel]
public sealed class SessionEndingNotificationTests
{
    /// <summary>Verifies a platform host that reports the end of the session raises the event with the reason, and the application shuts down when no handler cancels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReportedSessionEndRaisesTheEventAndShutsTheApplicationDown()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var window = new Window();
            var application = new RecordingApplication(cancel: false) { MainWindow = window };
            using var session = PresentationRuntime.StartExternalApplication(application);
            var running = session.Pump();
            var allowed = PresentationRuntime.NotifySessionEnding(ReasonSessionEnding.Logoff);
            return (Running: running, Allowed: allowed, Reasons: application.Reasons.ToArray(), Visible: window.IsVisible);
        });

        await Assert.That(result.Allowed).IsTrue();
        await Assert.That(result.Running).IsTrue();
        await Assert.That(result.Reasons.Length).IsEqualTo(1);
        await Assert.That(result.Reasons[0]).IsEqualTo(ReasonSessionEnding.Logoff);
        await Assert.That(result.Visible).IsFalse();
    }

    /// <summary>Verifies a handler can cancel the end of the session, which leaves the application running.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandlerCancelsTheEndOfTheSession()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var window = new Window();
            var application = new RecordingApplication(cancel: true) { MainWindow = window };
            using var session = PresentationRuntime.StartExternalApplication(application);
            var running = session.Pump();
            var allowed = PresentationRuntime.NotifySessionEnding(ReasonSessionEnding.Shutdown);
            var visible = window.IsVisible;
            session.Shutdown(0);
            return (Running: running, Allowed: allowed, Reasons: application.Reasons.ToArray(), Visible: visible);
        });

        await Assert.That(result.Allowed).IsFalse();
        await Assert.That(result.Running).IsTrue();
        await Assert.That(result.Reasons.Length).IsEqualTo(1);
        await Assert.That(result.Reasons[0]).IsEqualTo(ReasonSessionEnding.Shutdown);
        await Assert.That(result.Visible).IsTrue();
    }

    /// <summary>Verifies handlers added with the event run, and the event data carries the reason.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EventHandlersReceiveTheReason()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var application = new Application { MainWindow = new() };
            var reasons = new List<ReasonSessionEnding>();
            SessionEndingCancelEventHandler handler = (_, e) =>
            {
                reasons.Add(e.ReasonSessionEnding);
                e.Cancel = true;
            };
            application.SessionEnding += handler;
            using var session = PresentationRuntime.StartExternalApplication(application);
            var running = session.Pump();
            var allowed = PresentationRuntime.NotifySessionEnding(ReasonSessionEnding.Shutdown);
            application.SessionEnding -= handler;
            session.Shutdown(0);
            return (Running: running, Allowed: allowed, Reasons: reasons.ToArray());
        });

        await Assert.That(result.Allowed).IsFalse();
        await Assert.That(result.Running).IsTrue();
        await Assert.That(result.Reasons.Length).IsEqualTo(1);
        await Assert.That(result.Reasons[0]).IsEqualTo(ReasonSessionEnding.Shutdown);
    }

    /// <summary>Verifies a session may end when there is no application to ask.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SessionEndsWithoutAnApplication()
    {
        var allowed = await PopupTests.OnUiThread(static _ => PresentationRuntime.NotifySessionEnding(ReasonSessionEnding.Logoff));

        await Assert.That(allowed).IsTrue();
    }

    /// <summary>An application that records the reason of the session ending and may cancel it.</summary>
    /// <param name="cancel">Whether the application cancels the end of the session.</param>
    private sealed class RecordingApplication(bool cancel) : Application
    {
        /// <summary>Gets the reasons of the sessions that were ending.</summary>
        internal List<ReasonSessionEnding> Reasons { get; } = [];

        /// <inheritdoc/>
        protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
        {
            Reasons.Add(e.ReasonSessionEnding);
            e.Cancel = cancel;
            base.OnSessionEnding(e);
        }
    }
}
