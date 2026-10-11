// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;

namespace RPF.Linux.AtSpi.Tests;

/// <summary>Checks slot reuse, ids, paths, geometry and hit testing on the node table.</summary>
public sealed class NodeStoreTests
{
    /// <summary>The screen position of the window coordinate origin, from the left.</summary>
    private const int OriginX = 100;

    /// <summary>The screen position of the window coordinate origin, from the top.</summary>
    private const int OriginY = 50;

    /// <summary>The offset of the panel from the window's left.</summary>
    private const int PanelX = 10;

    /// <summary>The offset of the panel from the window's top.</summary>
    private const int PanelY = 20;

    /// <summary>The panel's width.</summary>
    private const int PanelWidth = 200;

    /// <summary>The panel's height.</summary>
    private const int PanelHeight = 100;

    /// <summary>The offset of the buttons from the panel's left and top.</summary>
    private const int ButtonOffset = 5;

    /// <summary>The width and height of the buttons.</summary>
    private const int ButtonSize = 50;

    /// <summary>The window's width.</summary>
    private const int WindowWidth = 400;

    /// <summary>The window's height.</summary>
    private const int WindowHeight = 300;

    /// <summary>A screen coordinate well outside every node.</summary>
    private const int Outside = 900;

    /// <summary>The id of the node in slot 1 after one reuse, which is the second generation.</summary>
    private const uint SecondGenerationId = (2U << 20) | 1U;

    /// <summary>A released slot is reused, but the old id stops naming a node.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReleasedSlotsAreReusedWithANewGeneration()
    {
        var store = new NodeStore(null);
        var first = store.Allocate(null, NodeStore.RootSlot);
        var firstId = store.IdOf(first);
        store.Release(first);
        var second = store.Allocate(null, NodeStore.RootSlot);
        await Assert.That(second).IsEqualTo(first);
        await Assert.That(store.TryResolve(firstId, out _)).IsFalse();
        await Assert.That(store.TryResolve(store.IdOf(second), out var slot)).IsTrue();
        await Assert.That(slot).IsEqualTo(second);
    }

    /// <summary>The id of a reused slot carries the generation in its high bits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IdsCarryTheGeneration()
    {
        var store = new NodeStore(null);
        var first = store.Allocate(null, NodeStore.RootSlot);
        store.Release(first);
        var second = store.Allocate(null, NodeStore.RootSlot);
        await Assert.That(store.IdOf(second)).IsEqualTo(SecondGenerationId);
    }

    /// <summary>Object paths parse back into ids without making a string.</summary>
    /// <param name="path">The path.</param>
    /// <param name="valid">Whether the path has the shape of a node path.</param>
    /// <param name="root">Whether it names the root.</param>
    /// <param name="id">The expected id.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("/org/a11y/atspi/accessible/root", true, true, 0U)]
    [Arguments("/org/a11y/atspi/accessible/1048577", true, false, 1_048_577U)]
    [Arguments("/org/a11y/atspi/accessible/12x", false, false, 0U)]
    [Arguments("/other/path", false, false, 0U)]
    public async Task PathsParseToIds(string path, bool valid, bool root, uint id)
    {
        var parsed = AtSpiPaths.TryParse(System.Text.Encoding.UTF8.GetBytes(path), out var isRoot, out var parsedId);
        await Assert.That(parsed).IsEqualTo(valid);
        await Assert.That(isRoot).IsEqualTo(root);
        if (!valid)
        {
            return;
        }

        await Assert.That(parsedId).IsEqualTo(id);
    }

    /// <summary>Offsets add up the parent chain.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeometryAddsOffsetsAlongTheParentChain()
    {
        var tree = BuildTree();
        var (x, y) = AtSpiGeometry.Absolute(tree.Store, tree.Back);
        await Assert.That(x).IsEqualTo(OriginX + PanelX + ButtonOffset);
        await Assert.That(y).IsEqualTo(OriginY + PanelY + ButtonOffset);
        var inWindow = AtSpiGeometry.Extents(tree.Store, tree.Back, AtSpiGeometry.WindowCoordinates);
        await Assert.That(inWindow.X).IsEqualTo(PanelX + ButtonOffset);
        await Assert.That(inWindow.Y).IsEqualTo(PanelY + ButtonOffset);
        var inParent = AtSpiGeometry.Extents(tree.Store, tree.Back, AtSpiGeometry.ParentCoordinates);
        await Assert.That(inParent.X).IsEqualTo(ButtonOffset);
        await Assert.That(inParent.Width).IsEqualTo(ButtonSize);
    }

    /// <summary>A hit test finds the deepest node and prefers the later sibling, which is drawn on top.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HitTestFindsTheDeepestNodeAndPrefersLaterSiblings()
    {
        var tree = BuildTree();
        var insideButtons = AtSpiGeometry.HitTest(tree.Store, NodeStore.RootSlot, OriginX, OriginY, OriginX + PanelX + ButtonOffset + 1, OriginY + PanelY + ButtonOffset + 1);
        var insidePanelOnly = AtSpiGeometry.HitTest(tree.Store, NodeStore.RootSlot, OriginX, OriginY, OriginX + PanelX + PanelWidth - 1, OriginY + PanelY + PanelHeight - 1);
        var outside = AtSpiGeometry.HitTest(tree.Store, NodeStore.RootSlot, OriginX, OriginY, Outside, Outside);
        await Assert.That(insideButtons).IsEqualTo(tree.Front);
        await Assert.That(insidePanelOnly).IsEqualTo(tree.Panel);
        await Assert.That(outside).IsEqualTo(-1);
    }

    /// <summary>Actions are numbered in order from the set a node offers.</summary>
    /// <param name="index">The action's number.</param>
    /// <param name="expected">The expected action.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, (uint)AccessibleActions.Toggle)]
    [Arguments(1, (uint)AccessibleActions.Select)]
    [Arguments(2, (uint)AccessibleActions.None)]
    public async Task ActionNumbersFollowTheOfferedSet(int index, uint expected)
    {
        const AccessibleActions Offered = AccessibleActions.Toggle | AccessibleActions.Select;
        await Assert.That((uint)AccessibleActionTable.At(Offered, index)).IsEqualTo(expected);
    }

    /// <summary>The action count and names come from the table.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ActionCountAndNamesComeFromTheTable()
    {
        const AccessibleActions Offered = AccessibleActions.Toggle | AccessibleActions.Select;
        await Assert.That(AccessibleActionTable.Count(Offered)).IsEqualTo(Offered.ToString().Split(',').Length);
        await Assert.That(AccessibleActionTable.NameOf(AccessibleActions.ExpandCollapse)).IsEqualTo("expand or contract");
    }

    /// <summary>Builds a window holding a panel holding two overlapping buttons.</summary>
    /// <returns>The store and the slots.</returns>
    private static Tree BuildTree()
    {
        var store = new NodeStore(null);
        store.At(NodeStore.RootSlot).X = OriginX;
        store.At(NodeStore.RootSlot).Y = OriginY;
        var window = Place(store, NodeStore.RootSlot, 0, 0, WindowWidth, WindowHeight, AutomationControlType.Window);
        var panel = Place(store, window, PanelX, PanelY, PanelWidth, PanelHeight, AutomationControlType.Pane);
        var back = Place(store, panel, ButtonOffset, ButtonOffset, ButtonSize, ButtonSize, AutomationControlType.Button);
        var front = Place(store, panel, ButtonOffset, ButtonOffset, ButtonSize, ButtonSize, AutomationControlType.Button);
        store.At(NodeStore.RootSlot).ReplaceChildren([window]);
        store.At(window).ReplaceChildren([panel]);
        store.At(panel).ReplaceChildren([back, front]);
        return new(store, panel, back, front);
    }

    /// <summary>Allocates a node with a position, a size and a control type.</summary>
    /// <param name="store">The store.</param>
    /// <param name="parent">The parent slot.</param>
    /// <param name="x">The offset from the parent's left.</param>
    /// <param name="y">The offset from the parent's top.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="type">The control type.</param>
    /// <returns>The slot.</returns>
    private static int Place(NodeStore store, int parent, int x, int y, int width, int height, AutomationControlType type)
    {
        var slot = store.Allocate(null, parent);
        ref var node = ref store.At(slot);
        node.X = x;
        node.Y = y;
        node.Width = width;
        node.Height = height;
        node.ControlType = type;
        return slot;
    }

    /// <summary>A small tree and the slots tests care about.</summary>
    /// <param name="Store">The store.</param>
    /// <param name="Panel">The panel.</param>
    /// <param name="Back">The button underneath.</param>
    /// <param name="Front">The button on top.</param>
    private readonly record struct Tree(NodeStore Store, int Panel, int Back, int Front);
}
