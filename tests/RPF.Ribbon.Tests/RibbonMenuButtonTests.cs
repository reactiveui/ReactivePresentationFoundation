// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using System.Windows.Media;
using Microsoft.Windows.Themes;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the menu button of the ribbon: its properties, container generation, default style and template.</summary>
[NotInParallel]
public sealed class RibbonMenuButtonTests
{
    /// <summary>A label.</summary>
    private const string Label = "Paste";

    /// <summary>A key tip.</summary>
    private const string KeyTip = "V";

    /// <summary>An item that is not its own container.</summary>
    private const string Plain = "plain";

    /// <summary>The name of the toggle button.</summary>
    private const string ToggleName = "PART_ToggleButton";

    /// <summary>The name of the border that holds the thumb that resizes the drop down.</summary>
    private const string ResizeControlName = "ResizeControl";

    /// <summary>The name of the grid that holds the whole button.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The index of the gallery among the items of the tests of the containers.</summary>
    private const int GalleryIndex = 2;

    /// <summary>The index of the row of the resize control, below the items.</summary>
    private const int ResizeRow = 2;

    /// <summary>The number of items of the tests of the containers.</summary>
    private const int ItemCount = 3;

    /// <summary>The initial delay of the tooltip of a ribbon control.</summary>
    private const int ShowDelay = 900;

    /// <summary>The space the shadow takes on the right and below the popup.</summary>
    private const double ShadowSize = 5;

    /// <summary>The padding of the button at the left and the right.</summary>
    private const double HorizontalPadding = 2;

    /// <summary>The side of the area a button is laid out in.</summary>
    private const double Area = 400;

    /// <summary>Verifies the button shares the properties of the ribbon control service and the key tip service, and its defaults.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesAreTheServiceProperties()
    {
        var button = new RibbonMenuButton { Label = Label, KeyTip = KeyTip };

        await Assert.That(RibbonMenuButton.LabelProperty).IsSameReferenceAs(RibbonControlService.LabelProperty);
        await Assert.That(RibbonMenuButton.KeyTipProperty).IsSameReferenceAs(KeyTipService.KeyTipProperty);
        await Assert.That(RibbonMenuButton.ControlSizeDefinitionProperty).IsSameReferenceAs(RibbonControlService.ControlSizeDefinitionProperty);
        await Assert.That(RibbonMenuButton.FocusedBackgroundProperty).IsSameReferenceAs(RibbonControlService.FocusedBackgroundProperty);
        await Assert.That(RibbonMenuButton.IsDropDownOpenProperty).IsSameReferenceAs(ComboBox.IsDropDownOpenProperty);
        await Assert.That(RibbonControlService.GetLabel(button)).IsEqualTo(Label);
        await Assert.That(KeyTipService.GetKeyTip(button)).IsEqualTo(KeyTip);
        await Assert.That(button.CanAddToQuickAccessToolBarDirectly).IsTrue();
        await Assert.That(button.IsDropDownOpen).IsFalse();
        await Assert.That(button.IsDropDownPositionedAbove).IsFalse();
        await Assert.That(button.HasGallery).IsFalse();
        await Assert.That(button.IsInControlGroup).IsFalse();
        await Assert.That(button.IsInQuickAccessToolBar).IsFalse();
        await Assert.That(button.IsMainMenu).IsFalse();
        await Assert.That(button.Ribbon).IsNull();
        await Assert.That(double.IsNaN(button.DropDownHeight)).IsTrue();
        await Assert.That(button.CanUserResizeHorizontally).IsFalse();
        await Assert.That(button.CanUserResizeVertically).IsFalse();
    }

    /// <summary>Verifies the height of the drop down is NaN, or a finite height that is not negative.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DropDownHeightMustBeAValidHeight()
    {
        var button = new RibbonMenuButton { DropDownHeight = Area };

        var negative = Assert.Throws<ArgumentException>(() => button.DropDownHeight = -1);
        var infinite = Assert.Throws<ArgumentException>(() => button.DropDownHeight = double.PositiveInfinity);
        button.DropDownHeight = double.NaN;

        await Assert.That(negative).IsNotNull();
        await Assert.That(infinite).IsNotNull();
        await Assert.That(double.IsNaN(button.DropDownHeight)).IsTrue();
    }

    /// <summary>Verifies the default style: a transparent button with the brushes of its states from its ribbon and a small size for the quick access toolbar.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleIsTheOneOfTheTheme()
    {
        var ribbon = new WpfRibbon { MouseOverBackground = Brushes.Orange, PressedBorderBrush = Brushes.Brown, FocusedBackground = Brushes.Green };
        var button = Prepare(new());
        var toolBarSize = button.QuickAccessToolBarControlSizeDefinition;

        SetService(button, "SetRibbon", ribbon);

        await Assert.That(button.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(button.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(button.BorderThickness.Left).IsEqualTo(1);
        await Assert.That(button.FocusVisualStyle).IsNull();
        await Assert.That(button.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Center);
        await Assert.That((button.Padding.Left, button.Padding.Top)).IsEqualTo((HorizontalPadding, 0.0));
        await Assert.That(toolBarSize.ImageSize).IsEqualTo(RibbonImageSize.Small);
        await Assert.That(toolBarSize.IsLabelVisible).IsFalse();
        await Assert.That(button.MouseOverBackground).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(button.PressedBorderBrush).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(button.FocusedBackground).IsSameReferenceAs(Brushes.Green);
        await Assert.That(ToolTipService.GetInitialShowDelay(button)).IsEqualTo(ShowDelay);
        await Assert.That(RibbonTwoLineText.GetPathData(button)).IsNotNull();
    }

    /// <summary>Verifies the template has the parts the button looks for, and the toggle button follows the properties of the button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateHasTheNamedPartsAndTheToggleButtonFollowsTheButton()
    {
        var image = new DrawingImage();
        var button = Prepare(new RibbonMenuButton { Label = Label, LargeImageSource = image, BorderBrush = Brushes.Red, MouseOverBackground = Brushes.Orange, PressedBackground = Brushes.Green });
        var toggle = Find<RibbonToggleButton>(button, ToggleName);
        var popup = Find<Popup>(button, "PART_Popup");
        var shadow = Find<SystemDropShadowChrome>(button, "Shadow");

        await Assert.That(toggle.Label).IsEqualTo(Label);
        await Assert.That(toggle.LargeImageSource).IsSameReferenceAs(image);
        await Assert.That(toggle.BorderBrush).IsSameReferenceAs(Brushes.Red);
        await Assert.That(toggle.MouseOverBackground).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(toggle.CheckedBackground).IsSameReferenceAs(Brushes.Green);
        await Assert.That(toggle.ClickMode).IsEqualTo(ClickMode.Press);
        await Assert.That(toggle.FocusVisualStyle).IsNull();
        await Assert.That(popup.Placement).IsEqualTo(PlacementMode.Bottom);
        await Assert.That((popup.HorizontalOffset, popup.VerticalOffset)).IsEqualTo((1.0, -1.0));
        await Assert.That(popup.AllowsTransparency).IsTrue();
        await Assert.That(popup.Child).IsSameReferenceAs(shadow);
        await Assert.That(KeyTipService.GetIsKeyTipScope(shadow)).IsTrue();
        await Assert.That(Find<ScrollViewer>(button, "PART_SubMenuScrollViewer")).IsNotNull();
        await Assert.That(Find<Thumb>(button, "PART_ResizeThumb")).IsNotNull();
        await Assert.That(Internal<RibbonToggleButton>(button, "PartToggleButton")).IsSameReferenceAs(toggle);
    }

    /// <summary>Verifies opening the drop down checks the toggle button and closing it unchecks it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToggleButtonFollowsTheDropDown()
    {
        var window = new Window { Width = Area, Height = Area };
        var button = new RibbonMenuButton { Label = Label };
        _ = button.Items.Add(new RibbonMenuItem { Header = Label });
        window.Content = button;
        window.Show();
        RibbonMenuScene.Pump();
        var toggle = Find<RibbonToggleButton>(button, ToggleName);

        button.IsDropDownOpen = true;
        var opened = toggle.IsChecked;
        toggle.IsChecked = false;
        var closed = button.IsDropDownOpen;
        window.Close();

        await Assert.That(opened).IsTrue();
        await Assert.That(closed).IsFalse();
    }

    /// <summary>Verifies the toggle button of a button in a control group knows it, and the toggle button loses the group when the template is replaced.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToggleButtonIsInTheControlGroupOfTheButton()
    {
        var button = new RibbonMenuButton();
        SetService(button, "SetIsInControlGroup", true);
        _ = Prepare(button);
        var toggle = Find<RibbonToggleButton>(button, ToggleName);
        var inGroup = toggle.IsInControlGroup;

        button.Template = new(typeof(RibbonMenuButton)) { Factory = static _ => new Border() };
        _ = button.ApplyTemplate();
        var cleared = Internal<RibbonToggleButton>(button, "PartToggleButton");

        await Assert.That(inGroup).IsTrue();
        await Assert.That(cleared).IsNull();
    }

    /// <summary>Verifies the arrow of the toggle button is dropped while the button has no items.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ArrowIsOnlyShownForAButtonWithItems()
    {
        var button = Prepare(new RibbonMenuButton { Label = Label });
        var toggle = Find<RibbonToggleButton>(button, ToggleName);
        var withoutItems = RibbonTwoLineText.GetPathData(toggle);

        _ = button.Items.Add(new RibbonMenuItem());
        var withItems = RibbonTwoLineText.GetPathData(toggle);

        await Assert.That(withoutItems).IsNull();
        await Assert.That(withItems).IsNotNull();
    }

    /// <summary>Verifies the button in the quick access toolbar lets its toggle button take its height from its content, and a disabled button draws its text gray.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToolBarAndDisabledStates()
    {
        var button = Prepare(new RibbonMenuButton { Label = Label });
        var toggle = Find<RibbonToggleButton>(button, ToggleName);
        var main = Find<Grid>(button, MainGridName);
        button.Measure(new(Area, Area));

        SetService(button, "SetIsInQuickAccessToolBar", true);
        var inToolBar = double.IsNaN(toggle.Height);
        button.IsEnabled = false;
        var gray = ((SolidColorBrush)TextElement.GetForeground(main)).Color;

        await Assert.That(inToolBar).IsTrue();
        await Assert.That(gray).IsEqualTo(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));
    }

    /// <summary>Verifies the resize control shows for a gallery that can be resized, and moves above the items when the drop down is above the button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ResizeControlShowsForAResizableGallery()
    {
        var button = Prepare(new());
        _ = button.Items.Add(new RibbonGallery());
        button.Measure(new(Area, Area));
        var control = Find<Border>(button, ResizeControlName);
        var thumb = Find<Thumb>(button, "PART_ResizeThumb");
        var none = control.Visibility;
        var defaultStyle = thumb.Style;

        button.CanUserResizeVertically = true;
        var vertical = (control.Visibility, thumb.Style);
        button.CanUserResizeHorizontally = true;
        var both = (control.Visibility, thumb.Style);
        SetAbove(button, true);
        var above = (Row: Grid.GetRow(control), control.BorderThickness.Bottom, thumb.Style);
        SetAbove(button, false);
        var back = Grid.GetRow(control);

        await Assert.That(none).IsEqualTo(Visibility.Collapsed);
        await Assert.That(vertical.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(vertical.Style).IsNotSameReferenceAs(defaultStyle);
        await Assert.That(both.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(both.Style).IsSameReferenceAs(defaultStyle);
        await Assert.That((above.Row, above.Bottom)).IsEqualTo((0, 1.0));
        await Assert.That(above.Style).IsNotSameReferenceAs(defaultStyle);
        await Assert.That(back).IsEqualTo(ResizeRow);
    }

    /// <summary>Verifies the containers: menu items, separators and galleries are their own, anything else is wrapped in a menu item, and galleries are counted.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemsGetContainers()
    {
        var button = Prepare(new());
        _ = button.Items.Add(new RibbonMenuItem { Header = Label });
        _ = button.Items.Add(new RibbonSeparator());
        var gallery = new RibbonGallery();
        _ = button.Items.Add(gallery);
        _ = button.Items.Add(Plain);
        button.Measure(new(Area, Area));
        var generator = button.ItemContainerGenerator;

        var types = new[] { generator.ContainerFromIndex(0), generator.ContainerFromIndex(1), generator.ContainerFromIndex(GalleryIndex), generator.ContainerFromIndex(ItemCount) };
        var wrapped = (RibbonMenuItem)types[ItemCount]!;
        var withGallery = button.HasGallery;
        button.Items.Remove(gallery);
        button.Measure(new(Area, Area));

        await Assert.That(types[0]).IsTypeOf<RibbonMenuItem>();
        await Assert.That(types[1]).IsTypeOf<RibbonSeparator>();
        await Assert.That(types[GalleryIndex]).IsTypeOf<RibbonGallery>();
        await Assert.That(wrapped.Header).IsEqualTo(Plain);
        await Assert.That(withGallery).IsTrue();
        await Assert.That(button.HasGallery).IsFalse();
    }

    /// <summary>Verifies the properties of the drop down that need a gallery are coerced once the containers are generated.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DropDownPropertiesNeedAGallery()
    {
        var button = Prepare(new RibbonMenuButton { CanUserResizeVertically = true, DropDownHeight = Area });
        var gallery = new RibbonGallery();
        _ = button.Items.Add(gallery);
        _ = button.ItemContainerGenerator.ContainerFromIndex(0);
        var withGallery = (button.HasGallery, button.CanUserResizeVertically, button.DropDownHeight);

        button.Items.Remove(gallery);
        _ = button.ItemContainerGenerator.ContainerFromIndex(0);
        var without = (button.HasGallery, button.CanUserResizeVertically, double.IsNaN(button.DropDownHeight));

        await Assert.That(withGallery).IsEqualTo((true, true, Area));
        await Assert.That(without).IsEqualTo((false, false, true));
    }

    /// <summary>Verifies a separator in the items gets the style of separators of the button: a label on the colors of the ribbon, or a line.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SeparatorsGetTheMenuSeparatorStyle()
    {
        var ribbon = new WpfRibbon { BorderBrush = Brushes.Red, Background = Brushes.Green };
        var button = Prepare(new());
        SetService(button, "SetRibbon", ribbon);
        var separator = new RibbonSeparator { Label = Label };
        var line = new RibbonSeparator();
        _ = button.Items.Add(separator);
        _ = button.Items.Add(line);
        _ = button.ItemContainerGenerator.ContainerFromIndex(0);
        _ = button.ItemContainerGenerator.ContainerFromIndex(1);
        separator.UpdateDefaultStyle();
        _ = separator.ApplyTemplate();
        line.UpdateDefaultStyle();
        _ = line.ApplyTemplate();

        await Assert.That(separator.Focusable).IsFalse();
        await Assert.That(separator.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(separator.BorderBrush).IsSameReferenceAs(Brushes.Red);
        await Assert.That(separator.Background).IsSameReferenceAs(Brushes.Green);
        await Assert.That(separator.Template!.FindName("Text", separator)).IsTypeOf<TextBlock>();
        await Assert.That(line.Template!.FindName("Line", line)).IsNotNull();
    }

    /// <summary>Verifies a container that is not a menu item, a separator or a gallery is refused, when the button takes its containers from templates.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ContainerTemplateMustProduceARibbonContainer()
    {
        FrameworkElementFactoryTypeRegistry.Register(typeof(Button));
        FrameworkElementFactoryTypeRegistry.Register(typeof(RibbonSeparator));
        var accepting = new RibbonMenuButton { UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new FixedSelector(typeof(RibbonSeparator)) };
        _ = accepting.Items.Add(Plain);
        var container = accepting.ItemContainerGenerator.ContainerFromIndex(0);
        var rejecting = new RibbonMenuButton { UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new FixedSelector(typeof(Button)) };
        _ = rejecting.Items.Add(Plain);
        string? message = null;
        try
        {
            _ = rejecting.ItemContainerGenerator.ContainerFromIndex(0);
        }
        catch (InvalidOperationException exception)
        {
            message = exception.Message;
        }

        await Assert.That(container).IsTypeOf<RibbonSeparator>();
        await Assert.That(message).Contains(nameof(RibbonMenuButton));
    }

    /// <summary>Verifies the popup of the button has the shadow of the system while it has one, and none while it is closed.</summary>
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

    /// <summary>Verifies the peer of the button is created for it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ButtonCreatesItsPeer()
    {
        var button = new RibbonMenuButton();

        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(button)).IsTypeOf<RibbonMenuButtonAutomationPeer>();
        await Assert.That(((IExpandCollapseProvider)new RibbonMenuButtonAutomationPeer(button)).ExpandCollapseState).IsEqualTo(ExpandCollapseState.LeafNode);
    }

    /// <summary>Reads an internal property of a button.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="button">The button.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static T? Internal<T>(object button, string name) => (T?)button.GetType().GetProperty(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(button);

    /// <summary>Sets a property of the ribbon control service that only the ribbon sets, the way the ribbon does.</summary>
    /// <param name="element">The element.</param>
    /// <param name="setter">The name of the internal setter.</param>
    /// <param name="value">The value.</param>
    private static void SetService(DependencyObject element, string setter, object value) =>
        _ = typeof(RibbonControlService).GetMethod(setter, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [element, value]);

    /// <summary>Tells the button that its drop down was moved above it.</summary>
    /// <param name="button">The button.</param>
    /// <param name="value">Whether the drop down is above.</param>
    private static void SetAbove(RibbonMenuButton button, bool value) =>
        button.SetValue((DependencyPropertyKey)typeof(RibbonMenuButton).GetField("IsDropDownPositionedAbovePropertyKey", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!, value);

    /// <summary>Gives a menu button its default style and builds the visual tree of its template.</summary>
    /// <param name="button">The menu button.</param>
    /// <returns>The same button, with its template applied.</returns>
    private static RibbonMenuButton Prepare(RibbonMenuButton button)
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
    private static T Find<T>(RibbonMenuButton button, string name)
        where T : FrameworkElement => (T)button.Template!.FindName(name, button)!;

    /// <summary>Selects a template with a root of one type for every item.</summary>
    /// <param name="rootType">The type of the root.</param>
    private sealed class FixedSelector(Type rootType) : ItemContainerTemplateSelector
    {
        /// <inheritdoc/>
        public override DataTemplate SelectTemplate(object item, ItemsControl parentItemsControl)
        {
            var template = new DataTemplate { VisualTree = new(rootType) };
            template.Seal();
            return template;
        }
    }
}
