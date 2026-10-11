// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input.StylusPlugIns;
using System.Windows.Media;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that stylus plug-ins are routed by the bounds of their element and not by the visual that is hit.</summary>
[NotInParallel]
public sealed class StylusPlugInBoundsTests
{
    /// <summary>The horizontal position inside the child element.</summary>
    private const double ChildX = 20;

    /// <summary>The vertical position inside the child element.</summary>
    private const double ChildY = 25;

    /// <summary>A plug-in sees the input while the stylus is over its element although a sibling that covers it is the visual that is hit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlugInSeesInputWhileACoveringSiblingIsHit()
    {
        var log = PenTouchHarness.Run(static host =>
        {
            host.Child.PlugIns.Add(new RecordingPlugIn(host.Log));
            var cover = new Border
            {
                Background = Brushes.Black,
                Width = PenTouchHarness.ChildSize,
                Height = PenTouchHarness.ChildSize,
                Margin = new(PenTouchHarness.ChildOffset, PenTouchHarness.ChildOffset, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
            };
            _ = ((Grid)host.Root.Child).Children.Add(cover);
            host.Root.Measure(new(PenTouchHarness.RootSize, PenTouchHarness.RootSize));
            host.Root.Arrange(new(0, 0, PenTouchHarness.RootSize, PenTouchHarness.RootSize));
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            return host.Joined();
        });
        await Assert.That(log).Contains("plug:Enter");
        await Assert.That(log).Contains("plug:Down");
    }

    /// <summary>A plug-in is told when the stylus crosses the bounds of its element in the air and in contact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlugInIsToldWhenTheStylusCrossesTheBounds()
    {
        var log = PenTouchHarness.Run(static host =>
        {
            host.Child.PlugIns.Add(new RecordingPlugIn(host.Log));
            host.Pen(HostPointerAction.ProximityIn, 1, 1);
            host.Pen(HostPointerAction.Move, ChildX, ChildY);
            host.Pen(HostPointerAction.Move, PenTouchHarness.RootSize - 1, 1);
            host.Pen(HostPointerAction.Down, PenTouchHarness.RootSize - 1, 1);
            host.Pen(HostPointerAction.Move, ChildX, ChildY);
            host.Pen(HostPointerAction.Up, ChildX, ChildY);
            var plug = new List<string>();
            foreach (var entry in host.Log)
            {
                if (entry.StartsWith("plug:", StringComparison.Ordinal))
                {
                    plug.Add(entry);
                }
            }

            return string.Join(",", plug);
        });
        await Assert.That(log).StartsWith("plug:Enter,plug:Leave,plug:Enter");
    }

    /// <summary>A plug-in of an element that is not hit-test visible gets no input.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlugInOfAnElementThatIsNotHitTestVisibleGetsNoInput()
    {
        var log = PenTouchHarness.Run(static host =>
        {
            host.Child.PlugIns.Add(new RecordingPlugIn(host.Log));
            host.Child.IsHitTestVisible = false;
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            return host.Joined();
        });
        await Assert.That(log).DoesNotContain("plug:");
    }

    /// <summary>Records the calls that a plug-in gets.</summary>
    /// <param name="log">The log.</param>
    private sealed class RecordingPlugIn(List<string> log) : StylusPlugIn
    {
        /// <inheritdoc />
        protected override void OnStylusEnter(RawStylusInput rawStylusInput, bool confirmed) => log.Add("plug:Enter");

        /// <inheritdoc />
        protected override void OnStylusLeave(RawStylusInput rawStylusInput, bool confirmed) => log.Add("plug:Leave");

        /// <inheritdoc />
        protected override void OnStylusDown(RawStylusInput rawStylusInput) => log.Add("plug:Down");
    }
}
