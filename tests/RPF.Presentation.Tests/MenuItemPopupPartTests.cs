// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a menu item with a template shows its submenu in the popup the template names <c>PART_Popup</c>.</summary>
[NotInParallel]
public sealed class MenuItemPopupPartTests
{
    /// <summary>The name of the template part that shows the submenu.</summary>
    private const string PopupName = "PART_Popup";

    /// <summary>The width the menu is laid out in.</summary>
    private const double SurfaceWidth = 500;

    /// <summary>The height the menu is laid out in.</summary>
    private const double SurfaceHeight = 100;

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

    /// <summary>Verifies the items are shown inside the popup of the template, and the content of that popup belongs to the template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemsAreHostedInThePopupOfTheTemplate()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (menu, header, leaf) = CreateMenu();
            var owner = new Window { Content = menu };
            owner.Show();
            menu.Measure(new(SurfaceWidth, SurfaceHeight));
            var popup = FindPopup(header);
            var chrome = popup?.Child as Border;
            var hosted = chrome is not null && IsDescendantOf(leaf, chrome);
            var owned = ReferenceEquals(chrome?.TemplatedParent, header) && ReferenceEquals(popup?.TemplatedParent, header);
            owner.Close();
            return (Found: popup is not null, hosted, owned);
        });

        await Assert.That(result.Found).IsTrue();
        await Assert.That(result.hosted).IsTrue();
        await Assert.That(result.owned).IsTrue();
    }

    /// <summary>Verifies opening and closing the submenu opens and closes the popup of the template and raises the submenu events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubmenuStateDrivesThePopupOfTheTemplate()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (menu, header, _) = CreateMenu();
            var opened = 0;
            var closed = 0;
            header.SubmenuOpened += (_, _) => opened++;
            header.SubmenuClosed += (_, _) => closed++;
            var owner = new Window { Content = menu };
            owner.Show();
            menu.Measure(new(SurfaceWidth, SurfaceHeight));
            var popup = FindPopup(header)!;
            header.IsSubmenuOpen = true;
            var whileOpen = (popup.IsOpen, owner.OwnedWindows.Count, opened, closed);
            header.IsSubmenuOpen = false;
            var afterClose = (popup.IsOpen, owner.OwnedWindows.Count, opened, closed);
            owner.Close();
            return (whileOpen, afterClose);
        });

        await Assert.That(result.whileOpen).IsEqualTo((true, 1, 1, 0));
        await Assert.That(result.afterClose).IsEqualTo((false, 0, 1, 1));
    }

    /// <summary>Verifies the submenu follows the popup of the template when the popup closes by itself.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosingThePopupClosesTheSubmenu()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (menu, header, _) = CreateMenu();
            var owner = new Window { Content = menu };
            owner.Show();
            menu.Measure(new(SurfaceWidth, SurfaceHeight));
            var popup = FindPopup(header)!;
            header.IsSubmenuOpen = true;
            var staysOpen = popup.StaysOpen;
            popup.IsOpen = false;
            var open = header.IsSubmenuOpen;
            owner.Close();
            return (staysOpen, open);
        });

        await Assert.That(result.staysOpen).IsFalse();
        await Assert.That(result.open).IsFalse();
    }

    /// <summary>Verifies a menu item whose template is removed shows its submenu in its own popup again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovingTheTemplateReturnsToTheBuiltInSubmenu()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (menu, header, leaf) = CreateMenu();
            var owner = new Window { Content = menu };
            owner.Show();
            menu.Measure(new(SurfaceWidth, SurfaceHeight));
            var popup = FindPopup(header)!;
            var chrome = (Border)popup.Child!;
            header.IsSubmenuOpen = true;
            header.Template = null;
            var closedByChange = !header.IsSubmenuOpen && !popup.IsOpen;
            menu.Measure(new(SurfaceWidth, SurfaceHeight));
            header.IsSubmenuOpen = true;
            var builtIn = (header.IsSubmenuOpen, popup.IsOpen, owner.OwnedWindows.Count, IsDescendantOf(leaf, chrome));
            header.IsSubmenuOpen = false;
            owner.Close();
            return (closedByChange, builtIn);
        });

        await Assert.That(result.closedByChange).IsTrue();
        await Assert.That(result.builtIn).IsEqualTo((true, false, 1, false));
    }

    /// <summary>Verifies a template without the popup keeps the built-in submenu.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateWithoutThePopupKeepsTheBuiltInSubmenu()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var menu = new Menu();
            var header = new MenuItem { Header = "File", Template = new(typeof(MenuItem)) { Factory = static _ => new Border() } };
            _ = header.Items.Add(new MenuItem { Header = "Open" });
            _ = menu.Items.Add(header);
            var owner = new Window { Content = menu };
            owner.Show();
            menu.Measure(new(SurfaceWidth, SurfaceHeight));
            header.IsSubmenuOpen = true;
            var open = (header.IsSubmenuOpen, owner.OwnedWindows.Count);
            header.IsSubmenuOpen = false;
            owner.Close();
            return open;
        });

        await Assert.That(result).IsEqualTo((true, 1));
    }

    /// <summary>Creates a menu whose only header has a template with the popup part and one item.</summary>
    /// <returns>The menu, the header and the item of the header.</returns>
    private static (Menu Menu, MenuItem Header, MenuItem Leaf) CreateMenu()
    {
        var menu = new Menu();
        var header = new MenuItem { Header = "File", Template = new(typeof(MenuItem)) { Factory = CreateTree } };
        var leaf = new MenuItem { Header = "Open" };
        _ = header.Items.Add(leaf);
        _ = menu.Items.Add(header);
        return (menu, header, leaf);
    }

    /// <summary>Creates the template tree: a panel with the popup part, whose child shows the items.</summary>
    /// <param name="owner">The menu item.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTree(Control owner)
    {
        var popup = new Popup { Name = PopupName, Child = new Border { Child = new ItemsPresenter() } };
        var root = new Grid();
        _ = root.Children.Add(new Border());
        _ = root.Children.Add(popup);
        return root;
    }

    /// <summary>Finds the popup part among the visual descendants of an element.</summary>
    /// <param name="root">The element to search below.</param>
    /// <returns>The popup, or null.</returns>
    private static Popup? FindPopup(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is Popup { Name: PopupName } popup)
            {
                return popup;
            }

            if (FindPopup(child) is { } nested)
            {
                return nested;
            }
        }

        return null;
    }

    /// <summary>Determines whether an element is below another in the visual tree.</summary>
    /// <param name="element">The element.</param>
    /// <param name="ancestor">The possible ancestor.</param>
    /// <returns>Whether the ancestor is above the element.</returns>
    private static bool IsDescendantOf(DependencyObject element, DependencyObject ancestor)
    {
        for (var current = VisualTreeHelper.GetParent(element); current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }
}
