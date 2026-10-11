// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility.Mirror;
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the conversion of node positions to the screen coordinates of Cocoa, where the origin is the bottom left corner.</summary>
public sealed class MacAccessibilityGeometryTests
{
    /// <summary>The left edge of the content view on the screen.</summary>
    private const double ContentLeft = 100;

    /// <summary>The bottom edge of the content view on the screen.</summary>
    private const double ContentBottom = 200;

    /// <summary>The height of the content view.</summary>
    private const double ContentHeight = 300;

    /// <summary>The width of the content view.</summary>
    private const double ContentWidth = 400;

    /// <summary>The left edge of the panel in the window.</summary>
    private const int PanelLeft = 10;

    /// <summary>The top edge of the panel in the window.</summary>
    private const int PanelTop = 20;

    /// <summary>The width of the panel.</summary>
    private const int PanelWidth = 200;

    /// <summary>The height of the panel.</summary>
    private const int PanelHeight = 150;

    /// <summary>The left edge of the button in the panel.</summary>
    private const int ButtonLeft = 5;

    /// <summary>The top edge of the button in the panel.</summary>
    private const int ButtonTop = 6;

    /// <summary>The width of the button.</summary>
    private const int ButtonWidth = 60;

    /// <summary>The height of the button.</summary>
    private const int ButtonHeight = 30;

    /// <summary>The screen left edge of the button: the content view plus the offsets of the panel and the button.</summary>
    private const double ExpectedLeft = ContentLeft + PanelLeft + ButtonLeft;

    /// <summary>The screen bottom edge of the button: the top of the content view minus the bottom of the button.</summary>
    private const double ExpectedBottom = ContentBottom + ContentHeight - (PanelTop + ButtonTop + ButtonHeight);

    /// <summary>A node that lies on top of the button, which is drawn later.</summary>
    private const int OverlayLeft = 5;

    /// <summary>The window node in the table the tests build.</summary>
    private int _window;

    /// <summary>The panel in the table the tests build.</summary>
    private int _panel;

    /// <summary>The button in the table the tests build.</summary>
    private int _button;

    /// <summary>The node table the tests build.</summary>
    private NodeStore _store = null!;

    /// <summary>Builds a window with a panel and a button in it.</summary>
    [Before(Test)]
    public void BuildTree()
    {
        _store = MacAccessibilityNodes.Create();
        _window = MacAccessibilityNodes.Add(_store, NodeStore.RootSlot, AutomationControlType.Window, "window", (0, 0, (int)ContentWidth, (int)ContentHeight));
        _panel = MacAccessibilityNodes.Add(_store, _window, AutomationControlType.Pane, "panel", (PanelLeft, PanelTop, PanelWidth, PanelHeight));
        _button = MacAccessibilityNodes.Add(_store, _panel, AutomationControlType.Button, "button", (ButtonLeft, ButtonTop, ButtonWidth, ButtonHeight));
    }

    /// <summary>The screen frame adds the offsets up to the window and flips y against the content view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScreenFrameFlipsY()
    {
        var content = new MacFrame(ContentLeft, ContentBottom, ContentWidth, ContentHeight);
        var frame = MacAccessibilityGeometry.ScreenFrame(_store, _button, content);
        await Assert.That(frame).IsEqualTo(new(ExpectedLeft, ExpectedBottom, ButtonWidth, ButtonHeight));
    }

    /// <summary>The frame in the parent space is measured from the bottom of the parent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParentFrameIsMeasuredFromTheParentBottom()
    {
        var frame = MacAccessibilityGeometry.ParentFrame(_store, _button);
        await Assert.That(frame).IsEqualTo(new(ButtonLeft, PanelHeight - (ButtonTop + ButtonHeight), ButtonWidth, ButtonHeight));
        await Assert.That(MacAccessibilityGeometry.ParentFrame(_store, NodeStore.RootSlot)).IsEqualTo(default(MacFrame));
    }

    /// <summary>A point in the button hits the button, a point in the panel only hits the panel, and a point outside hits nothing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HitTestFindsTheDeepestNode()
    {
        var content = new MacFrame(ContentLeft, ContentBottom, ContentWidth, ContentHeight);
        var inButton = MacAccessibilityGeometry.HitTest(_store, _window, content, ExpectedLeft + 1, ExpectedBottom + 1);
        var inPanel = MacAccessibilityGeometry.HitTest(_store, _window, content, ContentLeft + PanelLeft + 1, ContentBottom + ContentHeight - PanelTop - 1);
        var outside = MacAccessibilityGeometry.HitTest(_store, _window, content, ContentLeft + ContentWidth - 1, ContentBottom + 1);
        await Assert.That(inButton).IsEqualTo(_button);
        await Assert.That(inPanel).IsEqualTo(_panel);
        await Assert.That(outside).IsEqualTo(-1);
    }

    /// <summary>The edges of a node belong to the node on the top and left and not on the bottom and right.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HitTestIncludesTopLeftAndExcludesBottomRight()
    {
        var content = new MacFrame(ContentLeft, ContentBottom, ContentWidth, ContentHeight);
        const double top = ContentBottom + ContentHeight - (PanelTop + ButtonTop);
        var topLeft = MacAccessibilityGeometry.HitTest(_store, _window, content, ExpectedLeft, top);
        var right = MacAccessibilityGeometry.HitTest(_store, _window, content, ExpectedLeft + ButtonWidth, top - 1);
        await Assert.That(topLeft).IsEqualTo(_button);
        await Assert.That(right).IsEqualTo(_panel);
    }

    /// <summary>Of two overlapping nodes the later one is drawn on top, so it is hit first.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HitTestPrefersTheLaterSibling()
    {
        var overlay = MacAccessibilityNodes.Add(_store, _panel, AutomationControlType.Button, "overlay", (OverlayLeft, ButtonTop, ButtonWidth, ButtonHeight));
        var content = new MacFrame(ContentLeft, ContentBottom, ContentWidth, ContentHeight);
        var hit = MacAccessibilityGeometry.HitTest(_store, _window, content, ExpectedLeft + 1, ExpectedBottom + 1);
        await Assert.That(hit).IsEqualTo(overlay);
    }

    /// <summary>The window of a node is found by walking up, and a node without a window answers -1.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowOfWalksUp()
    {
        await Assert.That(MacAccessibilityGeometry.WindowOf(_store, _button)).IsEqualTo(_window);
        await Assert.That(MacAccessibilityGeometry.WindowOf(_store, _window)).IsEqualTo(_window);
        await Assert.That(MacAccessibilityGeometry.WindowOf(_store, NodeStore.RootSlot)).IsEqualTo(-1);
    }
}
