// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks real popup creation, inherited browsing context, and independent view ownership.</summary>
[NotInParallel]
public sealed partial class ServoPopupEngineTests
{
    /// <summary>Verifies default policy returns null to scripts without queuing a child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowOpenDefaultPolicyReturnsNullWithoutChild()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static parent =>
        {
            var allowed = parent.AllowNewWindows;
            var script = Evaluate(parent, "window.open('about:blank') === null");
            parent.Pump();
            var taken = parent.TryTakePopup(ViewportSize, ViewportSize, out var child);
            try
            {
                return (Allowed: allowed, Script: script, Taken: taken, ChildWasNull: child is null);
            }
            finally
            {
                child?.Dispose();
            }
        }));
        await Assert.That(result.Allowed).IsFalse();
        await Assert.That(result.Script.Kind).IsEqualTo(ServoScriptValueKind.Boolean);
        await Assert.That(result.Script.Boolean).IsTrue();
        await Assert.That(result.Taken).IsFalse();
        await Assert.That(result.ChildWasNull).IsTrue();
    }

    /// <summary>Verifies synchronous evaluation can create a native child without waiting for adoption.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EvaluateJavaScriptWindowOpenCompletesBeforeAdoption()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static parent =>
        {
            parent.AllowNewWindows = true;
            var opened = Evaluate(parent, "window.popup = window.open('about:blank'); popup !== null");
            using var child = TakePopup(parent);
            WaitForChild(parent, child);
            var childResult = Evaluate(child, "6 * 7");
            return (Opened: opened, Child: childResult, ChildPolicy: child.AllowNewWindows);
        }));
        await Assert.That(result.Opened.Kind).IsEqualTo(ServoScriptValueKind.Boolean);
        await Assert.That(result.Opened.Boolean).IsTrue();
        await Assert.That(result.Child.Kind).IsEqualTo(ServoScriptValueKind.Number);
        await Assert.That(result.Child.Number).IsEqualTo(ExpectedAnswer);
        await Assert.That(result.ChildPolicy).IsFalse();
    }

    /// <summary>Verifies parent and child scripts render into independent owned frames.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdoptedPopupScriptMutationRendersIndependently()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static parent =>
        {
            parent.AllowNewWindows = true;
            _ = Evaluate(parent, OpenPopupScript);
            using var child = TakePopup(parent);
            WaitForChild(parent, child);
            _ = Evaluate(child, "document.title = 'child'; document.body.style.background = '#0000ff'; document.documentElement.style.background = '#0000ff'; true");
            _ = Evaluate(parent, "document.title = 'parent'; true");
            PumpUntil([parent, child], () => Matches(parent, SKColors.Red) && Matches(child, SKColors.Blue));
            var parentFrame = parent.LastFrame ?? throw new InvalidOperationException("The parent frame is missing.");
            var childFrame = child.LastFrame ?? throw new InvalidOperationException("The child frame is missing.");
            return (ParentTitle: Evaluate(parent, DocumentTitleScript).Text, ChildTitle: Evaluate(child, DocumentTitleScript).Text,
                ParentColor: ReadPixel(parentFrame), ChildColor: ReadPixel(childFrame), Distinct: !ReferenceEquals(parentFrame, childFrame));
        }));
        await Assert.That(result.ParentTitle).IsEqualTo("parent");
        await Assert.That(result.ChildTitle).IsEqualTo("child");
        await Assert.That(result.ParentColor).IsEqualTo(SKColors.Red);
        await Assert.That(result.ChildColor).IsEqualTo(SKColors.Blue);
        await Assert.That(result.Distinct).IsTrue();
    }

    /// <summary>Verifies the initial blank child retains its opener and inherited same-origin access.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AboutBlankPopupAdoptionPreservesOpenerAndSameOrigin()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static parent =>
        {
            parent.AllowNewWindows = true;
            _ = Evaluate(parent, "window.marker = 'parent-context'; window.popup = window.open('about:blank'); true");
            using var child = TakePopup(parent);
            WaitForChild(parent, child);
            var context = Evaluate(child, "location.href + '|' + (opener !== null) + '|' + opener.marker");
            var access = Evaluate(child, "opener.document.title = 'written-by-child'; opener.childTouched = true; true");
            return (Context: context.Text, Access: access.Boolean, ParentTitle: Evaluate(parent, "document.title").Text,
                ChildTouched: Evaluate(parent, "childTouched").Boolean);
        }));
        await Assert.That(result.Context).IsEqualTo("about:blank|true|parent-context");
        await Assert.That(result.Access).IsTrue();
        await Assert.That(result.ParentTitle).IsEqualTo("written-by-child");
        await Assert.That(result.ChildTouched).IsTrue();
    }

    /// <summary>Verifies noopener returns null to the caller while creating an independently adoptable child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowOpenNoOpenerReturnsNullAndChildHasNoOpener()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static parent =>
        {
            parent.AllowNewWindows = true;
            var opened = Evaluate(parent, "window.open('about:blank', '_blank', 'noopener') === null");
            using var child = TakePopup(parent);
            WaitForChild(parent, child);
            return (ReturnedNull: opened.Boolean, OpenerNull: Evaluate(child, "opener === null").Boolean);
        }));
        await Assert.That(result.ReturnedNull).IsTrue();
        await Assert.That(result.OpenerNull).IsTrue();
    }

    /// <summary>Verifies a named target reuses its existing context and does not create another queued child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowOpenNamedTargetReusesChildWithoutAnotherPopup()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static parent =>
        {
            parent.AllowNewWindows = true;
            _ = Evaluate(parent, "window.popup = window.open('about:blank', 'rpf-popup'); true");
            using var child = TakePopup(parent);
            WaitForChild(parent, child);
            _ = Evaluate(child, "window.marker = 'existing-child'; true");
            var reused = Evaluate(parent, "window.open('', 'rpf-popup') === popup && popup.marker === 'existing-child'");
            parent.Pump();
            var extra = parent.TryTakePopup(ViewportSize, ViewportSize, out var extraChild);
            try
            {
                return (Reused: reused.Boolean, Extra: extra, Empty: extraChild is null);
            }
            finally
            {
                extraChild?.Dispose();
            }
        }));
        await Assert.That(result.Reused).IsTrue();
        await Assert.That(result.Extra).IsFalse();
        await Assert.That(result.Empty).IsTrue();
    }

    /// <summary>Verifies window.close is observed by Pump and published once through the closure stream.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowCloseAdoptedChildPublishesClosedStateAfterPump()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static parent =>
        {
            parent.AllowNewWindows = true;
            _ = Evaluate(parent, OpenPopupScript);
            using var child = TakePopup(parent);
            WaitForChild(parent, child);
            var observer = new ClosureObserver();
            using var subscription = child.ClosedStates.Subscribe(observer);
            _ = Evaluate(parent, "popup.close(); true");
            var beforePump = child.IsClosed;
            PumpUntil([parent, child], () => child.IsClosed);
            child.Pump();
            return (BeforePump: beforePump, Closed: child.IsClosed, States: observer.States.ToArray(),
                ScriptClosed: Evaluate(parent, "popup.closed").Boolean);
        }));
        await Assert.That(result.BeforePump).IsFalse();
        await Assert.That(result.Closed).IsTrue();
        await Assert.That(result.States.Length).IsEqualTo(ExpectedClosureStates);
        await Assert.That(result.States[0]).IsFalse();
        await Assert.That(result.States[1]).IsTrue();
        await Assert.That(result.ScriptClosed).IsTrue();
    }

    /// <summary>Verifies native closure completes evaluations still awaiting managed delivery.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowCloseCompletesPendingChildEvaluation()
    {
        var trace = new PendingClosureTrace();
        try
        {
            var pending = await ServoEngineThread.InvokeAsync(() => WithFixture(parent =>
            {
                parent.AllowNewWindows = true;
                _ = Evaluate(parent, OpenPopupScript);
                using var child = TakePopup(parent);
                WaitForChild(parent, child);
                trace.Attach(parent, child);
                using var subscription = child.ClosedStates.Subscribe(trace);
                trace.Capture("before-enqueue");
                var evaluation = child.EvaluateJavaScriptAsync("6 * 7");
                trace.SetEvaluation(evaluation);
                try
                {
                    trace.Capture("before-parent-synchronous-close-evaluation");
                    try
                    {
                        _ = Evaluate(parent, "popup.close(); true");
                    }
                    finally
                    {
                        trace.Capture("after-parent-synchronous-close-evaluation");
                    }

                    PumpPendingChildUntilClosed(parent, child, trace);
                    if (!evaluation.IsCompleted)
                    {
                        throw new InvalidOperationException("Native closure left the managed evaluation pending.");
                    }

                    return (Evaluation: evaluation, Closed: child.IsClosed);
                }
                finally
                {
                    trace.Capture("before-child-disposal-and-fixture-cleanup");
                }
            }));
            trace.CaptureTask("after-fixture-cleanup-before-assertions");
            await Assert.That(pending.Closed).IsTrue();
            await Assert.That(async () => await pending.Evaluation).Throws<ObjectDisposedException>();
        }
        catch (Exception error)
        {
            await trace.WriteFailureAsync(error);
            throw;
        }
    }

    /// <summary>Verifies an adopted child continues scripting and rendering after its parent is disposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposeParentAdoptedChildRemainsUsable()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static parent =>
        {
            parent.AllowNewWindows = true;
            _ = Evaluate(parent, "window.open('about:blank'); true");
            using var child = TakePopup(parent);
            WaitForChild(parent, child);
            parent.Dispose();
            var value = Evaluate(child, "document.title = 'surviving-child'; document.body.style.background = '#00ff00'; document.documentElement.style.background = '#00ff00'; document.title");
            PumpUntil([child], () => Matches(child, SKColors.Lime));
            return (Value: value.Text, Closed: child.IsClosed, Color: ReadPixel(child.LastFrame ?? throw new InvalidOperationException("The child frame is missing.")));
        }));
        await Assert.That(result.Value).IsEqualTo("surviving-child");
        await Assert.That(result.Closed).IsFalse();
        await Assert.That(result.Color).IsEqualTo(SKColors.Lime);
    }
}
