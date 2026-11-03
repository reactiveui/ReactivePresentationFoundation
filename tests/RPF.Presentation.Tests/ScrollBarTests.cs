// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the defaults, scroll commands, scroll events and automation peer of a scroll bar.</summary>
public sealed class ScrollBarTests
{
    /// <summary>The range maximum used by the scroll tests.</summary>
    private const double Maximum = 10D;

    /// <summary>The small and large changes used by the scroll tests.</summary>
    private const double SmallChange = 2D;

    /// <summary>The large change used by the page test.</summary>
    private const double LargeChange = 3D;

    /// <summary>The starting value used by the scroll tests.</summary>
    private const double StartValue = 5D;

    /// <summary>A new scroll bar is horizontal, has no viewport and has no track until a template is applied.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NewScrollBarHasDefaults()
    {
        ScrollBar scrollBar = new();

        await Assert.That(scrollBar.Orientation).IsEqualTo(Orientation.Horizontal);
        await Assert.That(scrollBar.ViewportSize).IsEqualTo(0D);
        await Assert.That(scrollBar.Track).IsNull();
    }

    /// <summary>The orientation and viewport size can be changed.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task OrientationAndViewportSizeCanBeSet()
    {
        ScrollBar scrollBar = new() { Orientation = Orientation.Vertical, ViewportSize = StartValue };

        await Assert.That(scrollBar.Orientation).IsEqualTo(Orientation.Vertical);
        await Assert.That(scrollBar.ViewportSize).IsEqualTo(StartValue);
    }

    /// <summary>The scroll commands carry their WPF names.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ScrollCommandsCarryTheirNames()
    {
        await Assert.That(ScrollBar.LineUpCommand.Name).IsEqualTo("LineUp");
        await Assert.That(ScrollBar.ScrollToEndCommand.Name).IsEqualTo("ScrollToEnd");
        await Assert.That(ScrollBar.ScrollToVerticalOffsetCommand.Name).IsEqualTo("ScrollToVerticalOffset");
    }

    /// <summary>The line down command moves the value by the small change and raises the scroll event.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task LineDownCommandMovesByTheSmallChange()
    {
        ScrollBar scrollBar = new() { Maximum = Maximum, SmallChange = SmallChange };
        List<ScrollEventArgs> events = [];
        scrollBar.Scroll += (_, e) => events.Add(e);

        ScrollBar.LineDownCommand.Execute(null, scrollBar);

        await Assert.That(scrollBar.Value).IsEqualTo(SmallChange);
        await Assert.That(events.Count).IsEqualTo(1);
        await Assert.That(events[0].ScrollEventType).IsEqualTo(ScrollEventType.SmallIncrement);
        await Assert.That(events[0].NewValue).IsEqualTo(SmallChange);
    }

    /// <summary>The page up command moves the value by the large change in the decreasing direction.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PageUpCommandMovesByTheLargeChange()
    {
        ScrollBar scrollBar = new() { Maximum = Maximum, LargeChange = LargeChange, Value = StartValue };
        List<ScrollEventArgs> events = [];
        scrollBar.Scroll += (_, e) => events.Add(e);

        ScrollBar.PageUpCommand.Execute(null, scrollBar);

        await Assert.That(scrollBar.Value).IsEqualTo(StartValue - LargeChange);
        await Assert.That(events[0].ScrollEventType).IsEqualTo(ScrollEventType.LargeDecrement);
    }

    /// <summary>The scroll to end command moves the value to the maximum.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ScrollToEndCommandMovesToTheMaximum()
    {
        ScrollBar scrollBar = new() { Maximum = Maximum, Value = StartValue };
        List<ScrollEventArgs> events = [];
        scrollBar.Scroll += (_, e) => events.Add(e);

        ScrollBar.ScrollToEndCommand.Execute(null, scrollBar);

        await Assert.That(scrollBar.Value).IsEqualTo(Maximum);
        await Assert.That(events[0].ScrollEventType).IsEqualTo(ScrollEventType.Last);
    }

    /// <summary>The scroll to vertical offset command moves to the number in its parameter.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task OffsetCommandMovesToTheNumberInItsParameter()
    {
        ScrollBar scrollBar = new() { Maximum = Maximum };
        List<ScrollEventArgs> events = [];
        scrollBar.Scroll += (_, e) => events.Add(e);

        ScrollBar.ScrollToVerticalOffsetCommand.Execute(StartValue, scrollBar);

        await Assert.That(scrollBar.Value).IsEqualTo(StartValue);
        await Assert.That(events[0].ScrollEventType).IsEqualTo(ScrollEventType.ThumbPosition);
    }

    /// <summary>An offset command with a parameter that is not a number leaves the value and raises no event.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task OffsetCommandIgnoresANonNumericParameter()
    {
        ScrollBar scrollBar = new() { Maximum = Maximum, Value = StartValue };
        List<ScrollEventArgs> events = [];
        scrollBar.Scroll += (_, e) => events.Add(e);

        ScrollBar.ScrollToHorizontalOffsetCommand.Execute("not a number", scrollBar);

        await Assert.That(scrollBar.Value).IsEqualTo(StartValue);
        await Assert.That(events.Count).IsEqualTo(0);
    }

    /// <summary>A scroll bar exposes the scroll bar automation peer with its class name and control type.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ScrollBarExposesTheScrollBarPeer()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(new ScrollBar());

        await Assert.That(peer is ScrollBarAutomationPeer).IsTrue();
        await Assert.That(peer!.GetClassName()).IsEqualTo("ScrollBar");
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.ScrollBar);
    }
}
