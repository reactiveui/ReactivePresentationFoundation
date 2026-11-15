// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Media;
using System.Windows.Shapes;
using static RPF.Ribbon.Tests.RibbonApplicationMenuScene;
using Path = System.Windows.Shapes.Path;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the application menu of the ribbon: its properties, its default style and template, its parts, its containers, its separators and its key tips.</summary>
[NotInParallel]
public sealed class RibbonApplicationMenuTests
{
    /// <summary>A label.</summary>
    private const string Label = "File";

    /// <summary>The content of a pane.</summary>
    private const string Content = "pane";

    /// <summary>A plain item.</summary>
    private const string Plain = "plain";

    /// <summary>The name of the popup.</summary>
    private const string PopupName = "PART_Popup";

    /// <summary>The name of the toggle button.</summary>
    private const string ToggleName = "PART_ToggleButton";

    /// <summary>The name of the toggle button in the popup.</summary>
    private const string PopupToggleName = "PART_PopupToggleButton";

    /// <summary>The name of the placeholder of the submenus.</summary>
    private const string PlaceholderName = "PART_SubmenuPlaceholder";

    /// <summary>The name of the presenter of the auxiliary pane.</summary>
    private const string AuxiliaryName = "PART_AuxiliaryPaneContentPresenter";

    /// <summary>The name of the presenter of the footer pane.</summary>
    private const string FooterName = "PART_FooterPaneContentPresenter";

    /// <summary>The name of the scroll viewer around the items.</summary>
    private const string ScrollViewerName = "PART_SubMenuScrollViewer";

    /// <summary>The name of the border that places the popup.</summary>
    private const string CenterName = "CenterBorder";

    /// <summary>The height of the menu button.</summary>
    private const double ButtonHeight = 23;

    /// <summary>The width of the menu button.</summary>
    private const double ButtonWidth = 56;

    /// <summary>The height of the header row of the popup.</summary>
    private const double HeaderHeight = 24;

    /// <summary>The width of the auxiliary pane.</summary>
    private const double AuxiliaryWidth = 300;

    /// <summary>The width of the divider between the panes.</summary>
    private const double DividerWidth = 2;

    /// <summary>The offset of the toggle button of the popup, which puts it over the toggle button of the menu.</summary>
    private const double PopupToggleTop = -24;

    /// <summary>The left offset of the toggle button of the popup.</summary>
    private const double PopupToggleLeft = 3;

    /// <summary>The number of columns of the panes.</summary>
    private const int PaneColumns = 3;

    /// <summary>The number of rows of the popup.</summary>
    private const int PopupRows = 3;

    /// <summary>The number of children of the peer of a menu with both panes and no items.</summary>
    private const int PeerChildren = 3;

    /// <summary>The area the tests measure in.</summary>
    private const double Area = 400;

    /// <summary>The index of the gallery among the items of the tests of the containers.</summary>
    private const int GalleryIndex = 2;

    /// <summary>The index of the plain item among the items of the tests of the containers.</summary>
    private const int PlainIndex = 3;

    /// <summary>The index of the plain menu item among the items of the tests of the containers.</summary>
    private const int MenuItemIndex = 4;

    /// <summary>The number of types of roots of container templates that are refused.</summary>
    private const int RejectedTypes = 2;

    /// <summary>The index of the row of the footer.</summary>
    private const int FooterRow = 2;

    /// <summary>The thickness of the stroke of the arrow of the toggle button.</summary>
    private const double ArrowStroke = 0.5;

    /// <summary>The height of the header row of the popup.</summary>
    private static readonly GridLength HeaderLength = new(HeaderHeight);

    /// <summary>A row or column that takes the remaining space.</summary>
    private static readonly GridLength StarLength = new(1, GridUnitType.Star);

    /// <summary>The width of the divider between the panes.</summary>
    private static readonly GridLength DividerLength = new(DividerWidth);

    /// <summary>The width of the auxiliary pane.</summary>
    private static readonly GridLength AuxiliaryLength = new(AuxiliaryWidth);

    /// <summary>The radius of the corners of the toggle button.</summary>
    private static readonly CornerRadius TopRightCorner = new(0, 2, 0, 0);

    /// <summary>The color of the button.</summary>
    private static readonly Color AccentColor = Color.FromArgb(0xFF, 0x11, 0x4E, 0xAF);

    /// <summary>The thickness of the button.</summary>
    private static readonly Thickness UnitThickness = new(1);

    /// <summary>Verifies the content properties of the panes are plain properties that default to null and keep what they are given.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PaneContentPropertiesAreStored()
    {
        var template = new DataTemplate();
        var selector = new FixedTemplateSelector();
        var menu = new RibbonApplicationMenu();
        var defaults = (menu.AuxiliaryPaneContent, menu.AuxiliaryPaneContentTemplate, menu.AuxiliaryPaneContentTemplateSelector);
        var footerDefaults = (menu.FooterPaneContent, menu.FooterPaneContentTemplate, menu.FooterPaneContentTemplateSelector);

        menu.AuxiliaryPaneContent = Content;
        menu.AuxiliaryPaneContentTemplate = template;
        menu.AuxiliaryPaneContentTemplateSelector = selector;
        menu.FooterPaneContent = Label;
        menu.FooterPaneContentTemplate = template;
        menu.FooterPaneContentTemplateSelector = selector;

        await Assert.That(defaults.AuxiliaryPaneContent).IsNull();
        await Assert.That(defaults.AuxiliaryPaneContentTemplate).IsNull();
        await Assert.That(defaults.AuxiliaryPaneContentTemplateSelector).IsNull();
        await Assert.That(footerDefaults.FooterPaneContent).IsNull();
        await Assert.That(footerDefaults.FooterPaneContentTemplate).IsNull();
        await Assert.That(footerDefaults.FooterPaneContentTemplateSelector).IsNull();
        await Assert.That(menu.AuxiliaryPaneContent).IsEqualTo(Content);
        await Assert.That(menu.AuxiliaryPaneContentTemplate).IsSameReferenceAs(template);
        await Assert.That(menu.AuxiliaryPaneContentTemplateSelector).IsSameReferenceAs(selector);
        await Assert.That(menu.FooterPaneContent).IsEqualTo(Label);
        await Assert.That(menu.FooterPaneContentTemplate).IsSameReferenceAs(template);
        await Assert.That(menu.FooterPaneContentTemplateSelector).IsSameReferenceAs(selector);
        await Assert.That(RibbonApplicationMenu.AuxiliaryPaneContentProperty.OwnerType).IsEqualTo(typeof(RibbonApplicationMenu));
        await Assert.That(RibbonApplicationMenu.FooterPaneContentTemplateSelectorProperty.PropertyType).IsEqualTo(typeof(DataTemplateSelector));
    }

    /// <summary>Verifies the menu is a menu button and is not what a control group, the quick access tool bar or a resizable drop down need.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UnsupportedPropertiesAreCoercedToFalse()
    {
        var menu = new RibbonApplicationMenu { CanUserResizeVertically = true, CanUserResizeHorizontally = true, CanAddToQuickAccessToolBarDirectly = true };
        _ = typeof(RibbonMenuButton).GetProperty(nameof(RibbonMenuButton.IsInControlGroup))!.GetSetMethod(true)!.Invoke(menu, [true]);
        _ = typeof(RibbonMenuButton).GetProperty(nameof(RibbonMenuButton.IsInQuickAccessToolBar))!.GetSetMethod(true)!.Invoke(menu, [true]);

        await Assert.That(menu).IsAssignableTo<RibbonMenuButton>();
        await Assert.That(menu.CanUserResizeVertically).IsFalse();
        await Assert.That(menu.CanUserResizeHorizontally).IsFalse();
        await Assert.That(menu.CanAddToQuickAccessToolBarDirectly).IsFalse();
        await Assert.That(menu.IsInControlGroup).IsFalse();
        await Assert.That(menu.IsInQuickAccessToolBar).IsFalse();
    }

    /// <summary>Verifies the default style: a small button in the color of the ribbon, with a tooltip that is off while the popup is open.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleIsTheOneOfTheTheme()
    {
        var menu = Prepare(new RibbonApplicationMenu { Label = Label });

        await Assert.That(menu.Height).IsEqualTo(ButtonHeight);
        await Assert.That(menu.Width).IsEqualTo(ButtonWidth);
        await Assert.That(menu.BorderThickness).IsEqualTo(UnitThickness);
        await Assert.That(((SolidColorBrush?)menu.Background)?.Color).IsEqualTo((Color?)AccentColor);
        await Assert.That(((SolidColorBrush?)menu.BorderBrush)?.Color).IsEqualTo((Color?)AccentColor);
        await Assert.That(menu.FocusVisualStyle).IsNull();
        await Assert.That(ToolTipService.GetIsEnabled(menu)).IsTrue();
    }

    /// <summary>Verifies the template has the parts the menu needs.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateHasTheNamedParts()
    {
        var menu = Prepare(new RibbonApplicationMenu());
        var toggle = Find<RibbonToggleButton>(menu, ToggleName);
        var placeholder = Find<Border>(menu, PlaceholderName);
        var auxiliary = Find<ContentPresenter>(menu, AuxiliaryName);
        var footer = Find<ContentPresenter>(menu, FooterName);

        await Assert.That(Find<Popup>(menu, PopupName)).IsNotNull();
        await Assert.That(Find<RibbonToggleButton>(menu, PopupToggleName)).IsNotNull();
        await Assert.That(Find<ScrollViewer>(menu, ScrollViewerName)).IsNotNull();
        await Assert.That(Find<Thumb>(menu, "PART_ResizeThumb")).IsNotNull();
        await Assert.That(Internal<RibbonToggleButton>(menu, "PartToggleButton")).IsSameReferenceAs(toggle);
        await Assert.That(Internal<FrameworkElement>(menu, "SubmenuPlaceholder")).IsSameReferenceAs(placeholder);
        await Assert.That(Internal<UIElement>(menu, "AuxiliaryPaneHost")).IsSameReferenceAs(auxiliary);
        await Assert.That(Internal<UIElement>(menu, "FooterPaneHost")).IsSameReferenceAs(footer);
        await Assert.That(Internal<ScrollViewer>(menu, "SubMenuScrollViewer")).IsSameReferenceAs(Find<ScrollViewer>(menu, ScrollViewerName));
        await Assert.That(Internal<Popup>(menu, nameof(Popup))).IsSameReferenceAs(Find<Popup>(menu, PopupName));
    }

    /// <summary>Verifies the toggle button of the menu takes its tooltips, its image and its size from the menu.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToggleButtonFollowsTheMenu()
    {
        var image = new DrawingImage();
        var menu = Prepare(new RibbonApplicationMenu { ToolTipTitle = Label, ToolTipDescription = Content, SmallImageSource = image });
        var toggle = Find<RibbonToggleButton>(menu, ToggleName);

        await Assert.That(toggle.ToolTipTitle).IsEqualTo(Label);
        await Assert.That(toggle.ToolTipDescription).IsEqualTo(Content);
        await Assert.That(toggle.SmallImageSource).IsSameReferenceAs(image);
        await Assert.That((toggle.Height, toggle.Width)).IsEqualTo((ButtonHeight, ButtonWidth));
        await Assert.That(toggle.ClickMode).IsEqualTo(ClickMode.Press);
        await Assert.That(toggle.VerticalAlignment).IsEqualTo(VerticalAlignment.Bottom);
    }

    /// <summary>Verifies the toggle button of the popup is placed in the header of the popup, takes the properties of the menu and cannot get the focus.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PopupToggleButtonIsInTheHeader()
    {
        var menu = Prepare(new RibbonApplicationMenu());
        AutomationProperties.SetName(menu, Label);
        var popupToggle = Find<RibbonToggleButton>(menu, PopupToggleName);

        await Assert.That(Canvas.GetTop(popupToggle)).IsEqualTo(PopupToggleTop);
        await Assert.That(Canvas.GetLeft(popupToggle)).IsEqualTo(PopupToggleLeft);
        await Assert.That(popupToggle.Focusable).IsFalse();
        await Assert.That((popupToggle.Height, popupToggle.Width)).IsEqualTo((ButtonHeight, ButtonWidth));
        await Assert.That(AutomationProperties.GetName(popupToggle)).IsEqualTo(Label);
        await Assert.That(popupToggle.Parent).IsTypeOf<Canvas>();
    }

    /// <summary>Verifies the popup is placed at the thin border at the top of the button, and the borders and the panes are arranged as in the theme.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PopupHasTheHeaderThePanesAndTheFooter()
    {
        var menu = Prepare(new RibbonApplicationMenu());
        var popup = Find<Popup>(menu, PopupName);
        var center = Find<Border>(menu, CenterName);
        var popupBorder = Find<Border>(menu, "PopupBorder");
        var rows = ((Grid)popupBorder.Child!).RowDefinitions;
        var panes = (Grid)Find<Border>(menu, "MainPaneBorder").Parent;
        var footer = Find<Border>(menu, "FooterBorder");
        var overlay = Find<Border>(menu, "FooterOverlayBorder");

        await Assert.That(popup.PlacementTarget).IsSameReferenceAs(center);
        await Assert.That(popup.AllowsTransparency).IsTrue();
        await Assert.That(center.Height).IsEqualTo(1);
        await Assert.That(center.VerticalAlignment).IsEqualTo(VerticalAlignment.Top);
        await Assert.That(rows.Count).IsEqualTo(PopupRows);
        await Assert.That(rows[0].Height).IsEqualTo(HeaderLength);
        await Assert.That(rows[1].Height).IsEqualTo(StarLength);
        await Assert.That(rows[2].Height).IsEqualTo(GridLength.Auto);
        await Assert.That(panes.ColumnDefinitions.Count).IsEqualTo(PaneColumns);
        await Assert.That(panes.ColumnDefinitions[1].Width).IsEqualTo(DividerLength);
        await Assert.That(panes.ColumnDefinitions[2].Width).IsEqualTo(AuxiliaryLength);
        await Assert.That(Grid.GetRow(footer)).IsEqualTo(FooterRow);
        await Assert.That(Grid.GetRow(overlay)).IsEqualTo(0);
    }

    /// <summary>Verifies the panes show the content, the templates and the template selectors of the menu.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PanesShowTheirContent()
    {
        var template = new DataTemplate();
        var selector = new FixedTemplateSelector();
        var menu = Prepare(new RibbonApplicationMenu { AuxiliaryPaneContent = Content, FooterPaneContent = Label, AuxiliaryPaneContentTemplate = template });
        menu.FooterPaneContentTemplateSelector = selector;
        var auxiliary = Find<ContentPresenter>(menu, AuxiliaryName);
        var footer = Find<ContentPresenter>(menu, FooterName);
        var placeholder = Find<Border>(menu, PlaceholderName);

        menu.AuxiliaryPaneContent = Plain;

        await Assert.That(auxiliary.Content).IsEqualTo(Plain);
        await Assert.That(auxiliary.ContentTemplate).IsSameReferenceAs(template);
        await Assert.That(footer.Content).IsEqualTo(Label);
        await Assert.That(footer.ContentTemplateSelector).IsSameReferenceAs(selector);
        await Assert.That(auxiliary.Parent).IsSameReferenceAs(placeholder);
        await Assert.That(footer.MinHeight).IsEqualTo(DividerWidth * PopupRows * DividerWidth);
    }

    /// <summary>Verifies the containers: the application items, the separators and the galleries are their own, anything else is wrapped in an application menu item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemsGetApplicationContainers()
    {
        var menu = Prepare(new RibbonApplicationMenu());
        _ = menu.Items.Add(new RibbonApplicationMenuItem { Header = "a" });
        _ = menu.Items.Add(new RibbonSeparator());
        _ = menu.Items.Add(new RibbonGallery());
        _ = menu.Items.Add(Plain);
        _ = menu.Items.Add(new RibbonMenuItem());
        _ = menu.Items.Add(new RibbonApplicationSplitMenuItem());
        menu.Measure(new(Area, Area));
        var generator = menu.ItemContainerGenerator;
        var containers = new List<DependencyObject?>();
        for (var i = 0; i < menu.Items.Count; i++)
        {
            containers.Add(generator.ContainerFromIndex(i));
        }

        await Assert.That(containers[0]).IsTypeOf<RibbonApplicationMenuItem>();
        await Assert.That(containers[1]).IsTypeOf<RibbonSeparator>();
        await Assert.That(containers[GalleryIndex]).IsTypeOf<RibbonGallery>();
        await Assert.That(((RibbonApplicationMenuItem)containers[PlainIndex]!).Header).IsEqualTo(Plain);
        await Assert.That(containers[MenuItemIndex]).IsTypeOf<RibbonApplicationMenuItem>();
        await Assert.That(containers[MenuItemIndex]).IsNotSameReferenceAs(menu.Items[MenuItemIndex]);
        await Assert.That(containers[PlainIndex + MenuItemIndex - PlainIndex + 1]).IsTypeOf<RibbonApplicationSplitMenuItem>();
        await Assert.That(menu.HasGallery).IsTrue();
        await Assert.That(((RibbonApplicationMenuItem)containers[0]!).Level).IsEqualTo(RibbonApplicationMenuItemLevel.Top);
    }

    /// <summary>Verifies the style of the items applies to the application menu items, not to the separators, the galleries and the split items.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemContainerStyleAppliesToApplicationMenuItemsOnly()
    {
        var owner = new RibbonApplicationMenu();

        await Assert.That(AppliesItemContainerStyle(owner, new RibbonApplicationMenuItem())).IsTrue();
        await Assert.That(AppliesItemContainerStyle(owner, new RibbonApplicationSplitMenuItem())).IsFalse();
        await Assert.That(AppliesItemContainerStyle(owner, new RibbonSeparator())).IsFalse();
        await Assert.That(AppliesItemContainerStyle(owner, new RibbonGallery())).IsFalse();
    }

    /// <summary>Verifies a container made from a template must be an application menu item, a split item, a separator or a gallery.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ContainerTemplateMustProduceAnApplicationContainer()
    {
        FrameworkElementFactoryTypeRegistry.Register(typeof(Button));
        FrameworkElementFactoryTypeRegistry.Register(typeof(RibbonSeparator));
        FrameworkElementFactoryTypeRegistry.Register(typeof(RibbonMenuItem));
        var accepting = new RibbonApplicationMenu { UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new FixedSelector(typeof(RibbonSeparator)) };
        _ = accepting.Items.Add(Plain);
        var container = accepting.ItemContainerGenerator.ContainerFromIndex(0);
        var messages = new List<string>();
        foreach (var rejectedType in new[] { typeof(Button), typeof(RibbonMenuItem) })
        {
            var rejecting = new RibbonApplicationMenu { UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new FixedSelector(rejectedType) };
            _ = rejecting.Items.Add(Plain);
            try
            {
                _ = rejecting.ItemContainerGenerator.ContainerFromIndex(0);
            }
            catch (InvalidOperationException exception)
            {
                messages.Add(exception.Message);
            }
        }

        await Assert.That(container).IsTypeOf<RibbonSeparator>();
        await Assert.That(messages.Count).IsEqualTo(RejectedTypes);
        await Assert.That(messages[0]).Contains(nameof(RibbonApplicationMenu));
        await Assert.That(messages[0]).Contains(nameof(RibbonApplicationMenuItem));
    }

    /// <summary>Verifies a separator with a label of the menu shows the label in bold on the colors of the ribbon, and one without a label is a line.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SeparatorsHaveTheStyleOfTheMenu()
    {
        var menu = Prepare(new RibbonApplicationMenu());
        var labeled = new RibbonSeparator { Label = Label };
        var line = new RibbonSeparator();
        _ = menu.Items.Add(labeled);
        _ = menu.Items.Add(line);
        menu.Measure(new(Area, Area));
        _ = menu.ItemContainerGenerator.ContainerFromIndex(0);
        _ = menu.ItemContainerGenerator.ContainerFromIndex(1);
        var key = Internal<object>(labeled, "DefaultStyleKeyInternal");
        _ = Prepare(labeled);
        _ = Prepare(line);

        await Assert.That(key).IsEqualTo(MenuItem.SeparatorStyleKey);
        await Assert.That(labeled.Focusable).IsFalse();
        await Assert.That(labeled.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(Find<TextBlock>(labeled, "Text").Text).IsEqualTo(Label);
        await Assert.That(line.Template!.FindName(nameof(System.Windows.Shapes.Line), line)).IsNotNull();
        await Assert.That(line.Template.FindName("Text", line)).IsNull();
    }

    /// <summary>Verifies the toggle button draws the rounded top corner and the arrow in the foreground of the button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToggleButtonDrawsTheCornerAndTheArrow()
    {
        var menu = Prepare(new RibbonApplicationMenu());
        var toggle = Find<RibbonToggleButton>(menu, ToggleName);
        _ = toggle.ApplyTemplate();
        var outer = (Border)toggle.Template!.FindName("OuterBorder", toggle)!;
        var arrow = (Path)toggle.Template.FindName("DownArrow", toggle)!;

        await Assert.That(outer.CornerRadius).IsEqualTo(TopRightCorner);
        await Assert.That(outer.Background).IsSameReferenceAs(menu.Background);
        await Assert.That(arrow.Fill).IsSameReferenceAs(toggle.Foreground);
        await Assert.That(arrow.StrokeThickness).IsEqualTo(ArrowStroke);
    }

    /// <summary>Verifies the key tip is placed at the center of the button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipIsAtTheCenterOfTheButton()
    {
        var menu = Prepare(new RibbonApplicationMenu());
        var own = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = menu };
        menu.RaiseEvent(own);

        await Assert.That(own.KeyTipHorizontalPlacement).IsEqualTo(KeyTipHorizontalPlacement.KeyTipLeftAtTargetCenter);
        await Assert.That(own.KeyTipVerticalPlacement).IsEqualTo(KeyTipVerticalPlacement.KeyTipTopAtTargetCenter);
        await Assert.That((own.KeyTipHorizontalOffset, own.KeyTipVerticalOffset)).IsEqualTo((0.0, 0.0));
    }

    /// <summary>Verifies the peer of the menu has the children of the menu button and the content of the two panes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerHasThePanesAmongItsChildren()
    {
        var menu = Prepare(new RibbonApplicationMenu { AuxiliaryPaneContent = Content, FooterPaneContent = Label });
        var peer = System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(menu);
        var children = peer!.GetChildren()!;

        await Assert.That(peer).IsTypeOf<System.Windows.Automation.Peers.RibbonApplicationMenuAutomationPeer>();
        await Assert.That(children.Count).IsEqualTo(PeerChildren);
    }

    /// <summary>Selects a template for every content.</summary>
    private sealed class FixedTemplateSelector : DataTemplateSelector
    {
        /// <inheritdoc/>
        public override DataTemplate? SelectTemplate(object? item, DependencyObject container) => null;
    }
}
