// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the default state, overflow properties and automation peer of a tool bar.</summary>
public sealed class ToolBarTests
{
    /// <summary>The band that the band test assigns.</summary>
    private const int AssignedBand = 2;

    /// <summary>The band index that the band test assigns.</summary>
    private const int AssignedBandIndex = 3;

    /// <summary>A new tool bar starts in the first band with no overflow and a horizontal orientation.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NewToolBarHasDefaults()
    {
        ToolBar toolBar = new();

        await Assert.That(toolBar.Band).IsEqualTo(0);
        await Assert.That(toolBar.BandIndex).IsEqualTo(0);
        await Assert.That(toolBar.HasOverflowItems).IsFalse();
        await Assert.That(toolBar.IsOverflowOpen).IsFalse();
        await Assert.That(toolBar.Orientation).IsEqualTo(Orientation.Horizontal);
    }

    /// <summary>The band properties can be changed by the caller, and the overflow stays closed until the tool bar is loaded.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task BandAndOverflowOpenCanBeSet()
    {
        ToolBar toolBar = new() { Band = AssignedBand, BandIndex = AssignedBandIndex, IsOverflowOpen = true };

        await Assert.That(toolBar.Band).IsEqualTo(AssignedBand);
        await Assert.That(toolBar.BandIndex).IsEqualTo(AssignedBandIndex);
        await Assert.That(toolBar.IsOverflowOpen).IsFalse();
    }

    /// <summary>The orientation and overflow state are read-only to clients.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task OrientationAndOverflowStateAreReadOnly()
    {
        await Assert.That(ToolBar.OrientationProperty.ReadOnly).IsTrue();
        await Assert.That(ToolBar.HasOverflowItemsProperty.ReadOnly).IsTrue();
        await Assert.That(ToolBar.IsOverflowItemProperty.ReadOnly).IsTrue();
    }

    /// <summary>An element defaults to the as-needed overflow mode, and the mode can be changed.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task OverflowModeDefaultsToAsNeededAndRoundTrips()
    {
        Button element = new();

        await Assert.That(ToolBar.GetOverflowMode(element)).IsEqualTo(OverflowMode.AsNeeded);

        ToolBar.SetOverflowMode(element, OverflowMode.Always);

        await Assert.That(ToolBar.GetOverflowMode(element)).IsEqualTo(OverflowMode.Always);
    }

    /// <summary>An element is not in the overflow until the tool bar places it there.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ElementIsNotAnOverflowItemByDefault()
    {
        await Assert.That(ToolBar.GetIsOverflowItem(new Button())).IsFalse();
    }

    /// <summary>The overflow mode accessors reject a null element.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task OverflowModeAccessorsRejectNullElements()
    {
        await Assert.That(static () => ToolBar.GetOverflowMode(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ToolBar.SetOverflowMode(null!, OverflowMode.Never)).Throws<ArgumentNullException>();
    }

    /// <summary>The style keys are component resource keys.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task StyleKeysAreComponentResourceKeys()
    {
        await Assert.That(ToolBar.ButtonStyleKey is ComponentResourceKey).IsTrue();
        await Assert.That(ToolBar.SeparatorStyleKey is ComponentResourceKey).IsTrue();
    }

    /// <summary>A tool bar exposes the tool bar automation peer.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ToolBarExposesTheToolBarPeer()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(new ToolBar());

        await Assert.That(peer is ToolBarAutomationPeer).IsTrue();
        await Assert.That(peer!.GetClassName()).IsEqualTo("ToolBar");
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.ToolBar);
    }
}
