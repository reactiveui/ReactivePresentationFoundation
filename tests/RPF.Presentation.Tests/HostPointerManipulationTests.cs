// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that touch contacts on an element that enables manipulation raise the manipulation events with translation, scale and rotation.</summary>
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

    /// <summary>One contact that moves translates the element, and the events come in the order starting, started, delta, completed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OneContactTranslates()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Child.IsManipulationEnabled = true;
            var events = new List<string>();
            var translation = 0.0;
            var total = 0.0;
            host.Root.ManipulationStarting += (_, _) => events.Add("starting");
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
            host.Touch(FirstContact, HostPointerAction.Move, FirstX + Shift, ContactY);
            host.Touch(FirstContact, HostPointerAction.Up, FirstX + Shift, ContactY);
            return (Events: string.Join(",", events), translation, total, Calls: string.Join(",", host.Promotion.Calls));
        });
        await Assert.That(result.Events).IsEqualTo("starting,started,delta,completed");
        await Assert.That(result.translation).IsEqualTo(Shift).Within(Tolerance);
        await Assert.That(result.total).IsEqualTo(Shift).Within(Tolerance);
        await Assert.That(result.Calls).IsEqualTo(string.Empty);
    }

    /// <summary>Two contacts that move together shrink the element; the processor needs the contacts to be at least 20 pixels from their centre.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TwoContactsScale()
    {
        var scale = PenTouchHarness.Run(static host =>
        {
            host.Root.IsManipulationEnabled = true;
            var cumulative = 1.0;
            host.Root.ManipulationDelta += (_, e) => cumulative = e.CumulativeManipulation.Scale.X;
            host.Touch(FirstContact, HostPointerAction.Down, LeftEdge, ContactY);
            host.Touch(SecondContact, HostPointerAction.Down, RightEdge, ContactY);
            for (var step = 1; step <= Spread; step++)
            {
                host.Touch(FirstContact, HostPointerAction.Move, LeftEdge + (step * Step), ContactY);
                host.Touch(SecondContact, HostPointerAction.Move, RightEdge - (step * Step), ContactY);
            }

            host.Touch(SecondContact, HostPointerAction.Up, RightEdge - (Spread * Step), ContactY);
            host.Touch(FirstContact, HostPointerAction.Up, LeftEdge + (Spread * Step), ContactY);
            return cumulative;
        });
        await Assert.That(scale).IsLessThan(MaximumScale);
    }

    /// <summary>A handler of the starting event can cancel the manipulation, which leaves the contact to the mouse promotion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancellingTheStartingEventLeavesTheContactToTheMouse()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Child.IsManipulationEnabled = true;
            var started = false;
            host.Root.ManipulationStarting += static (_, e) => e.Cancel();
            host.Root.ManipulationStarted += (_, _) => started = true;
            host.Touch(FirstContact, HostPointerAction.Down, FirstX, ContactY);
            host.Touch(FirstContact, HostPointerAction.Up, FirstX, ContactY);
            return (started, Calls: string.Join(",", host.Promotion.Calls));
        });
        await Assert.That(result.started).IsFalse();
        await Assert.That(result.Calls).IsEqualTo("down,up");
    }

    /// <summary>An element that does not enable manipulation raises no manipulation events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementsWithoutManipulationRaiseNoEvents()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            var raised = false;
            host.Root.ManipulationStarting += (_, _) => raised = true;
            host.Touch(FirstContact, HostPointerAction.Down, FirstX, ContactY);
            host.Touch(FirstContact, HostPointerAction.Up, FirstX, ContactY);
            return raised;
        });
        await Assert.That(result).IsFalse();
    }
}
