// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the toggle button of the ribbon.</summary>
public sealed class RibbonToggleButtonTests
{
    /// <summary>The label of the button.</summary>
    private const string Label = "Bold";

    /// <summary>The key tip of the button.</summary>
    private const string KeyTip = "B";

    /// <summary>The title of the tooltip.</summary>
    private const string ToolTipTitle = "Bold (Ctrl+B)";

    /// <summary>The description in the tooltip.</summary>
    private const string ToolTipDescription = "Make the selected text bold.";

    /// <summary>The name of the template part that shows the image.</summary>
    private const string ImagePart = "PART_Image";

    /// <summary>The name of the border that draws the background and the border of the button.</summary>
    private const string OuterBorderName = "OuterBorder";

    /// <summary>The name of the border with the inner highlight.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The name of the border that lies over the background of the button.</summary>
    private const string MiddleBorderName = "MiddleBorder";

    /// <summary>The name of the label.</summary>
    private const string TwoLineTextName = "TwoLineText";

    /// <summary>The name of the grid that holds the borders.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The number of clicks, and of requests to close popups, after the button was invoked and its key tip was typed.</summary>
    private const int Twice = 2;

    /// <summary>The side of the large image.</summary>
    private const double LargeImageSize = 32;

    /// <summary>The side of the small image.</summary>
    private const double SmallImageSize = 16;

    /// <summary>The height of a button with a large image.</summary>
    private const double LargeHeight = 66;

    /// <summary>The smallest width of a button with a large image.</summary>
    private const double LargeMinWidth = 44;

    /// <summary>The height of a button with a small image.</summary>
    private const double SmallHeight = 22;

    /// <summary>The radius of the corners of the button.</summary>
    private const double Corner = 2;

    /// <summary>The opacity of the image of a disabled button.</summary>
    private const double DisabledImageOpacity = 0.5;

    /// <summary>Verifies the button shares the properties of the ribbon control service and the key tip service.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesAreTheServiceProperties()
    {
        var button = new RibbonToggleButton { Label = Label, KeyTip = KeyTip, CheckedBackground = Brushes.Orange, CheckedBorderBrush = Brushes.Brown };

        await Assert.That(RibbonToggleButton.LabelProperty).IsSameReferenceAs(RibbonControlService.LabelProperty);
        await Assert.That(RibbonToggleButton.LargeImageSourceProperty).IsSameReferenceAs(RibbonControlService.LargeImageSourceProperty);
        await Assert.That(RibbonToggleButton.ControlSizeDefinitionProperty).IsSameReferenceAs(RibbonControlService.ControlSizeDefinitionProperty);
        await Assert.That(RibbonToggleButton.CheckedBackgroundProperty).IsSameReferenceAs(RibbonControlService.CheckedBackgroundProperty);
        await Assert.That(RibbonToggleButton.CheckedBorderBrushProperty).IsSameReferenceAs(RibbonControlService.CheckedBorderBrushProperty);
        await Assert.That(RibbonToggleButton.KeyTipProperty).IsSameReferenceAs(KeyTipService.KeyTipProperty);
        await Assert.That(RibbonControlService.GetLabel(button)).IsEqualTo(Label);
        await Assert.That(RibbonControlService.GetCheckedBackground(button)).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(RibbonControlService.GetCheckedBorderBrush(button)).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(KeyTipService.GetKeyTip(button)).IsEqualTo(KeyTip);
        await Assert.That(button.CanAddToQuickAccessToolBarDirectly).IsTrue();
        await Assert.That(button.IsInControlGroup).IsFalse();
        await Assert.That(button.Ribbon).IsNull();
    }

    /// <summary>Verifies the default style: a transparent button with the brushes of its states from its ribbon and a small size for the quick access toolbar.</summary>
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
        var button = Create(new());
        var toolBarSize = button.QuickAccessToolBarControlSizeDefinition;

        SetService(button, "SetRibbon", ribbon);

        await Assert.That(button.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(button.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(button.BorderThickness.Left).IsEqualTo(1);
        await Assert.That(button.CornerRadius.TopLeft).IsEqualTo(Corner);
        await Assert.That(button.FocusVisualStyle).IsNull();
        await Assert.That(button.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Center);
        await Assert.That(button.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(toolBarSize.ImageSize).IsEqualTo(RibbonImageSize.Small);
        await Assert.That(toolBarSize.IsLabelVisible).IsFalse();
        await Assert.That(button.MouseOverBackground).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(button.PressedBorderBrush).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(button.CheckedBackground).IsSameReferenceAs(Brushes.Green);
        await Assert.That(button.CheckedBorderBrush).IsSameReferenceAs(Brushes.Purple);
    }

    /// <summary>Verifies the template has the parts of the theme and the default context menu of the ribbon is assigned.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateHasTheNamedPartsAndTheDefaultContextMenu()
    {
        var button = Create(new() { Label = Label });
        var root = button.Template!.FindName(MainGridName, button);
        var outer = Find<Border>(button, OuterBorderName);
        var middle = Find<Border>(button, MiddleBorderName);
        var inner = Find<Border>(button, InnerBorderName);
        var image = Find<Image>(button, ImagePart);
        var label = Find<RibbonTwoLineText>(button, TwoLineTextName);

        await Assert.That(root).IsTypeOf<Grid>();
        await Assert.That(outer).IsNotNull();
        await Assert.That(middle.Child).IsSameReferenceAs(inner);
        await Assert.That(image).IsNotNull();
        await Assert.That(label.Text).IsEqualTo(Label);
        await Assert.That(button.ContextMenu).IsTypeOf<RibbonContextMenu>();
    }

    /// <summary>Verifies a button with a large image shows it above a label of two lines.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LargeButtonShowsTheImageAboveTheLabel()
    {
        var large = new DrawingImage();
        var button = Create(new() { Label = Label, LargeImageSource = large, ControlSizeDefinition = new() { ImageSize = RibbonImageSize.Large } });
        var image = Find<Image>(button, ImagePart);
        var label = Find<RibbonTwoLineText>(button, TwoLineTextName);
        var panel = Find<StackPanel>(button, nameof(StackPanel));

        await Assert.That((button.Height, button.MinWidth)).IsEqualTo((LargeHeight, LargeMinWidth));
        await Assert.That((image.Width, image.Height)).IsEqualTo((LargeImageSize, LargeImageSize));
        await Assert.That(image.Source).IsSameReferenceAs(large);
        await Assert.That(image.Margin.Bottom).IsEqualTo(Corner);
        await Assert.That(label.Text).IsEqualTo(Label);
        await Assert.That(RibbonTwoLineText.GetHasTwoLines(label)).IsTrue();
        await Assert.That(panel.Orientation).IsEqualTo(Orientation.Vertical);
    }

    /// <summary>Verifies a button with a small image shows it beside its label, empties the label or hides the image as its size says, and gives up its height in the toolbar.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SmallButtonShowsTheImageBesideTheLabel()
    {
        var small = new DrawingImage();
        var size = new RibbonControlSizeDefinition { ImageSize = RibbonImageSize.Small };
        var button = Create(new() { Label = Label, LargeImageSource = new DrawingImage(), SmallImageSource = small, ControlSizeDefinition = size });
        var image = Find<Image>(button, ImagePart);
        var label = Find<RibbonTwoLineText>(button, TwoLineTextName);
        var panel = Find<StackPanel>(button, nameof(StackPanel));
        var arranged = (button.Height, image.Width, image.Source, panel.Orientation, label.HorizontalAlignment, label.Text);

        size.IsLabelVisible = false;
        var withoutLabel = (label.Text, label.Margin.Left);
        size.ImageSize = RibbonImageSize.Collapsed;
        var withoutImage = image.Visibility;
        size.ImageSize = RibbonImageSize.Small;
        SetService(button, "SetIsInQuickAccessToolBar", true);

        await Assert.That(arranged.Height).IsEqualTo(SmallHeight);
        await Assert.That(arranged.Width).IsEqualTo(SmallImageSize);
        await Assert.That(arranged.Source).IsSameReferenceAs(small);
        await Assert.That(arranged.Orientation).IsEqualTo(Orientation.Horizontal);
        await Assert.That(arranged.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(arranged.Text).IsEqualTo(Label);
        await Assert.That(withoutLabel.Text).IsNull();
        await Assert.That(withoutLabel.Left).IsEqualTo(0);
        await Assert.That(withoutImage).IsEqualTo(Visibility.Collapsed);
        await Assert.That(double.IsNaN(button.Height)).IsTrue();
    }

    /// <summary>Verifies the label follows the foreground of the button and a disabled button dims its image and its text.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ForegroundAndDisabledStateReachTheLabel()
    {
        var button = Create(new() { Label = Label, Foreground = Brushes.Red });
        var grid = Find<Grid>(button, MainGridName);
        var image = Find<Image>(button, ImagePart);
        var label = Find<RibbonTwoLineText>(button, TwoLineTextName);
        var normal = (image.Opacity, label.PathFill);

        button.IsEnabled = false;
        var disabled = (image.Opacity, Text: TextElement.GetForeground(grid), label.PathFill);
        button.IsEnabled = true;

        await Assert.That(normal).IsEqualTo((1.0, Brushes.Red));
        await Assert.That(disabled.Opacity).IsEqualTo(DisabledImageOpacity);
        await Assert.That(((SolidColorBrush)disabled.Text).Color).IsEqualTo(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));
        await Assert.That(((SolidColorBrush)disabled.PathFill).Color).IsEqualTo(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));
        await Assert.That(label.PathFill).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>Verifies a checked button takes the checked brushes of the button and lights its inner border, which a press replaces.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CheckedButtonTakesTheCheckedBrushes()
    {
        var button = new PressableToggleButton { Label = Label, CheckedBackground = Brushes.Orange, CheckedBorderBrush = Brushes.Brown, PressedBackground = Brushes.Blue };
        _ = Create(button);
        var outer = Find<Border>(button, OuterBorderName);
        var inner = Find<Border>(button, InnerBorderName);
        var middle = Find<Border>(button, MiddleBorderName);
        var plain = (outer.Background, outer.BorderBrush, Inner: inner.BorderBrush);

        button.IsChecked = true;
        var isChecked = (outer.Background, outer.BorderBrush, Inner: inner.BorderBrush, Middle: middle.Background);
        button.Press(true);
        var pressed = (outer.Background, Inner: inner.BorderBrush);
        button.Press(false);
        button.IsChecked = false;
        var restored = outer.Background;

        await Assert.That(plain.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(plain.Inner).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(isChecked.Background).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(isChecked.BorderBrush).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(isChecked.Inner).IsTypeOf<LinearGradientBrush>();
        await Assert.That(isChecked.Middle).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(pressed.Background).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(pressed.Inner).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(restored).IsSameReferenceAs(Brushes.Transparent);
    }

    /// <summary>Verifies the mouse over and the keyboard focus light a checked button, and a button in a control group draws only the line to the next button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MouseOverAndGroupChangeTheLook()
    {
        var ribbon = new System.Windows.Controls.Ribbon.Ribbon { BorderBrush = Brushes.Blue };
        var button = Create(new() { Label = Label, MouseOverBackground = Brushes.Orange, MouseOverBorderBrush = Brushes.Brown, BorderBrush = Brushes.Red });
        SetService(button, "SetRibbon", ribbon);
        var outer = Find<Border>(button, OuterBorderName);
        var middle = Find<Border>(button, MiddleBorderName);

        SetMouseOver(button, true);
        var hot = (outer.Background, outer.BorderBrush, Middle: middle.Background);
        button.IsChecked = true;
        var hotChecked = middle.Background;
        button.IsChecked = false;
        SetMouseOver(button, false);
        SetService(button, "SetIsInControlGroup", true);
        var grouped = (outer.BorderBrush, outer.BorderThickness.Left, outer.BorderThickness.Right, outer.CornerRadius.TopLeft);

        await Assert.That(hot.Background).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(hot.BorderBrush).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(hot.Middle).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(hotChecked).IsTypeOf<LinearGradientBrush>();
        await Assert.That(grouped.BorderBrush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That((grouped.Left, grouped.Right)).IsEqualTo((0.0, 1.0));
        await Assert.That(grouped.TopLeft).IsEqualTo(0);
    }

    /// <summary>Verifies the tooltip properties build a ribbon tooltip, which a tooltip of its own replaces and an emptied title removes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToolTipPropertiesBuildARibbonToolTip()
    {
        var button = new RibbonToggleButton();
        var without = button.ToolTip;

        button.ToolTipTitle = ToolTipTitle;
        button.ToolTipDescription = ToolTipDescription;
        var built = button.ToolTip as RibbonToolTip;
        button.ToolTip = Label;
        var own = button.ToolTip;
        button.ClearValue(FrameworkElement.ToolTipProperty);
        button.ToolTipTitle = null;
        button.ToolTipDescription = null;

        await Assert.That(without).IsNull();
        await Assert.That(built).IsNotNull();
        await Assert.That((built!.Title, built.Description)).IsEqualTo((ToolTipTitle, ToolTipDescription));
        await Assert.That(own).IsEqualTo(Label);
        await Assert.That(button.ToolTip).IsNull();
    }

    /// <summary>Verifies the automation toggle flips the button without a click, and the key tip raises the click, flips the button and asks the popups the button is in to close.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ClickAndKeyTipToggleAndDismissPopups()
    {
        var button = new RibbonToggleButton { KeyTip = KeyTip };
        var clicks = 0;
        var dismissals = 0;
        button.Click += (_, _) => clicks++;
        RibbonControlService.AddDismissPopupHandler(button, (_, _) => dismissals++);

        ((IToggleProvider)UIElementAutomationPeer.CreatePeerForElement(button)!.GetPattern(PatternInterface.Toggle)!).Toggle();
        var afterToggle = (clicks, dismissals, button.IsChecked);
        var accessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent };
        button.RaiseEvent(accessed);
        var afterKeyTip = (clicks, dismissals, accessed.Handled, button.IsChecked);
        button.RaiseEvent(new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent });
        var afterSecondKeyTip = (clicks, dismissals, button.IsChecked);

        await Assert.That(afterToggle).IsEqualTo((0, 0, (bool?)true));
        await Assert.That(afterKeyTip).IsEqualTo((1, 1, true, (bool?)false));
        await Assert.That(afterSecondKeyTip).IsEqualTo((Twice, Twice, (bool?)true));
    }

    /// <summary>Verifies the key tip is placed for the size of the button: below a large button, at the image of a small one, and at the middle in the quick access toolbar.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipIsPlacedForTheSizeOfTheButton()
    {
        var size = new RibbonControlSizeDefinition { ImageSize = RibbonImageSize.Large };
        var button = Create(new() { Label = Label, KeyTip = KeyTip, ControlSizeDefinition = size });
        var image = Find<Image>(button, ImagePart);

        var large = Activate(button);
        size.ImageSize = RibbonImageSize.Small;
        var small = Activate(button);
        SetService(button, "SetIsInQuickAccessToolBar", true);
        var inToolBar = Activate(button);

        await Assert.That((large.KeyTipHorizontalPlacement, large.KeyTipVerticalPlacement))
            .IsEqualTo((KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter, KeyTipVerticalPlacement.KeyTipCenterAtTargetBottom));
        await Assert.That((small.KeyTipHorizontalPlacement, small.KeyTipVerticalPlacement))
            .IsEqualTo((KeyTipHorizontalPlacement.KeyTipLeftAtTargetCenter, KeyTipVerticalPlacement.KeyTipCenterAtTargetCenter));
        await Assert.That(small.PlacementTarget).IsSameReferenceAs(image);
        await Assert.That(inToolBar.KeyTipVerticalPlacement).IsEqualTo(KeyTipVerticalPlacement.KeyTipTopAtTargetCenter);
    }

    /// <summary>Verifies the automation peer takes its name from the label, its access key from the key tip and its help text from the tooltip, and reports the toggle state.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerDescribesTheButton()
    {
        var button = new RibbonToggleButton { Label = Label, KeyTip = KeyTip, ToolTipTitle = ToolTipTitle, ToolTipDescription = ToolTipDescription, IsChecked = true };
        var peer = UIElementAutomationPeer.CreatePeerForElement(button)!;
        var state = ((IToggleProvider)peer.GetPattern(PatternInterface.Toggle)!).ToggleState;

        await Assert.That(peer).IsTypeOf<RibbonToggleButtonAutomationPeer>();
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonToggleButton));
        await Assert.That(peer.GetName()).IsEqualTo(Label);
        await Assert.That(peer.GetAccessKey()).IsEqualTo(KeyTip);
        await Assert.That(peer.GetHelpText()).IsEqualTo(ToolTipDescription);
        await Assert.That(state).IsEqualTo(ToggleState.On);
    }

    /// <summary>Raises the event that asks a button where its key tip goes.</summary>
    /// <param name="button">The button.</param>
    /// <returns>The event data with the placement the button chose.</returns>
    private static ActivatingKeyTipEventArgs Activate(RibbonToggleButton button)
    {
        var args = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent };
        button.RaiseEvent(args);
        return args;
    }

    /// <summary>Activates the default style of a button and applies its template.</summary>
    /// <param name="button">The button to prepare.</param>
    /// <returns>The same button, with its template applied.</returns>
    private static RibbonToggleButton Create(RibbonToggleButton button)
    {
        button.UpdateDefaultStyle();
        _ = button.ApplyTemplate();
        return button;
    }

    /// <summary>Finds a named element of the template of a button.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="button">The button.</param>
    /// <param name="name">The name of the element.</param>
    /// <returns>The element.</returns>
    private static T Find<T>(RibbonToggleButton button, string name)
        where T : FrameworkElement => (T)button.Template!.FindName(name, button)!;

    /// <summary>Sets a property of the ribbon control service that only the ribbon sets, the way the ribbon does.</summary>
    /// <param name="button">The button.</param>
    /// <param name="setter">The name of the internal setter.</param>
    /// <param name="value">The value.</param>
    private static void SetService(RibbonToggleButton button, string setter, object value) =>
        _ = typeof(RibbonControlService).GetMethod(setter, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [button, value]);

    /// <summary>Sets whether the mouse is over the button, the way the input system does.</summary>
    /// <param name="button">The button.</param>
    /// <param name="value">Whether the mouse is over the button.</param>
    private static void SetMouseOver(RibbonToggleButton button, bool value) =>
        _ = typeof(UIElement).GetMethod(nameof(SetMouseOver), BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(button, [value]);

    /// <summary>A toggle button whose pressed state a test sets.</summary>
    private sealed class PressableToggleButton : RibbonToggleButton
    {
        /// <summary>Sets whether the button is pressed.</summary>
        /// <param name="value">Whether the button is pressed.</param>
        public void Press(bool value) => IsPressed = value;
    }
}
