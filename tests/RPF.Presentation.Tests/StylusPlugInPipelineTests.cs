// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Input.StylusPlugIns;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the stylus plug-ins of an element see the stylus input before the routed events and can change the points.</summary>
[NotInParallel]
public sealed class StylusPlugInPipelineTests
{
    /// <summary>The horizontal position inside the child element.</summary>
    private const double ChildX = 20;

    /// <summary>The vertical position inside the child element.</summary>
    private const double ChildY = 25;

    /// <summary>The horizontal position a plug-in moves the points to.</summary>
    private const double MovedX = 33;

    /// <summary>The plug-ins of the element are called for down, move and up before the preview events, and ask to be told when the input was processed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlugInsSeeTheInputBeforeTheRoutedEventsAndAreToldAfterwards()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            var plugIn = new RecordingPlugIn(host.Log, false);
            host.Child.PlugIns.Add(plugIn);
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            var active = plugIn.IsActiveForInput;
            host.Log.Clear();
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            host.Pen(HostPointerAction.Move, ChildX + 1, ChildY);
            host.Pen(HostPointerAction.Up, ChildX + 1, ChildY);
            return (active, Log: host.Joined());
        });
        await Assert.That(result.active).IsTrue();
        await Assert.That(result.Log).StartsWith("plug:Down,root:PreviewStylusDown,child:PreviewStylusDown,child:StylusDown,root:StylusDown,plug:DownProcessed:data:True,plug:Move,");
        await Assert.That(result.Log).Contains("plug:Up,root:PreviewStylusUp");
        await Assert.That(result.Log).Contains("plug:UpProcessed:data:True");
    }

    /// <summary>A plug-in that replaces the points changes the points that the stylus events report.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ModifiedPointsReachTheEventArguments()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Child.PlugIns.Add(new RecordingPlugIn(host.Log, true));
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            var seen = 0.0;
            host.Root.AddHandler(Stylus.StylusDownEvent, new StylusDownEventHandler((_, e) => seen = e.GetStylusPoints(host.Root)[0].X));
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            return seen;
        });
        await Assert.That(result).IsEqualTo(PenTouchHarness.ChildOffset + MovedX);
    }

    /// <summary>A plug-in of an element is told when the stylus enters and leaves the element, and disabled plug-ins are skipped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlugInsAreToldAboutEnterAndLeaveAndDisabledOnesAreSkipped()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            var log = new List<string>();
            var enabled = new RecordingPlugIn(log, false);
            var disabled = new RecordingPlugIn(log, false) { Enabled = false };
            host.Child.PlugIns.Add(enabled);
            host.Child.PlugIns.Add(disabled);
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Pen(HostPointerAction.Move, PenTouchHarness.RootSize - 1, 1);
            return string.Join(",", log);
        });
        await Assert.That(result).IsEqualTo("plug:Enter,plug:Leave");
    }

    /// <summary>Records the input a plug-in receives.</summary>
    /// <param name="log">The list that receives a line for each call.</param>
    /// <param name="modify">Whether the plug-in moves the points of a stylus down.</param>
    private sealed class RecordingPlugIn(List<string> log, bool modify) : StylusPlugIn
    {
        /// <summary>The data a plug-in asks to get back.</summary>
        private const string CallbackData = "data";

        /// <inheritdoc />
        protected override void OnStylusEnter(RawStylusInput rawStylusInput, bool confirmed) => log.Add("plug:Enter");

        /// <inheritdoc />
        protected override void OnStylusLeave(RawStylusInput rawStylusInput, bool confirmed) => log.Add("plug:Leave");

        /// <inheritdoc />
        protected override void OnStylusDown(RawStylusInput rawStylusInput)
        {
            log.Add("plug:Down");
            rawStylusInput.NotifyWhenProcessed(CallbackData);
            if (!modify)
            {
                return;
            }

            var points = rawStylusInput.GetStylusPoints();
            var point = points[0];
            point.X = MovedX;
            points[0] = point;
            rawStylusInput.SetStylusPoints(points);
        }

        /// <inheritdoc />
        protected override void OnStylusMove(RawStylusInput rawStylusInput)
        {
            log.Add("plug:Move");
            rawStylusInput.NotifyWhenProcessed(CallbackData);
        }

        /// <inheritdoc />
        protected override void OnStylusUp(RawStylusInput rawStylusInput)
        {
            log.Add("plug:Up");
            rawStylusInput.NotifyWhenProcessed(CallbackData);
        }

        /// <inheritdoc />
        protected override void OnStylusDownProcessed(object callbackData, bool targetVerified) => log.Add($"plug:DownProcessed:{callbackData}:{targetVerified}");

        /// <inheritdoc />
        protected override void OnStylusMoveProcessed(object callbackData, bool targetVerified) => log.Add($"plug:MoveProcessed:{callbackData}:{targetVerified}");

        /// <inheritdoc />
        protected override void OnStylusUpProcessed(object callbackData, bool targetVerified) => log.Add($"plug:UpProcessed:{callbackData}:{targetVerified}");
    }
}
