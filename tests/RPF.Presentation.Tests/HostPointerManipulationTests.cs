// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies that touch contacts on an element that enables manipulation raise the manipulation events with translation, scale and rotation,
/// and that the contacts are promoted to the mouse only when the manipulation does not take them.
/// </summary>
[NotInParallel]
public sealed class HostPointerManipulationTests
{
    /// <summary>The horizontal position of the first contact.</summary>
    private const double FirstX = 20;

    /// <summary>The horizontal position of the second contact.</summary>
    private const double SecondX = 40;

    /// <summary>The vertical position of the contacts.</summary>
    private const double ContactY = 25;

    /// <summary>The distance the first contact moves in the translation test.</summary>
    private const double Shift = 10;

    /// <summary>The distance the contacts move apart on each side in the scale test.</summary>
    private const int Spread = 10;

    /// <summary>The identifier of the first contact.</summary>
    private const int FirstContact = 1;

    /// <summary>The identifier of the second contact.</summary>
    private const int SecondContact = 2;

    /// <summary>The scale the contacts that move together have to stay under; the processor smooths the scale over several reports.</summary>
    private const double MaximumScale = 0.9;

    /// <summary>The horizontal position of the first contact of the scale test.</summary>
    private const double LeftEdge = 5;

    /// <summary>The horizontal position of the second contact of the scale test.</summary>
    private const double RightEdge = 95;

    /// <summary>The distance each contact moves in one step of the scale test.</summary>
    private const double Step = 2;

    /// <summary>The tolerance of the comparisons of computed values.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The name of the starting event in the log.</summary>
    private const string StartingName = "starting";

    /// <summary>One contact that moves translates the element, and the events come in the order starting, started, delta, completed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OneContactTranslates()
    {
        var result = await PenTouchHarness.RunInWindow(static host =>
        {
            host.Child.IsManipulationEnabled = true;
            var events = new List<string>();
            var translation = 0.0;
            var total = 0.0;
            host.Root.ManipulationStarting += (_, _) => events.Add(StartingName);
            host.Root.ManipulationStarted += (_, _) => events.Add("started");
            host.Root.ManipulationDelta += (_, e) =>
            {
                events.Add("delta");
                translation += e.DeltaManipulation.Translation.X;
            };
            host.Root.ManipulationCompleted += (_, e) =>
            {
                events.Add("completed");
                total = e.TotalManipulation.Translation.X;
            };
            host.Touch(FirstContact, HostPointerAction.Down, FirstX, ContactY);
            host.ManipulationFrames(1);
            host.Touch(FirstContact, HostPointerAction.Move, FirstX + Shift, ContactY);
            host.ManipulationFrames(1);
            host.Touch(FirstContact, HostPointerAction.Up, FirstX + Shift, ContactY);
            return (Events: string.Join(",", events), translation, total, Calls: string.Join(",", host.Promotion.Calls));
        });
        await Assert.That(result.Events.StartsWith("starting,started,delta", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Events.EndsWith("completed", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.translation).IsEqualTo(Shift).Within(Tolerance);
        await Assert.That(result.total).IsEqualTo(Shift).Within(Tolerance);
        await Assert.That(result.Calls).IsEqualTo(string.Empty);
    }

    /// <summary>Two contacts that move together shrink the element; the processor needs the contacts to be at least 20 pixels from their centre.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TwoContactsScale()
    {
        var scale = await PenTouchHarness.RunInWindow(static host =>
        {
            host.Root.IsManipulationEnabled = true;
            var cumulative = 1.0;
            host.Root.ManipulationDelta += (_, e) => cumulative = e.CumulativeManipulation.Scale.X;
            host.Touch(FirstContact, HostPointerAction.Down, LeftEdge, ContactY);
            host.Touch(SecondContact, HostPointerAction.Down, RightEdge, ContactY);
            host.ManipulationFrames(1);
            for (var step = 1; step <= Spread; step++)
            {
                host.Touch(FirstContact, HostPointerAction.Move, LeftEdge + (step * Step), ContactY);
                host.Touch(SecondContact, HostPointerAction.Move, RightEdge - (step * Step), ContactY);
                host.ManipulationFrames(1);
            }

            host.Touch(SecondContact, HostPointerAction.Up, RightEdge - (Spread * Step), ContactY);
            host.Touch(FirstContact, HostPointerAction.Up, LeftEdge + (Spread * Step), ContactY);
            return cumulative;
        });
        await Assert.That(scale).IsLessThan(MaximumScale);
    }

    /// <summary>A touch down on an element that enables manipulation is not promoted to the mouse, and the contact is captured to the element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATouchDownOnAManipulationElementIsNotPromoted()
    {
        var result = await PenTouchHarness.RunInWindow(static host =>
        {
            host.Child.IsManipulationEnabled = true;
            host.Touch(FirstContact, HostPointerAction.Down, FirstX, ContactY);
            var downCalls = string.Join(",", host.Promotion.Calls);
            var captured = host.Child.AreAnyTouchesCaptured;
            var active = Manipulation.IsManipulationActive(host.Child);
            host.Touch(FirstContact, HostPointerAction.Move, FirstX + Shift, ContactY);
            var moveCalls = string.Join(",", host.Promotion.Calls);
            host.Touch(FirstContact, HostPointerAction.Up, FirstX + Shift, ContactY);
            return (downCalls, captured, active, moveCalls, Log: host.Joined());
        });
        await Assert.That(result.downCalls).IsEqualTo(string.Empty);
        await Assert.That(result.captured).IsTrue();
        await Assert.That(result.active).IsFalse();
        await Assert.That(result.moveCalls).IsEqualTo(string.Empty);
        await Assert.That(result.Log.Contains("child:GotTouchCapture", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Log.Contains("child:LostTouchCapture", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>A handler of the starting event can cancel the manipulation, which promotes the contact to the mouse from that moment on.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancellingTheStartingEventPromotesTheContactToTheMouse()
    {
        var result = await PenTouchHarness.RunInWindow(static host =>
        {
            host.Child.IsManipulationEnabled = true;
            var started = false;
            host.Root.ManipulationStarting += static (_, e) => e.Cancel();
            host.Root.ManipulationStarted += (_, _) => started = true;
            host.Touch(FirstContact, HostPointerAction.Down, FirstX, ContactY);
            var beforeFrame = string.Join(",", host.Promotion.Calls);
            host.ManipulationFrames(1);
            var afterFrame = string.Join(",", host.Promotion.Calls);
            host.Touch(FirstContact, HostPointerAction.Move, FirstX + Shift, ContactY);
            host.Touch(FirstContact, HostPointerAction.Up, FirstX + Shift, ContactY);
            return (started, beforeFrame, afterFrame, Calls: string.Join(",", host.Promotion.Calls));
        });
        await Assert.That(result.started).IsFalse();
        await Assert.That(result.beforeFrame).IsEqualTo(string.Empty);
        await Assert.That(result.afterFrame).IsEqualTo("down");
        await Assert.That(result.Calls).IsEqualTo("down,move,up");
    }

    /// <summary>A tap that ends before the manipulation started completes it without starting, which promotes the press and the release to the mouse.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATapThatEndsBeforeTheManipulationStartedIsPromoted()
    {
        var result = await PenTouchHarness.RunInWindow(static host =>
        {
            host.Child.IsManipulationEnabled = true;
            var started = false;
            host.Root.ManipulationStarted += (_, _) => started = true;
            host.Touch(FirstContact, HostPointerAction.Down, FirstX, ContactY);
            host.Touch(FirstContact, HostPointerAction.Up, FirstX, ContactY);
            return (started, Calls: string.Join(",", host.Promotion.Calls), Active: Manipulation.IsManipulationActive(host.Child));
        });
        await Assert.That(result.started).IsFalse();
        await Assert.That(result.Calls).IsEqualTo("down,up");
        await Assert.That(result.Active).IsFalse();
    }

    /// <summary>A handler that cancels the manipulation in a delta event promotes the contact to the mouse from there on.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancellingTheManipulationInADeltaPromotesTheContact()
    {
        var calls = await PenTouchHarness.RunInWindow(static host =>
        {
            host.Child.IsManipulationEnabled = true;
            host.Root.ManipulationDelta += static (_, e) => e.Cancel();
            host.Touch(FirstContact, HostPointerAction.Down, FirstX, ContactY);
            host.ManipulationFrames(1);
            host.Touch(FirstContact, HostPointerAction.Move, FirstX + Shift, ContactY);
            host.ManipulationFrames(1);
            host.Touch(FirstContact, HostPointerAction.Move, FirstX + Shift + Shift, ContactY);
            host.Touch(FirstContact, HostPointerAction.Up, FirstX + Shift + Shift, ContactY);
            return string.Join(",", host.Promotion.Calls);
        });
        await Assert.That(calls.StartsWith("down", StringComparison.Ordinal)).IsTrue();
        await Assert.That(calls.EndsWith("up", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>An element that does not enable manipulation raises no manipulation events and its contacts are promoted as before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementsWithoutManipulationRaiseNoEvents()
    {
        var result = await PenTouchHarness.RunInWindow(static host =>
        {
            var raised = false;
            host.Root.ManipulationStarting += (_, _) => raised = true;
            host.Touch(FirstContact, HostPointerAction.Down, FirstX, ContactY);
            host.ManipulationFrames(1);
            host.Touch(FirstContact, HostPointerAction.Up, FirstX, ContactY);
            return (raised, Calls: string.Join(",", host.Promotion.Calls));
        });
        await Assert.That(result.raised).IsFalse();
        await Assert.That(result.Calls).IsEqualTo("down,up");
    }

    /// <summary>A second contact on the same element joins the manipulation and is not promoted either.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASecondContactJoinsTheManipulation()
    {
        var result = await PenTouchHarness.RunInWindow(static host =>
        {
            host.Child.IsManipulationEnabled = true;
            host.Touch(FirstContact, HostPointerAction.Down, FirstX, ContactY);
            host.Touch(SecondContact, HostPointerAction.Down, SecondX, ContactY);
            var count = 0;
            host.Root.ManipulationStarting += (_, e) =>
            {
                foreach (var manipulator in e.Manipulators)
                {
                    count += manipulator.Id > 0 ? 1 : 0;
                }
            };
            host.ManipulationFrames(1);
            host.Touch(SecondContact, HostPointerAction.Up, SecondX, ContactY);
            host.Touch(FirstContact, HostPointerAction.Up, FirstX, ContactY);
            return (count, Calls: string.Join(",", host.Promotion.Calls));
        });
        await Assert.That(result.count).IsEqualTo(SecondContact);
        await Assert.That(result.Calls).IsEqualTo(string.Empty);
    }
}
