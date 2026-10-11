// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the events of a manipulation, its inertia and its boundary feedback, as the port of the WPF manipulation logic raises them.</summary>
[NotInParallel]
public sealed class ManipulationEventsTests
{
    /// <summary>The name of the started event in the log.</summary>
    private const string StartedName = "started";

    /// <summary>The name of the completed event in the log.</summary>
    private const string CompletedName = "completed";

    /// <summary>The name of the inertial completed event in the log.</summary>
    private const string InertiaCompletedName = "inertia-completed";

    /// <summary>The name of the inertia starting event in the log.</summary>
    private const string InertiaStartingName = "inertia-starting";

    /// <summary>The identifier of the first manipulator.</summary>
    private const int FirstId = 1;

    /// <summary>The identifier of the second manipulator.</summary>
    private const int SecondId = 2;

    /// <summary>The number of frames that nothing happens in.</summary>
    private const int IdleFrames = 2;

    /// <summary>The number of boundary feedback events the test expects at least: the report and its end.</summary>
    private const int MinimumFeedbackEvents = 2;

    /// <summary>The start of the first manipulator.</summary>
    private const double Start = 10;

    /// <summary>The distance the first manipulator moves.</summary>
    private const double Distance = 20;

    /// <summary>The distance of the second move in the boundary feedback test.</summary>
    private const double FarDistance = 40;

    /// <summary>The deceleration of the inertia in device independent pixels per square millisecond.</summary>
    private const double Deceleration = 0.01;

    /// <summary>The number of frames that is more than inertia needs to stop.</summary>
    private const int MaximumInertiaFrames = 1000;

    /// <summary>The tolerance of the comparisons of computed values.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The unused translation the boundary feedback test reports.</summary>
    private const double Unused = 5;

    /// <summary>The events of a manipulation come in the order starting, started, delta, inertia starting, completed, and the total is the distance moved.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASimpleManipulationRaisesTheEventsInOrder()
    {
        var result = await ManipulationHarness.Run(static host =>
        {
            var total = 0.0;
            var origin = default(Point);
            host.Element.ManipulationCompleted += (_, e) =>
            {
                total = e.TotalManipulation.Translation.X;
                origin = e.ManipulationOrigin;
            };
            var manipulator = ManipulationHarness.Manipulator(FirstId, Start, Start);
            Manipulation.AddManipulator(host.Element, manipulator);
            host.Frames(1);
            manipulator.MoveTo(Start + Distance, Start);
            host.Frames(1);
            Manipulation.RemoveManipulator(host.Element, manipulator);
            return (Log: host.Joined(), total, origin, Active: Manipulation.IsManipulationActive(host.Element));
        });
        await Assert.That(result.Log.StartsWith("starting,started", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Log.Contains(",delta", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Log.EndsWith("inertia-starting,completed", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.total).IsEqualTo(Distance).Within(Tolerance);
        await Assert.That(result.origin.Y).IsEqualTo(Start).Within(Tolerance);
        await Assert.That(result.Active).IsFalse();
    }

    /// <summary>A handler that cancels the starting event stops the manipulation and tells the manipulators that it was cancelled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancellingTheStartingEventTellsTheManipulators()
    {
        var result = await ManipulationHarness.Run(static host =>
        {
            host.Element.ManipulationStarting += static (_, e) => e.Cancel();
            var manipulator = ManipulationHarness.Manipulator(FirstId, Start, Start);
            Manipulation.AddManipulator(host.Element, manipulator);
            host.Frames(1);
            return (Log: host.Joined(), manipulator.EndedCount, manipulator.LastCancel, Active: Manipulation.IsManipulationActive(host.Element));
        });
        await Assert.That(result.Log).IsEqualTo("starting");
        await Assert.That(result.EndedCount).IsEqualTo(1);
        await Assert.That(result.LastCancel).IsTrue();
        await Assert.That(result.Active).IsFalse();
    }

    /// <summary>The mode none lets no manipulation start.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheModeNoneStartsNoManipulation()
    {
        var result = await ManipulationHarness.Run(static host =>
        {
            host.Element.ManipulationStarting += static (_, e) => e.Mode = ManipulationModes.None;
            var manipulator = ManipulationHarness.Manipulator(FirstId, Start, Start);
            Manipulation.AddManipulator(host.Element, manipulator);
            host.Frames(IdleFrames);
            var active = Manipulation.IsManipulationActive(host.Element);
            Manipulation.RemoveManipulator(host.Element, manipulator);
            return (active, Log: host.Joined());
        });
        await Assert.That(result.active).IsFalse();
        await Assert.That(result.Log.Contains(StartedName, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A mode that is not a combination of the manipulation modes is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnInvalidModeIsRejected()
    {
        var thrown = await ManipulationHarness.Run(static host =>
        {
            var rejected = false;
            host.Element.ManipulationStarting += (_, e) =>
            {
                try
                {
                    e.Mode = (ManipulationModes)0x100;
                }
                catch (ArgumentException)
                {
                    rejected = true;
                }

                _ = e.Cancel();
            };
            Manipulation.AddManipulator(host.Element, ManipulationHarness.Manipulator(FirstId, Start, Start));
            host.Frames(1);
            return rejected;
        });
        await Assert.That(thrown).IsTrue();
    }

    /// <summary>When single touch is disabled one manipulator does not start the manipulation, and a second one does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutSingleTouchTheSecondManipulatorStartsTheManipulation()
    {
        var result = await ManipulationHarness.Run(static host =>
        {
            host.Element.ManipulationStarting += static (_, e) => e.IsSingleTouchEnabled = false;
            var first = ManipulationHarness.Manipulator(FirstId, Start, Start);
            var second = ManipulationHarness.Manipulator(SecondId, Start + Distance, Start);
            Manipulation.AddManipulator(host.Element, first);
            host.Frames(1);
            var startedWithOne = host.Joined().Contains(StartedName, StringComparison.Ordinal);
            Manipulation.AddManipulator(host.Element, second);
            host.Frames(1);
            var startedWithTwo = host.Joined().Contains(StartedName, StringComparison.Ordinal);
            Manipulation.RemoveManipulator(host.Element, first);
            Manipulation.RemoveManipulator(host.Element, second);
            return (startedWithOne, startedWithTwo);
        });
        await Assert.That(result.startedWithOne).IsFalse();
        await Assert.That(result.startedWithTwo).IsTrue();
    }

    /// <summary>The starting mode limits the manipulation: with only horizontal translation the vertical movement is not part of the total.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheStartingModeLimitsTheManipulation()
    {
        var total = await ManipulationHarness.Run(static host =>
        {
            host.Element.ManipulationStarting += static (_, e) => e.Mode = ManipulationModes.TranslateX;
            var translation = default(Vector);
            host.Element.ManipulationCompleted += (_, e) => translation = e.TotalManipulation.Translation;
            var manipulator = ManipulationHarness.Manipulator(FirstId, Start, Start);
            Manipulation.AddManipulator(host.Element, manipulator);
            host.Frames(1);
            manipulator.MoveTo(Start + Distance, Start + Distance);
            host.Frames(1);
            Manipulation.RemoveManipulator(host.Element, manipulator);
            return translation;
        });
        await Assert.That(total.X).IsEqualTo(Distance).Within(Tolerance);
        await Assert.That(total.Y).IsEqualTo(0).Within(Tolerance);
    }

    /// <summary>The coordinates of the events are measured in the container the starting handler chose.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheManipulatorsAreReadRelativeToTheContainer()
    {
        var same = await ManipulationHarness.Run(static host =>
        {
            var container = new Border { Width = Distance, Height = Distance };
            host.Element.Child = container;
            host.Element.ManipulationStarting += (_, e) => e.ManipulationContainer = container;
            var manipulator = ManipulationHarness.Manipulator(FirstId, Start, Start);
            Manipulation.AddManipulator(host.Element, manipulator);
            host.Frames(1);
            var relativeTo = manipulator.LastRelativeTo;
            Manipulation.RemoveManipulator(host.Element, manipulator);
            return ReferenceEquals(relativeTo, container);
        });
        await Assert.That(same).IsTrue();
    }

    /// <summary>A handler that completes the manipulation in a delta event ends it without inertia.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ACompletedDeltaEndsTheManipulationWithoutInertia()
    {
        var result = await ManipulationHarness.Run(static host =>
        {
            host.Element.ManipulationDelta += static (_, e) => e.Complete();
            var manipulator = ManipulationHarness.Manipulator(FirstId, Start, Start);
            Manipulation.AddManipulator(host.Element, manipulator);
            host.Frames(1);
            manipulator.MoveTo(Start + Distance, Start);
            host.Frames(1);
            return (Log: host.Joined(), manipulator.EndedCount, manipulator.LastCancel);
        });
        await Assert.That(result.Log.Contains(InertiaStartingName, StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Log.EndsWith(CompletedName, StringComparison.Ordinal)).IsTrue();
        await Assert.That((result.EndedCount, result.LastCancel)).IsEqualTo((1, false));
    }

    /// <summary>A handler that cancels the manipulation in a delta event ends it as cancelled, without a completed event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ACancelledDeltaCancelsTheManipulation()
    {
        var result = await ManipulationHarness.Run(static host =>
        {
            host.Element.ManipulationDelta += static (_, e) => e.Cancel();
            var manipulator = ManipulationHarness.Manipulator(FirstId, Start, Start);
            Manipulation.AddManipulator(host.Element, manipulator);
            host.Frames(1);
            manipulator.MoveTo(Start + Distance, Start);
            host.Frames(1);
            return (Log: host.Joined(), manipulator.EndedCount, manipulator.LastCancel);
        });
        await Assert.That(result.Log.Contains(CompletedName, StringComparison.Ordinal)).IsFalse();
        await Assert.That((result.EndedCount, result.LastCancel)).IsEqualTo((1, true));
    }

    /// <summary>A handler of the inertia starting event that sets a deceleration makes inertia run until it stops, with inertial deltas and an inertial completion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InertiaRunsAfterTheHandlerConfiguredIt()
    {
        var result = await ManipulationHarness.Run(static host =>
        {
            host.Element.ManipulationInertiaStarting += static (_, e) => e.TranslationBehavior.DesiredDeceleration = Deceleration;
            var total = 0.0;
            host.Element.ManipulationCompleted += (_, e) => total = e.TotalManipulation.Translation.X;
            var manipulator = ManipulationHarness.Manipulator(FirstId, Start, Start);
            Manipulation.AddManipulator(host.Element, manipulator);
            host.Frames(1);
            manipulator.MoveTo(Start + Distance, Start);
            host.Frames(1);
            Manipulation.RemoveManipulator(host.Element, manipulator);
            for (var frames = 0; frames < MaximumInertiaFrames && !host.Joined().EndsWith(InertiaCompletedName, StringComparison.Ordinal); frames++)
            {
                host.Frames(1);
            }

            return (Log: host.Joined(), total);
        });
        await Assert.That(result.Log.Contains("inertia-starting,inertia-delta", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Log.EndsWith(InertiaCompletedName, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.total).IsGreaterThan(Distance);
    }

    /// <summary>Starting inertia through the static API raises the inertia starting event of the running manipulation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StartInertiaRaisesTheInertiaStartingEvent()
    {
        var result = await ManipulationHarness.Run(static host =>
        {
            var manipulator = ManipulationHarness.Manipulator(FirstId, Start, Start);
            Manipulation.AddManipulator(host.Element, manipulator);
            host.Frames(1);
            manipulator.MoveTo(Start + Distance, Start);
            host.Frames(1);
            Manipulation.StartInertia(host.Element);
            return (Log: host.Joined(), Active: Manipulation.IsManipulationActive(host.Element));
        });
        await Assert.That(result.Log.EndsWith("inertia-starting,completed", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Active).IsFalse();
    }

    /// <summary>Completing the manipulation through the static API ends it without inertia.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompleteManipulationEndsTheManipulationWithoutInertia()
    {
        var result = await ManipulationHarness.Run(static host =>
        {
            var manipulator = ManipulationHarness.Manipulator(FirstId, Start, Start);
            Manipulation.AddManipulator(host.Element, manipulator);
            host.Frames(1);
            Manipulation.CompleteManipulation(host.Element);
            return (Log: host.Joined(), manipulator.EndedCount, manipulator.LastCancel);
        });
        await Assert.That(result.Log.EndsWith(CompletedName, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Log.Contains(InertiaStartingName, StringComparison.Ordinal)).IsFalse();
        await Assert.That((result.EndedCount, result.LastCancel)).IsEqualTo((1, false));
    }

    /// <summary>A handler that reports unused manipulation gets the boundary feedback event, and a delta without a report ends the feedback with a zero message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundaryFeedbackIsRaisedAndEnded()
    {
        var feedback = await ManipulationHarness.Run(static host =>
        {
            var values = new List<double>();
            var report = true;
            host.Element.ManipulationDelta += (_, e) =>
            {
                if (!report)
                {
                    return;
                }

                e.ReportBoundaryFeedback(new(new(Unused, 0), 0, new(1, 1), default));
            };
            host.Element.ManipulationBoundaryFeedback += (_, e) => values.Add(e.BoundaryFeedback.Translation.X);
            var manipulator = ManipulationHarness.Manipulator(FirstId, Start, Start);
            Manipulation.AddManipulator(host.Element, manipulator);
            host.Frames(1);
            manipulator.MoveTo(Start + Distance, Start);
            host.Frames(1);
            report = false;
            manipulator.MoveTo(Start + FarDistance, Start);
            host.Frames(1);
            Manipulation.RemoveManipulator(host.Element, manipulator);
            return values;
        });
        await Assert.That(feedback.Count).IsGreaterThanOrEqualTo(MinimumFeedbackEvents);
        await Assert.That(feedback[0]).IsEqualTo(Unused);
        await Assert.That(feedback[^1]).IsEqualTo(0);
    }
}
