// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies <see cref="MenuItem.Role"/> follows where the item is and what it holds, as in WPF.</summary>
[NotInParallel]
public sealed class MenuItemRoleTests
{
    /// <summary>The size available to a layout pass.</summary>
    private const double Available = 300;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text dimensions.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies the items of a menu are top-level, and those with items are headers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemsOfAMenuAreTopLevel()
    {
        var menu = new Menu();
        var header = new MenuItem { Header = "File" };
        var leaf = new MenuItem { Header = "Help" };
        var child = new MenuItem { Header = "Open" };
        var nested = new MenuItem { Header = "Recent" };
        _ = nested.Items.Add(new MenuItem { Header = "Document" });
        _ = header.Items.Add(child);
        _ = header.Items.Add(nested);
        _ = menu.Items.Add(header);
        _ = menu.Items.Add(leaf);
        menu.Measure(new(Available, Available));

        await Assert.That(header.Role).IsEqualTo(MenuItemRole.TopLevelHeader);
        await Assert.That(leaf.Role).IsEqualTo(MenuItemRole.TopLevelItem);
        await Assert.That(child.Role).IsEqualTo(MenuItemRole.SubmenuItem);
        await Assert.That(nested.Role).IsEqualTo(MenuItemRole.SubmenuHeader);
    }

    /// <summary>Verifies the role changes when items are added and removed, and a checkable item is never a header.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoleFollowsTheItemsAndTheCheckableState()
    {
        var menu = new Menu();
        var item = new MenuItem { Header = "Edit" };
        _ = menu.Items.Add(item);
        menu.Measure(new(Available, Available));
        var empty = item.Role;
        var child = new MenuItem { Header = "Copy" };
        _ = item.Items.Add(child);
        var withItems = item.Role;
        item.IsCheckable = true;
        var checkable = item.Role;
        item.IsCheckable = false;
        item.Items.Clear();
        var cleared = item.Role;

        await Assert.That(empty).IsEqualTo(MenuItemRole.TopLevelItem);
        await Assert.That(withItems).IsEqualTo(MenuItemRole.TopLevelHeader);
        await Assert.That(checkable).IsEqualTo(MenuItemRole.TopLevelItem);
        await Assert.That(cleared).IsEqualTo(MenuItemRole.TopLevelItem);
    }

    /// <summary>Verifies the items of a context menu are submenu items, and a fresh item has the default role.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemsOfAContextMenuAreSubmenuItems()
    {
        var fresh = new MenuItem();
        var menu = new ContextMenu();
        var leaf = new MenuItem { Header = "Paste" };
        var header = new MenuItem { Header = "More" };
        _ = header.Items.Add(new MenuItem { Header = "Special" });
        _ = menu.Items.Add(leaf);
        _ = menu.Items.Add(header);
        menu.Measure(new(Available, Available));

        await Assert.That(fresh.Role).IsEqualTo(MenuItemRole.TopLevelItem);
        await Assert.That(leaf.Role).IsEqualTo(MenuItemRole.SubmenuItem);
        await Assert.That(header.Role).IsEqualTo(MenuItemRole.SubmenuHeader);
    }
}
