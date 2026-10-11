// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Windows.Themes;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the filter menu button of the gallery: its default style, its template, how it shows the current filter of its gallery, and its key tip.</summary>
[NotInParallel]
public sealed class RibbonFilterMenuButtonTests
{
    /// <summary>The name of the toggle button.</summary>
    private const string ToggleName = "PART_ToggleButton";

    /// <summary>The name of the filter menu button in the template of a gallery.</summary>
    private const string FilterButtonName = "PART_FilterMenuButton";

    /// <summary>The name of the item that shows the current filter.</summary>
    private const string CurrentFilterItemName = "PART_CurrentFilterItem";

    /// <summary>The name of the label that draws the arrow of the toggle button.</summary>
    private const string TwoLineTextName = "TwoLineText";

    /// <summary>The number of items of the categories of the tests of the gallery.</summary>
    private const int ItemCount = 2;

    /// <summary>The width of the gallery.</summary>
    private const double GalleryWidth = 300;

    /// <summary>The height of the gallery.</summary>
    private const double GalleryHeight = 200;

    /// <summary>The space the shadow takes on the right and below the popup.</summary>
    private const double ShadowSize = 5;

    /// <summary>The padding of the button at the left.</summary>
    private const double LeftPadding = 6;

    /// <summary>The height of a line of the label of the toggle button.</summary>
    private const double LineHeight = 13;

    /// <summary>Verifies the default style: white text on gray, no colors of the mouse, stretched, and it cannot be added to the quick access toolbar directly.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleIsTheOneOfTheTheme()
    {
        var button = Prepare(new());

        await Assert.That(button.Foreground).IsSameReferenceAs(Brushes.White);
        await Assert.That(((SolidColorBrush)button.Background!).Color).IsEqualTo(Color.FromArgb(0xFF, 0x95, 0x95, 0x95));
        await Assert.That(button.BorderThickness.Left).IsEqualTo(1);
        await Assert.That(button.MouseOverBorderBrush).IsNull();
        await Assert.That(button.MouseOverBackground).IsNull();
        await Assert.That(button.FocusVisualStyle).IsNull();
        await Assert.That(button.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Stretch);
        await Assert.That(button.Padding.Left).IsEqualTo(LeftPadding);
        await Assert.That(button.CanAddToQuickAccessToolBarDirectly).IsFalse();
        await Assert.That(Internal<RibbonMenuItem>(button, "CurrentFilterItem")).IsNull();
    }

    /// <summary>Verifies the template has the toggle button, which follows the button, and the popup with the foreground of its gallery.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateHasTheToggleButtonAndThePopup()
    {
        var button = Prepare(new() { Label = "Filter", BorderBrush = Brushes.Red });
        var toggle = Find<RibbonToggleButton>(button, ToggleName);
        var popup = Find<Popup>(button, "PART_Popup");
        var shadow = Find<SystemDropShadowChrome>(button, "Shadow");

        await Assert.That(toggle.Label).IsEqualTo("Filter");
        await Assert.That(toggle.Foreground).IsSameReferenceAs(Brushes.White);
        await Assert.That(toggle.BorderBrush).IsSameReferenceAs(Brushes.Red);
        await Assert.That(toggle.BorderThickness.Left).IsEqualTo(1);
        await Assert.That(toggle.ClickMode).IsEqualTo(ClickMode.Press);
        await Assert.That(RibbonTwoLineText.GetPathData(toggle)).IsNotNull();
        await Assert.That(popup.Placement).IsEqualTo(PlacementMode.Bottom);
        await Assert.That((popup.HorizontalOffset, popup.VerticalOffset)).IsEqualTo((1.0, -1.0));
        await Assert.That(popup.Child).IsSameReferenceAs(shadow);
        await Assert.That(KeyTipService.GetIsKeyTipScope(shadow)).IsTrue();
        await Assert.That(Find<ScrollViewer>(button, "PART_SubMenuScrollViewer")).IsNotNull();
    }

    /// <summary>Verifies the template of the toggle button shows the current filter beside the arrow, with the item that cannot be hit or focused.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToggleButtonShowsTheCurrentFilterBesideTheArrow()
    {
        var button = Prepare(new());
        var toggle = Find<RibbonToggleButton>(button, ToggleName);
        toggle.Foreground = Brushes.Orange;
        _ = toggle.ApplyTemplate();
        var item = (RibbonMenuItem)toggle.Template!.FindName(CurrentFilterItemName, toggle)!;
        var text = (RibbonTwoLineText)toggle.Template.FindName(TwoLineTextName, toggle)!;

        await Assert.That(item.IsHitTestVisible).IsFalse();
        await Assert.That(item.Focusable).IsFalse();
        await Assert.That(Grid.GetColumn(text)).IsEqualTo(1);
        await Assert.That(text.LineHeight).IsEqualTo(LineHeight);
        await Assert.That(text.PathFill).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(text.PathStroke).IsSameReferenceAs(Brushes.Orange);
            }

    /// <summary>Verifies the button of a gallery in a shown window finds the item that shows the current filter and shows the current filter in it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemShowsTheCurrentFilterOfTheGallery()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount, ItemCount);
        gallery.CanUserFilter = true;
        var window = new Window { Content = gallery, Width = GalleryWidth, Height = GalleryHeight };
        window.Show();
        RibbonMenuScene.Pump();
        var button = (RibbonFilterMenuButton)gallery.Template!.FindName(FilterButtonName, gallery)!;
        var toggle = Find<RibbonToggleButton>(button, ToggleName);
        var item = Internal<RibbonMenuItem>(button, "CurrentFilterItem");
        var second = RibbonGalleryScene.CategoryAt(gallery, 1);

        var initial = item?.Header;
        RibbonGallery.FilterCommand.Execute(second.Header, gallery);
        var filtered = (Header: item?.Header, toggle.Content);
        window.Close();

        await Assert.That(item).IsNotNull();
        await Assert.That(initial).IsSameReferenceAs(RibbonGallery.AllFilterItem);
        await Assert.That(filtered.Header).IsEqualTo(second.Header);
        await Assert.That(filtered.Content).IsEqualTo(second.Header);
    }

    /// <summary>Verifies a request to dismiss all popups is handled by the button, so that the popup of the gallery stays open.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DismissRequestStopsAtTheButton()
    {
        var button = new RibbonFilterMenuButton();
        var window = new Window { Content = button, Width = GalleryWidth, Height = GalleryHeight };
        window.Show();
        RibbonMenuScene.Pump();
        var always = new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.Always) { RoutedEvent = RibbonControlService.DismissPopupEvent, Source = button };

        button.RaiseEvent(always);
        window.Close();

        await Assert.That(always.Handled).IsTrue();
    }

    /// <summary>Verifies the foreground follows the keyboard focus within the button: yellow with the focus in a closed button, white while the drop down is open.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ForegroundFollowsTheKeyboardFocusWithin()
    {
        var button = new RibbonFilterMenuButton();
        var inPopup = new RibbonMenuItem { Header = "All" };
        _ = button.Items.Add(inPopup);
        var window = new Window { Content = button, Width = GalleryWidth, Height = GalleryHeight };
        window.Show();
        RibbonMenuScene.Pump();
        var toggle = Find<RibbonToggleButton>(button, ToggleName);

        var before = ((SolidColorBrush)button.Foreground!).Color;
        _ = toggle.Focus();
        var focused = (button.IsKeyboardFocusWithin, ((SolidColorBrush)button.Foreground!).Color);
        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var focusedInPopup = inPopup.Focus();
        var inside = (focusedInPopup, button.IsKeyboardFocusWithin, ((SolidColorBrush)button.Foreground!).Color);
        button.IsDropDownOpen = false;
        _ = Keyboard.Focus(null);
        var left = (button.IsKeyboardFocusWithin, ((SolidColorBrush)button.Foreground!).Color);
        window.Close();

        var yellow = Color.FromArgb(0xFF, 0xFF, 0xD2, 0x32);
        await Assert.That(before).IsEqualTo(Colors.White);
        await Assert.That(focused).IsEqualTo((true, yellow));
        await Assert.That(inside).IsEqualTo((true, true, Colors.White));
        await Assert.That(left).IsEqualTo((false, Colors.White));
    }

    /// <summary>Verifies the key tip of the button is placed at its middle.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipIsAtTheMiddle()
    {
        var button = Prepare(new());
        var own = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = button };

        button.RaiseEvent(own);

        await Assert.That(own.KeyTipHorizontalPlacement).IsEqualTo(KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter);
        await Assert.That(own.KeyTipVerticalPlacement).IsEqualTo(KeyTipVerticalPlacement.KeyTipCenterAtTargetCenter);
    }

    /// <summary>Verifies the popup has the shadow of the system while it has one.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PopupShadowFollowsThePopup()
    {
        var button = Prepare(new());
        var shadow = Find<SystemDropShadowChrome>(button, "Shadow");
        var popup = Find<Popup>(button, "PART_Popup");

        var expected = popup.HasDropShadow ? ShadowSize : 0.0;

        await Assert.That(shadow.Margin.Right).IsEqualTo(expected);
        await Assert.That(shadow.Margin.Bottom).IsEqualTo(expected);
    }

    /// <summary>Reads an internal property of a button.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="button">The button.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static T? Internal<T>(object button, string name) => (T?)button.GetType().GetProperty(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(button);

    /// <summary>Gives a filter menu button its default style and builds the visual tree of its template.</summary>
    /// <param name="button">The button.</param>
    /// <returns>The same button, with its template applied.</returns>
    private static RibbonFilterMenuButton Prepare(RibbonFilterMenuButton button)
    {
        button.UpdateDefaultStyle();
        _ = button.ApplyTemplate();
        return button;
    }

    /// <summary>Finds a part of the template of a button.</summary>
    /// <typeparam name="T">The type of the part.</typeparam>
    /// <param name="button">The button.</param>
    /// <param name="name">The name of the part.</param>
    /// <returns>The part.</returns>
    private static T Find<T>(RibbonFilterMenuButton button, string name)
        where T : FrameworkElement => (T)button.Template!.FindName(name, button)!;
}
