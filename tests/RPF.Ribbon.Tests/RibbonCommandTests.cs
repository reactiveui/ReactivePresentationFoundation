// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using static RPF.Ribbon.Tests.RibbonTabScene;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the commands of the context menu of the ribbon: the ones that minimize it, move its toolbar and add controls to the toolbar and remove them.</summary>
[NotInParallel]
public sealed class RibbonCommandTests
{
    /// <summary>A label.</summary>
    private const string Label = "Paste";

    /// <summary>The identifier of a control in the toolbar.</summary>
    private const string Identifier = "PasteId";

    /// <summary>The number of copies in the toolbar, and of items in the copy of the group.</summary>
    private const int CopyCount = 2;

    /// <summary>Verifies the commands that minimize and maximize the ribbon can run in the state that makes sense, for any element of the ribbon, and change the state.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task MinimizeAndMaximizeFollowTheState() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = "Home" });
        var ribbon = scene.Ribbon;
        var tab = (RibbonTab)ribbon.Items[0];
        var before = (RibbonCommands.MinimizeRibbonCommand.CanExecute(null, tab), RibbonCommands.MaximizeRibbonCommand.CanExecute(null, tab));
        RibbonCommands.MinimizeRibbonCommand.Execute(null, tab);
        var minimized = (ribbon.IsMinimized, RibbonCommands.MinimizeRibbonCommand.CanExecute(null, tab), RibbonCommands.MaximizeRibbonCommand.CanExecute(null, tab));
        RibbonCommands.MaximizeRibbonCommand.Execute(null, tab);
        var after = (ribbon.IsMinimized, RibbonCommands.MinimizeRibbonCommand.CanExecute(null, tab));

        await Assert.That(before).IsEqualTo((true, false));
        await Assert.That(minimized).IsEqualTo((true, false, true));
        await Assert.That(after).IsEqualTo((false, true));
    });

    /// <summary>Verifies the commands that move the toolbar above and below the ribbon need a toolbar, and run in the state that makes sense.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheToolBarMovesWithTheCommands() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = "Home" });
        var ribbon = scene.Ribbon;
        var tab = (RibbonTab)ribbon.Items[0];
        ribbon.QuickAccessToolBar = null;
        var without = (RibbonCommands.ShowQuickAccessToolBarAboveRibbonCommand.CanExecute(null, tab), RibbonCommands.ShowQuickAccessToolBarBelowRibbonCommand.CanExecute(null, tab));
        ribbon.QuickAccessToolBar = new();
        var above = (RibbonCommands.ShowQuickAccessToolBarAboveRibbonCommand.CanExecute(null, tab), RibbonCommands.ShowQuickAccessToolBarBelowRibbonCommand.CanExecute(null, tab));
        RibbonCommands.ShowQuickAccessToolBarBelowRibbonCommand.Execute(null, tab);
        var below = (
            ribbon.ShowQuickAccessToolBarOnTop,
            RibbonCommands.ShowQuickAccessToolBarAboveRibbonCommand.CanExecute(null, tab),
            RibbonCommands.ShowQuickAccessToolBarBelowRibbonCommand.CanExecute(null, tab));
        RibbonCommands.ShowQuickAccessToolBarAboveRibbonCommand.Execute(null, tab);
        var back = ribbon.ShowQuickAccessToolBarOnTop;

        await Assert.That(without).IsEqualTo((false, false));
        await Assert.That(above).IsEqualTo((false, true));
        await Assert.That(below).IsEqualTo((false, true, false));
        await Assert.That(back).IsTrue();
    });

    /// <summary>Verifies a group is added to the toolbar as a copy, once, and removed from the toolbar again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task GroupsAreAddedToTheToolBarAndRemoved() => OnFreshThread(static async () =>
    {
        var group = new RibbonGroup { Header = Label };
        RibbonControlService.SetQuickAccessToolBarId(group, Identifier);
        RibbonControlService.SetCanAddToQuickAccessToolBarDirectly(group, true);
        var tab = new RibbonTab { Header = "Home" };
        _ = tab.Items.Add(group);
        using var scene = RibbonScene.Create(tab);
        var toolBar = scene.Ribbon.QuickAccessToolBar!;
        var canAdd = RibbonCommands.AddToQuickAccessToolBarCommand.CanExecute(null, group);
        RibbonCommands.AddToQuickAccessToolBarCommand.Execute(null, group);
        var clone = toolBar.Items.Count == 1 ? toolBar.Items[0] as RibbonGroup : null;
        var added = (toolBar.Items.Count, clone is not null, RibbonControlService.GetQuickAccessToolBarId(clone!));
        var canAddAgain = RibbonCommands.AddToQuickAccessToolBarCommand.CanExecute(null, group);
        scene.Layout();
        var canRemove = (RibbonCommands.RemoveFromQuickAccessToolBarCommand.CanExecute(null, clone), RibbonCommands.RemoveFromQuickAccessToolBarCommand.CanExecute(null, group));
        RibbonCommands.RemoveFromQuickAccessToolBarCommand.Execute(null, clone);
        var removed = toolBar.Items.Count;

        await Assert.That(canAdd).IsTrue();
        await Assert.That(added).IsEqualTo((1, true, Identifier));
        await Assert.That(canAddAgain).IsFalse();
        await Assert.That(canRemove).IsEqualTo((true, false));
        await Assert.That(removed).IsEqualTo(0);
    });

    /// <summary>
    /// Verifies a group that shows its items is added to the toolbar with copies of the items, and a control inside the group is added as a copy of the
    /// control itself, with its own properties and not those of the container the group wraps it in.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task AGroupWithItemsAndAControlInsideItAreCopied() => OnFreshThread(static async () =>
    {
        var button = new RibbonButton { Label = Label };
        RibbonControlService.SetQuickAccessToolBarId(button, Label);
        var group = new RibbonGroup { Header = Label };
        _ = group.Items.Add(button);
        _ = group.Items.Add(new RibbonCheckBox { Label = Identifier });
        RibbonControlService.SetQuickAccessToolBarId(group, Identifier);
        RibbonControlService.SetCanAddToQuickAccessToolBarDirectly(group, true);
        var tab = new RibbonTab { Header = "Home" };
        _ = tab.Items.Add(group);
        using var scene = RibbonScene.Create(tab);
        scene.Layout();
        var toolBar = scene.Ribbon.QuickAccessToolBar!;
        var realized = group.ItemContainerGenerator.ContainerFromIndex(0) is RibbonControl;

        RibbonCommands.AddToQuickAccessToolBarCommand.Execute(null, group);
        RibbonCommands.AddToQuickAccessToolBarCommand.Execute(null, button);
        scene.Layout();
        var groupClone = toolBar.Items.IsEmpty ? null : toolBar.Items[0] as RibbonGroup;
        var buttonClone = toolBar.Items.Count > 1 ? toolBar.Items[1] as RibbonButton : null;
        var copiedItems = (groupClone?.Items.Count, groupClone?.Items[0] is RibbonButton { Label: Label }, groupClone?.Items[1] is RibbonCheckBox { Label: Identifier });
        var shared = ReferenceEquals(groupClone?.Items[0], button) || ReferenceEquals(buttonClone, button);

        await Assert.That(realized).IsTrue();
        await Assert.That(toolBar.Items.Count).IsEqualTo(CopyCount);
        await Assert.That(copiedItems).IsEqualTo(((int?)CopyCount, true, true));
        await Assert.That(buttonClone?.Label).IsEqualTo(Label);
        await Assert.That(shared).IsFalse();
        await Assert.That(toolBar.IsMeasureValid).IsTrue();
    });

    /// <summary>Verifies a handler of the clone event that makes a copy of its own decides the copy that is added, and the ribbon makes none.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task AHandlerCanMakeTheCopy() => OnFreshThread(static async () =>
    {
        var group = new RibbonGroup { Header = Label };
        RibbonControlService.SetQuickAccessToolBarId(group, Identifier);
        RibbonControlService.SetCanAddToQuickAccessToolBarDirectly(group, true);
        var tab = new RibbonTab { Header = "Home" };
        _ = tab.Items.Add(group);
        using var scene = RibbonScene.Create(tab);
        var own = new RibbonButton { Label = Identifier };
        RibbonQuickAccessToolBar.AddCloneHandler(group, (_, e) => e.CloneInstance = own);
        RibbonCommands.AddToQuickAccessToolBarCommand.Execute(null, group);
        var toolBar = scene.Ribbon.QuickAccessToolBar!;

        await Assert.That(toolBar.Items.Count).IsEqualTo(1);
        await Assert.That(toolBar.Items[0]).IsSameReferenceAs(own);
    });

    /// <summary>Verifies the ribbon gets its context menu from the template, and the menu the ribbon opens is the one for a ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheRibbonHasAContextMenu() => OnFreshThread(static async () =>
    {
        var ribbon = new WpfRibbon();
        var before = ribbon.ContextMenu;
        _ = Prepare(ribbon);
        var after = ribbon.ContextMenu;

        await Assert.That(before).IsNull();
        await Assert.That(after).IsTypeOf<RibbonContextMenu>();
    });
}
