// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the item of a ribbon gallery.</summary>
public sealed class RibbonGalleryItemTests
{
    /// <summary>The content of an item.</summary>
    private const string Content = "Item";

    /// <summary>The key tip of an item.</summary>
    private const string KeyTip = "I";

    /// <summary>The title of the tooltip.</summary>
    private const string ToolTipTitle = "Title";

    /// <summary>The description in the tooltip.</summary>
    private const string ToolTipDescription = "Description";

    /// <summary>The name of the grid around the item.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the border that shows the state of the item.</summary>
    private const string OuterBorderName = "OuterBorder";

    /// <summary>The name of the border inside the outer one.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The name of the border that lies over a pressed item.</summary>
    private const string PressedStateOverlayName = "PressedStateOverlay";

    /// <summary>The time in milliseconds before the tooltip opens.</summary>
    private const int InitialShowDelay = 900;

    /// <summary>The name of the highlighted state property.</summary>
    private const string IsHighlighted = "IsHighlighted";

    /// <summary>The radius of the corners of the borders.</summary>
    private const double Corner = 2;

    /// <summary>The opacity of a disabled item.</summary>
    private const double DisabledOpacity = 0.5;

    /// <summary>The number of selection events after an item was selected, unselected and selected again.</summary>
    private const int Twice = 2;

    /// <summary>Verifies the properties are the properties of the ribbon control service and the key tip service, with their defaults.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesAreTheServiceProperties()
    {
        var item = new RibbonGalleryItem { KeyTip = KeyTip, CheckedBackground = Brushes.Orange, MouseOverBorderBrush = Brushes.Brown };

        await Assert.That(RibbonGalleryItem.RibbonProperty).IsSameReferenceAs(RibbonControlService.RibbonProperty);
        await Assert.That(RibbonGalleryItem.MouseOverBackgroundProperty).IsSameReferenceAs(RibbonControlService.MouseOverBackgroundProperty);
        await Assert.That(RibbonGalleryItem.PressedBorderBrushProperty).IsSameReferenceAs(RibbonControlService.PressedBorderBrushProperty);
        await Assert.That(RibbonGalleryItem.CheckedBorderBrushProperty).IsSameReferenceAs(RibbonControlService.CheckedBorderBrushProperty);
        await Assert.That(RibbonGalleryItem.ToolTipTitleProperty).IsSameReferenceAs(RibbonControlService.ToolTipTitleProperty);
        await Assert.That(RibbonGalleryItem.ToolTipFooterImageSourceProperty).IsSameReferenceAs(RibbonControlService.ToolTipFooterImageSourceProperty);
        await Assert.That(RibbonGalleryItem.KeyTipProperty).IsSameReferenceAs(KeyTipService.KeyTipProperty);
        await Assert.That(RibbonControlService.GetCheckedBackground(item)).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(RibbonControlService.GetMouseOverBorderBrush(item)).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(KeyTipService.GetKeyTip(item)).IsEqualTo(KeyTip);
        await Assert.That(item.IsSelected).IsFalse();
        await Assert.That(item.IsHighlighted).IsFalse();
        await Assert.That(item.IsPressed).IsFalse();
        await Assert.That(item.Ribbon).IsNull();
        await Assert.That(RibbonGalleryItem.IsHighlightedProperty.ReadOnly).IsTrue();
        await Assert.That(RibbonGalleryItem.IsPressedProperty.ReadOnly).IsTrue();
        await Assert.That(RibbonGalleryItem.IsSelectedProperty.GetMetadata(typeof(RibbonGalleryItem)) is FrameworkPropertyMetadata { BindsTwoWayByDefault: true }).IsTrue();
        await Assert.That(ToolTipService.GetShowOnDisabled(item)).IsTrue();
    }

    /// <summary>Verifies the default style: transparent brushes, a border of one, the brushes of the states from the ribbon and an item that takes focus.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleIsTheOneOfTheTheme()
    {
        var ribbon = new System.Windows.Controls.Ribbon.Ribbon
        {
            MouseOverBackground = Brushes.Orange,
            PressedBorderBrush = Brushes.Brown,
            CheckedBackground = Brushes.Green,
            CheckedBorderBrush = Brushes.Purple,
        };
        var item = Create(new());
        SetService(item, "SetRibbon", ribbon);

        await Assert.That(item.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(item.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(item.BorderThickness.Left).IsEqualTo(1);
        await Assert.That(item.Padding.Left).IsEqualTo(0);
        await Assert.That(item.FocusVisualStyle).IsNull();
        await Assert.That(item.Focusable).IsTrue();
        await Assert.That(item.MouseOverBackground).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(item.PressedBorderBrush).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(item.CheckedBackground).IsSameReferenceAs(Brushes.Green);
        await Assert.That(item.CheckedBorderBrush).IsSameReferenceAs(Brushes.Purple);
        await Assert.That(ToolTipService.GetInitialShowDelay(item)).IsEqualTo(InitialShowDelay);
    }

    /// <summary>Verifies the content alignment comes from the items control that holds the item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ContentAlignmentComesFromTheItemsControl()
    {
        var category = new RibbonGalleryCategory { HorizontalContentAlignment = HorizontalAlignment.Right, VerticalContentAlignment = VerticalAlignment.Bottom };
        var item = new RibbonGalleryItem();
        _ = category.Items.Add(item);
        _ = Create(item);

        await Assert.That(item.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Right);
        await Assert.That(item.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Bottom);
    }

    /// <summary>Verifies the template has the parts of the theme and shows the content with the corners of the theme.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateHasTheNamedParts()
    {
        var item = Create(new() { Content = Content });
        var grid = Find<Grid>(item, MainGridName);
        var outer = Find<Border>(item, OuterBorderName);
        var inner = Find<Border>(item, InnerBorderName);
        var overlay = Find<Border>(item, PressedStateOverlayName);
        var presenter = (ContentPresenter)inner.Child!;
        var shared = (Edge: outer.BorderBrush, Fill: outer.Background, Inner: inner.Background);

        await Assert.That(grid.SnapsToDevicePixels).IsTrue();
        await Assert.That(outer.CornerRadius.TopLeft).IsEqualTo(Corner);
        await Assert.That(inner.CornerRadius.TopLeft).IsEqualTo(Corner);
        await Assert.That(overlay.CornerRadius.TopLeft).IsEqualTo(Corner);
        await Assert.That(shared.Edge).IsSameReferenceAs(item.BorderBrush);
        await Assert.That(shared.Fill).IsSameReferenceAs(item.Background);
        await Assert.That(shared.Inner).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(overlay.Background).IsNull();
        await Assert.That(presenter.Content).IsEqualTo(Content);
        await Assert.That(presenter.RecognizesAccessKey).IsTrue();
        await Assert.That(presenter.Margin.Left).IsEqualTo(Twice);
    }

    /// <summary>Verifies a disabled item is dimmed and takes the dark text color.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisabledItemIsDimmed()
    {
        var item = Create(new() { Content = Content });
        var grid = Find<Grid>(item, MainGridName);

        item.IsEnabled = false;
        var disabled = (item.Opacity, Text: TextElement.GetForeground(grid));
        item.IsEnabled = true;
        var enabled = item.Opacity;

        await Assert.That(disabled.Opacity).IsEqualTo(DisabledOpacity);
        await Assert.That(((SolidColorBrush)disabled.Text).Color).IsEqualTo(Color.FromArgb(0xFF, 0x3F, 0x3F, 0x3F));
        await Assert.That(enabled).IsEqualTo(1);
    }

    /// <summary>Verifies a highlighted item takes the mouse over brushes, and a pressed one the pressed brushes and the overlay.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HighlightAndPressChangeTheBorders()
    {
        var item = Create(new()
        {
            Content = Content,
            MouseOverBackground = Brushes.Orange,
            MouseOverBorderBrush = Brushes.Brown,
            PressedBackground = Brushes.Blue,
            PressedBorderBrush = Brushes.Red,
        });
        var outer = Find<Border>(item, OuterBorderName);
        var overlay = Find<Border>(item, PressedStateOverlayName);
        var plain = (outer.Background, outer.BorderBrush);

        SetState(item, IsHighlighted, true);
        var highlighted = (Fill: outer.Background, Edge: outer.BorderBrush);
        SetState(item, "IsPressed", true);
        var pressed = (Fill: outer.Background, Edge: outer.BorderBrush, Overlay: ((SolidColorBrush)overlay.Background!).Color);
        SetState(item, "IsPressed", false);
        SetState(item, IsHighlighted, false);
        var restored = (outer.Background, outer.BorderBrush);

        await Assert.That(highlighted.Fill).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(highlighted.Edge).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(pressed.Fill).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(pressed.Edge).IsSameReferenceAs(Brushes.Red);
        await Assert.That(pressed.Overlay).IsEqualTo(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF));
        await Assert.That(overlay.Background).IsNull();
        await Assert.That(restored).IsEqualTo(plain);
    }

    /// <summary>Verifies a selected item takes the checked brushes, and lights its inner border while it is highlighted.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectedItemTakesTheCheckedBrushes()
    {
        var item = Create(new() { Content = Content, CheckedBackground = Brushes.Green, CheckedBorderBrush = Brushes.Purple });
        var outer = Find<Border>(item, OuterBorderName);
        var inner = Find<Border>(item, InnerBorderName);

        item.IsSelected = true;
        var selected = (Fill: outer.Background, Edge: outer.BorderBrush, Inner: inner.Background);
        SetState(item, IsHighlighted, true);
        var lit = inner.Background;
        item.IsSelected = false;
        var unlit = inner.Background;

        await Assert.That(selected.Fill).IsSameReferenceAs(Brushes.Green);
        await Assert.That(selected.Edge).IsSameReferenceAs(Brushes.Purple);
        await Assert.That(selected.Inner).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(lit).IsTypeOf<LinearGradientBrush>();
        await Assert.That(unlit).IsSameReferenceAs(Brushes.Transparent);
    }

    /// <summary>Verifies the key tip of an item and the access key of its text follow each other.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipAndAccessKeyFollowEachOther()
    {
        var fromContent = new RibbonGalleryItem { Content = "_Bold" };
        Sync(fromContent);
        var fromKeyTip = new RibbonGalleryItem { Content = "Italic", KeyTip = "I" };
        Sync(fromKeyTip);

        await Assert.That(fromContent.KeyTip).IsEqualTo("B");
        await Assert.That(fromKeyTip.Content).IsEqualTo("_Italic");
    }

    /// <summary>Verifies the tooltip properties build a ribbon tooltip.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToolTipPropertiesBuildARibbonToolTip()
    {
        var item = new RibbonGalleryItem();
        var without = item.ToolTip;

        item.ToolTipTitle = ToolTipTitle;
        item.ToolTipDescription = ToolTipDescription;
        var built = item.ToolTip as RibbonToolTip;

        await Assert.That(without).IsNull();
        await Assert.That(built).IsNotNull();
        await Assert.That((built!.Title, built.Description)).IsEqualTo((ToolTipTitle, ToolTipDescription));
    }

    /// <summary>Verifies the key tip is centered on the item, and typing it selects the item and asks the popups to close.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipIsCenteredAndSelectsTheItem()
    {
        var item = new RibbonGalleryItem { KeyTip = KeyTip };
        var dismissals = 0;
        RibbonControlService.AddDismissPopupHandler(item, (_, _) => dismissals++);

        var placement = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent };
        item.RaiseEvent(placement);
        var accessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent };
        item.RaiseEvent(accessed);

        await Assert.That((placement.KeyTipHorizontalPlacement, placement.KeyTipVerticalPlacement))
            .IsEqualTo((KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter, KeyTipVerticalPlacement.KeyTipCenterAtTargetCenter));
        await Assert.That(accessed.Handled).IsTrue();
        await Assert.That(item.IsSelected).IsTrue();
        await Assert.That(dismissals).IsEqualTo(1);
    }

    /// <summary>Verifies the selected and unselected events are raised by the gallery, which calls the protected methods that raise them.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectionEventsAreRaisedByTheirMethods()
    {
        var item = new RaisingItem();
        var selected = 0;
        var unselected = 0;
        item.Selected += (_, _) => selected++;
        item.Unselected += (_, _) => unselected++;

        item.RaiseSelected();
        item.RaiseUnselected();
        item.RaiseSelected();

        await Assert.That(selected).IsEqualTo(Twice);
        await Assert.That(unselected).IsEqualTo(1);
    }

    /// <summary>Verifies the enter key selects a highlighted item and asks the popups to close, and does nothing to an item that is not highlighted.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EnterSelectsAHighlightedItem()
    {
        var item = new RibbonGalleryItem();
        var dismissals = 0;
        RibbonControlService.AddDismissPopupHandler(item, (_, _) => dismissals++);
        var plain = new KeyEventArgs(Key.Enter) { RoutedEvent = UIElement.KeyDownEvent };
        item.RaiseEvent(plain);
        var untouched = (item.IsSelected, plain.Handled, dismissals);

        SetState(item, IsHighlighted, true);
        var highlighted = new KeyEventArgs(Key.Enter) { RoutedEvent = UIElement.KeyDownEvent };
        item.RaiseEvent(highlighted);

        await Assert.That(untouched).IsEqualTo((false, false, 0));
        await Assert.That(item.IsSelected).IsTrue();
        await Assert.That(highlighted.Handled).IsTrue();
        await Assert.That(dismissals).IsEqualTo(1);
    }

    /// <summary>Verifies the space key presses the item, and releasing it selects the item, unless the alt key is held.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SpacePressesAndSelectsTheItem()
    {
        var item = new RibbonGalleryItem();
        var down = new KeyEventArgs(Key.Space) { RoutedEvent = UIElement.KeyDownEvent };
        item.RaiseEvent(down);
        var pressed = (item.IsPressed, down.Handled, item.IsSelected);

        var up = new KeyEventArgs(Key.Space) { RoutedEvent = UIElement.KeyUpEvent };
        item.RaiseEvent(up);

        await Assert.That(pressed).IsEqualTo((true, true, false));
        await Assert.That(item.IsPressed).IsFalse();
        await Assert.That(item.IsSelected).IsTrue();
        await Assert.That(up.Handled).IsTrue();
    }

    /// <summary>Verifies a key that another element raised is not for the item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeysOfOtherElementsAreIgnored()
    {
        var item = new RibbonGalleryItem { Content = new Border() };
        var child = (Border)item.Content;
        var down = new KeyEventArgs(Key.Space) { RoutedEvent = UIElement.KeyDownEvent };

        child.RaiseEvent(down);

        await Assert.That(item.IsPressed).IsFalse();
        await Assert.That(item.IsSelected).IsFalse();
    }

    /// <summary>Verifies the automation peer describes the item as a list item with its key tip and its help text, and selects it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerDescribesTheItem()
    {
        var item = new RibbonGalleryItem { Content = Content, KeyTip = KeyTip, ToolTipTitle = ToolTipTitle, ToolTipDescription = ToolTipDescription };
        var peer = UIElementAutomationPeer.CreatePeerForElement(item)!;

        await Assert.That(peer).IsTypeOf<RibbonGalleryItemAutomationPeer>();
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonGalleryItem));
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.ListItem);
        await Assert.That(peer.GetAccessKey()).IsEqualTo(KeyTip);
        await Assert.That(peer.GetHelpText()).IsEqualTo(ToolTipDescription);
    }

    /// <summary>Verifies the data peer of an item selects, unselects and scrolls the container of the item, and refuses to add to a selection.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DataPeerWorksOnTheContainer()
    {
        var category = new ItemCategory();
        _ = category.Items.Add(Content);
        category.UpdateDefaultStyle();
        _ = category.ApplyTemplate();
        category.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var container = (RibbonGalleryItem)category.ItemContainerGenerator.ContainerFromIndex(0)!;
        var categoryPeer = (ItemsControlAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(category)!;
        var peer = new RibbonGalleryItemDataAutomationPeer(Content, categoryPeer, null);
        var selection = (ISelectionItemProvider)peer;

        var before = selection.IsSelected;
        selection.Select();
        var after = (selection.IsSelected, container.IsSelected);
        selection.RemoveFromSelection();
        var removed = container.IsSelected;
        var add = Assert.Throws<InvalidOperationException>(selection.AddToSelection);
        ((IScrollItemProvider)peer).ScrollIntoView();

        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonGalleryItem));
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.ListItem);
        await Assert.That(peer.GetPattern(PatternInterface.SelectionItem)).IsSameReferenceAs(peer);
        await Assert.That(peer.GetPattern(PatternInterface.ScrollItem)).IsSameReferenceAs(peer);
        await Assert.That(peer.GetPattern(PatternInterface.Value)).IsNull();
        await Assert.That(before).IsFalse();
        await Assert.That(after).IsEqualTo((true, true));
        await Assert.That(removed).IsFalse();
        await Assert.That(add).IsNotNull();
        await Assert.That(peer.ParentCategoryDataAutomationPeer).IsNull();
        await Assert.That(selection.SelectionContainer).IsNull();
    }

    /// <summary>Activates the default style of an item and applies its template.</summary>
    /// <param name="item">The item to prepare.</param>
    /// <returns>The same item, with its template applied.</returns>
    private static RibbonGalleryItem Create(RibbonGalleryItem item)
    {
        item.UpdateDefaultStyle();
        _ = item.ApplyTemplate();
        return item;
    }

    /// <summary>Finds a named element of the template of an item.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="item">The item.</param>
    /// <param name="name">The name of the element.</param>
    /// <returns>The element.</returns>
    private static T Find<T>(RibbonGalleryItem item, string name)
        where T : FrameworkElement => (T)item.Template!.FindName(name, item)!;

    /// <summary>Sets a property of the ribbon control service that only the ribbon sets, the way the ribbon does.</summary>
    /// <param name="item">The item.</param>
    /// <param name="setter">The name of the internal setter.</param>
    /// <param name="value">The value.</param>
    private static void SetService(RibbonGalleryItem item, string setter, object value) =>
        _ = typeof(RibbonControlService).GetMethod(setter, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [item, value]);

    /// <summary>Brings the key tip of an item and the access key of its content into line, as the category does when it prepares the item.</summary>
    /// <param name="item">The item.</param>
    private static void Sync(RibbonGalleryItem item) =>
        typeof(RibbonGalleryItem).GetMethod("SyncKeyTipAndContent", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(item, null);

    /// <summary>Sets one of the read-only state properties of an item, the way the input handling does.</summary>
    /// <param name="item">The item.</param>
    /// <param name="property">The name of the property.</param>
    /// <param name="value">The value.</param>
    private static void SetState(RibbonGalleryItem item, string property, bool value) =>
        typeof(RibbonGalleryItem).GetProperty(property)!.GetSetMethod(true)!.Invoke(item, [value]);

    /// <summary>A category that creates gallery items, as the real one does.</summary>
    private sealed class ItemCategory : RibbonGalleryCategory
    {
        /// <inheritdoc/>
        protected override DependencyObject GetContainerForItemOverride() => new RibbonGalleryItem();

        /// <inheritdoc/>
        protected override bool IsItemItsOwnContainerOverride(object item) => item is RibbonGalleryItem;
    }

    /// <summary>An item whose selection events a test raises, as the gallery does.</summary>
    private sealed class RaisingItem : RibbonGalleryItem
    {
        /// <summary>Raises the selected event.</summary>
        public void RaiseSelected() => OnSelected(new(SelectedEvent, this));

        /// <summary>Raises the unselected event.</summary>
        public void RaiseUnselected() => OnUnselected(new(UnselectedEvent, this));
    }
}
