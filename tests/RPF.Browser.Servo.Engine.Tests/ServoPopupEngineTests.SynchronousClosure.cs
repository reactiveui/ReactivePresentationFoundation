// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <content>Checks native popup closure during synchronous owner-loop evaluation.</content>
public sealed partial class ServoPopupEngineTests
{
    /// <summary>Tests the opener's view of the child closure state.</summary>
    private const string PopupClosedScript = "popup.closed";

    /// <summary>Tests continued script execution in the opener.</summary>
    private const string ParentAnswerScript = "6 * 7";

    /// <summary>Queued input observes child closure without terminating its parent browser.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InputAfterNativePopupClosurePublishesClosureAndPreservesParent()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static parent =>
        {
            parent.AllowNewWindows = true;
            _ = Evaluate(parent, OpenPopupScript);
            var child = TakePopup(parent);
            using var backend = new ServoBrowserBackend(child);
            WaitForChild(parent, child);
            _ = Evaluate(parent, "popup.close(); true");
            PumpUntil([parent], () => Evaluate(parent, PopupClosedScript).Boolean);
            var beforeInput = child.IsClosed;
            backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Moved, new(1, 1), 0));
            backend.SetFocus(false);
            var textAccepted = backend.SendText("ignored");
            return (BeforeInput: beforeInput, Closed: child.IsClosed, TextAccepted: textAccepted,
                ParentValue: Evaluate(parent, ParentAnswerScript).Number);
        }));
        await Assert.That(result.BeforeInput).IsFalse();
        await Assert.That(result.Closed).IsTrue();
        await Assert.That(result.TextAccepted).IsFalse();
        await Assert.That(result.ParentValue).IsEqualTo(ExpectedAnswer);
    }

    /// <summary>Verifies a self-closing synchronous evaluation publishes closure and releases its opener.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EvaluateJavaScriptSelfClosingPopupPublishesClosureAndPreservesParent()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static parent =>
        {
            parent.AllowNewWindows = true;
            _ = Evaluate(parent, OpenPopupScript);
            using var child = TakePopup(parent);
            WaitForChild(parent, child);
            var observer = new ClosureObserver();
            using var subscription = child.ClosedStates.Subscribe(observer);
            ObjectDisposedException? failure = null;
            try
            {
                _ = Evaluate(child, "window.close()");
            }
            catch (ObjectDisposedException error)
            {
                failure = error;
            }

            var closedOnReturn = child.IsClosed;
            child.Pump();
            return (Failure: failure, ClosedOnReturn: closedOnReturn, States: observer.States.ToArray(),
                ScriptClosed: Evaluate(parent, PopupClosedScript).Boolean, ParentValue: Evaluate(parent, ParentAnswerScript).Number);
        }));
        await Assert.That(result.Failure).IsNotNull();
        await Assert.That(result.ClosedOnReturn).IsTrue();
        await Assert.That(result.States.Length).IsEqualTo(ExpectedClosureStates);
        await Assert.That(result.States[0]).IsFalse();
        await Assert.That(result.States[1]).IsTrue();
        await Assert.That(result.ScriptClosed).IsTrue();
        await Assert.That(result.ParentValue).IsEqualTo(ExpectedAnswer);
    }

    /// <summary>Verifies the public invocation path observes self-closure before returning to its caller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvokeScriptSelfClosingPopupPublishesClosureAndPreservesParent()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithPublicDialogBrowser(static parent =>
        {
            parent.SetBrowserNewWindowPolicy(true);
            _ = parent.InvokeScript("eval", [OpenPopupScript]);
            using var child = TakePublicPopup(parent);
            WaitForPublicPopup(parent, child);
            var observer = new ClosureObserver();
            using var subscription = child.ObserveBrowserClosure().Subscribe(observer);
            ObjectDisposedException? failure = null;
            try
            {
                _ = child.InvokeScript("eval", ["window.close()"]);
            }
            catch (ObjectDisposedException error)
            {
                failure = error;
            }

            var closedOnReturn = child.GetBrowserClosedState();
            child.PumpBrowser();
            return (Failure: failure, ClosedOnReturn: closedOnReturn, States: observer.States.ToArray(),
                ScriptClosed: parent.InvokeScript("eval", [PopupClosedScript]), ParentValue: parent.InvokeScript("eval", [ParentAnswerScript]));
        }));
        await Assert.That(result.Failure).IsNotNull();
        await Assert.That(result.ClosedOnReturn).IsTrue();
        await Assert.That(result.States.Length).IsEqualTo(ExpectedClosureStates);
        await Assert.That(result.States[0]).IsFalse();
        await Assert.That(result.States[1]).IsTrue();
        await Assert.That(result.ScriptClosed is true).IsTrue();
        await Assert.That(result.ParentValue).IsEqualTo((double)ExpectedAnswer);
    }

    /// <summary>Adopts a real child through the public frontend on its owner thread.</summary>
    /// <param name="parent">The public browser retaining the popup queue.</param>
    /// <returns>The independently owned public child.</returns>
    private static System.Windows.Controls.WebBrowser TakePublicPopup(System.Windows.Controls.WebBrowser parent)
    {
        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started).TotalMilliseconds < TimeoutMilliseconds)
        {
            parent.PumpBrowser();
            if (parent.TryTakeBrowserPopup(ViewportSize, ViewportSize, out var child))
            {
                return child;
            }
        }

        throw new TimeoutException("The public browser popup was not available for adoption.");
    }

    /// <summary>Progresses the inherited child document before invoking its public script path.</summary>
    /// <param name="parent">The opener browser.</param>
    /// <param name="child">The adopted child browser.</param>
    private static void WaitForPublicPopup(System.Windows.Controls.WebBrowser parent, System.Windows.Controls.WebBrowser child)
    {
        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started).TotalMilliseconds < TimeoutMilliseconds)
        {
            parent.PumpBrowser();
            child.PumpBrowser();
            if (child.GetBrowserFrame() is not null && child.InvokeScript("eval", ["document.readyState === 'complete' && document.body !== null"]) is true)
            {
                return;
            }
        }

        throw new TimeoutException("The public browser popup document did not become ready.");
    }
}
