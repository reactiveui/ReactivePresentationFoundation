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
using System.Windows.Shapes;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the check box of the ribbon.</summary>
public sealed class RibbonCheckBoxTests
{
    /// <summary>The label of the check box.</summary>
    private const string Label = "Gridlines";

    /// <summary>The key tip of the check box.</summary>
    private const string KeyTip = "G";

    /// <summary>The title of the tooltip.</summary>
    private const string ToolTipTitle = "Gridlines";

    /// <summary>The description in the tooltip.</summary>
    private const string ToolTipDescription = "Show the gridlines.";

    /// <summary>The name of the border around the check box.</summary>
    private const string MainBorderName = "MainBorder";

    /// <summary>The name of the border that draws the box.</summary>
    private const string BoxName = "PART_CheckBorder";

    /// <summary>The name of the border inside the box that shows the state of the check box.</summary>
    private const string MiddleBorderName = "MiddleBorder";

    /// <summary>The name of the border inside the box with the highlight.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The name of the check mark.</summary>
    private const string CheckMarkName = "CheckMark";

    /// <summary>The name of the large image.</summary>
    private const string ImageName = "Image";

    /// <summary>The name of the small image.</summary>
    private const string SmallImageName = "SmallImage";

    /// <summary>The name of the label.</summary>
    private const string TwoLineTextName = "TwoLineText";

    /// <summary>The name of the grid around the label.</summary>
    private const string TwoLineTextPanelName = "TwoLineTextPanel";

    /// <summary>The name of the rectangle that shows the keyboard focus.</summary>
    private const string FocusVisualName = "FocusVisual";

    /// <summary>The number of clicks, and of requests to close popups, after the key tip was typed twice.</summary>
    private const int Twice = 2;

    /// <summary>The side of the box.</summary>
    private const double BoxSize = 13;

    /// <summary>The height of a check box with a large image.</summary>
    private const double LargeHeight = 66;

    /// <summary>The smallest width of a check box with a large image.</summary>
    private const double LargeMinWidth = 44;

    /// <summary>The smallest width of a check box with a small image.</summary>
    private const double SmallMinWidth = 22;

    /// <summary>The height of a check box with a small image.</summary>
    private const double SmallHeight = 22;

    /// <summary>The opacity of the images and the box of a disabled check box.</summary>
    private const double DisabledOpacity = 0.5;

    /// <summary>Verifies the check box shares the properties of the ribbon control service and the key tip service.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesAreTheServiceProperties()
    {
        var box = new RibbonCheckBox { Label = Label, KeyTip = KeyTip, CheckedBackground = Brushes.Orange, CheckedBorderBrush = Brushes.Brown };

        await Assert.That(RibbonCheckBox.LabelProperty).IsSameReferenceAs(RibbonControlService.LabelProperty);
        await Assert.That(RibbonCheckBox.SmallImageSourceProperty).IsSameReferenceAs(RibbonControlService.SmallImageSourceProperty);
        await Assert.That(RibbonCheckBox.ControlSizeDefinitionProperty).IsSameReferenceAs(RibbonControlService.ControlSizeDefinitionProperty);
        await Assert.That(RibbonCheckBox.CheckedBackgroundProperty).IsSameReferenceAs(RibbonControlService.CheckedBackgroundProperty);
        await Assert.That(RibbonCheckBox.CheckedBorderBrushProperty).IsSameReferenceAs(RibbonControlService.CheckedBorderBrushProperty);
        await Assert.That(RibbonCheckBox.KeyTipProperty).IsSameReferenceAs(KeyTipService.KeyTipProperty);
        await Assert.That(RibbonControlService.GetLabel(box)).IsEqualTo(Label);
        await Assert.That(RibbonControlService.GetCheckedBackground(box)).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(RibbonControlService.GetCheckedBorderBrush(box)).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(KeyTipService.GetKeyTip(box)).IsEqualTo(KeyTip);
        await Assert.That(box.CanAddToQuickAccessToolBarDirectly).IsTrue();
        await Assert.That(box.IsInControlGroup).IsFalse();
        await Assert.That(box.Ribbon).IsNull();
    }

    /// <summary>Verifies the default style: a light box that takes the brushes of its states from its ribbon, and a label only in the quick access toolbar.</summary>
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
        var box = Create(new());
        var toolBarSize = box.QuickAccessToolBarControlSizeDefinition;
        var borderColor = ((SolidColorBrush)box.BorderBrush!).Color;

        SetService(box, "SetRibbon", ribbon);

        await Assert.That(box.Background).IsTypeOf<LinearGradientBrush>();
        await Assert.That(borderColor).IsEqualTo(Color.FromArgb(0xFF, 0xB5, 0xBE, 0xDE));
        await Assert.That(box.BorderThickness.Left).IsEqualTo(1);
        await Assert.That(box.FocusVisualStyle).IsNull();
        await Assert.That(box.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Center);
        await Assert.That(toolBarSize.ImageSize).IsEqualTo(RibbonImageSize.Collapsed);
        await Assert.That(toolBarSize.IsLabelVisible).IsTrue();
        await Assert.That(box.MouseOverBackground).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(box.PressedBorderBrush).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(box.CheckedBackground).IsSameReferenceAs(Brushes.Green);
        await Assert.That(box.CheckedBorderBrush).IsSameReferenceAs(Brushes.Purple);
    }

    /// <summary>Verifies the template has the parts of the theme, an invisible check mark and the default context menu of the ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateHasTheNamedPartsAndTheDefaultContextMenu()
    {
        var box = Create(new() { Label = Label });
        var main = Find<Border>(box, MainBorderName);
        var part = Find<Border>(box, BoxName);
        var middle = Find<Border>(box, MiddleBorderName);
        var inner = Find<Border>(box, InnerBorderName);
        var mark = Find<System.Windows.Shapes.Path>(box, CheckMarkName);
        var label = Find<RibbonTwoLineText>(box, TwoLineTextName);
        var focus = Find<Rectangle>(box, FocusVisualName);
        var markOpacity = mark.Opacity;
        var focusVisibility = focus.Visibility;
        var menu = box.ContextMenu;
        var shared = (BoxEdge: part.BorderBrush, Edge: box.BorderBrush, MiddleFill: middle.Background, Fill: box.Background, InnerFill: inner.Background);

        await Assert.That(main).IsNotNull();
        await Assert.That((part.Width, part.Height)).IsEqualTo((BoxSize, BoxSize));
        await Assert.That(shared.BoxEdge).IsSameReferenceAs(shared.Edge);
        await Assert.That(shared.MiddleFill).IsSameReferenceAs(shared.Fill);
        await Assert.That(shared.InnerFill).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(markOpacity).IsEqualTo(0);
        await Assert.That(focusVisibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(label.Text).IsEqualTo(Label);
        await Assert.That(menu).IsTypeOf<RibbonContextMenu>();
    }

    /// <summary>Verifies a check box with a large image shows it above the box and the label.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LargeCheckBoxShowsTheImageAboveTheLabel()
    {
        var large = new DrawingImage();
        var box = Create(new() { Label = Label, LargeImageSource = large, ControlSizeDefinition = new() { ImageSize = RibbonImageSize.Large } });
        var image = Find<Image>(box, ImageName);
        var label = Find<RibbonTwoLineText>(box, TwoLineTextName);
        var panel = Find<StackPanel>(box, nameof(StackPanel));
        var small = Find<Image>(box, SmallImageName);

        await Assert.That((box.Height, box.MinWidth)).IsEqualTo((LargeHeight, LargeMinWidth));
        await Assert.That(image.Source).IsSameReferenceAs(large);
        await Assert.That(image.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(small.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(RibbonTwoLineText.GetHasTwoLines(label)).IsTrue();
        await Assert.That(panel.Orientation).IsEqualTo(Orientation.Vertical);
    }

    /// <summary>Verifies a check box with a small image shows it beside the box, hides the label or the images as its size says, and gives up its height in the toolbar.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SmallCheckBoxShowsTheImageBesideTheBox()
    {
        var smallSource = new DrawingImage();
        var size = new RibbonControlSizeDefinition { ImageSize = RibbonImageSize.Small };
        var box = Create(new() { Label = Label, LargeImageSource = new DrawingImage(), SmallImageSource = smallSource, ControlSizeDefinition = size });
        var image = Find<Image>(box, ImageName);
        var small = Find<Image>(box, SmallImageName);
        var panel = Find<StackPanel>(box, nameof(StackPanel));
        var labelPanel = Find<Grid>(box, TwoLineTextPanelName);
        var label = Find<RibbonTwoLineText>(box, TwoLineTextName);
        var arranged = (
            BoxHeight: box.Height,
            BoxMinWidth: box.MinWidth,
            ImageShown: image.Visibility,
            SmallShown: small.Visibility,
            SmallSource: small.Source,
            Direction: panel.Orientation,
            LabelLeft: label.Margin.Left,
            TwoLines: RibbonTwoLineText.GetHasTwoLines(label));

        size.IsLabelVisible = false;
        var withoutLabel = labelPanel.Visibility;
        size.ImageSize = RibbonImageSize.Collapsed;
        var withoutImages = (ImageShown: image.Visibility, SmallShown: small.Visibility, BoxHeight: box.Height);
        size.ImageSize = RibbonImageSize.Small;
        SetService(box, "SetIsInQuickAccessToolBar", true);
        var inToolBar = box.Height;

        await Assert.That((arranged.BoxHeight, arranged.BoxMinWidth)).IsEqualTo((SmallHeight, SmallMinWidth));
        await Assert.That((arranged.ImageShown, arranged.SmallShown)).IsEqualTo((Visibility.Collapsed, Visibility.Visible));
        await Assert.That(arranged.SmallSource).IsSameReferenceAs(smallSource);
        await Assert.That(arranged.Direction).IsEqualTo(Orientation.Horizontal);
        await Assert.That(arranged.LabelLeft).IsEqualTo(Twice);
        await Assert.That(arranged.TwoLines).IsFalse();
        await Assert.That(withoutLabel).IsEqualTo(Visibility.Collapsed);
        await Assert.That(withoutImages).IsEqualTo((Visibility.Collapsed, Visibility.Collapsed, SmallHeight));
        await Assert.That(double.IsNaN(inToolBar)).IsTrue();
    }

    /// <summary>Verifies a disabled check box dims its images, its box and its text.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisabledCheckBoxIsDimmed()
    {
        var box = Create(new() { Label = Label });
        var main = Find<Border>(box, MainBorderName);
        var part = Find<Border>(box, BoxName);
        var image = Find<Image>(box, ImageName);
        var small = Find<Image>(box, SmallImageName);

        box.IsEnabled = false;
        var disabled = (PartOpacity: part.Opacity, ImageOpacity: image.Opacity, SmallOpacity: small.Opacity, Text: TextElement.GetForeground(main));
        box.IsEnabled = true;
        var enabled = part.Opacity;

        await Assert.That((disabled.PartOpacity, disabled.ImageOpacity, disabled.SmallOpacity)).IsEqualTo((DisabledOpacity, DisabledOpacity, DisabledOpacity));
        await Assert.That(((SolidColorBrush)disabled.Text).Color).IsEqualTo(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));
        await Assert.That(enabled).IsEqualTo(1);
    }

    /// <summary>Verifies a checked check box fades its check mark in and takes the checked brushes in its box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CheckedCheckBoxShowsTheCheckMark()
    {
        var box = Create(new() { Label = Label, CheckedBackground = Brushes.Orange, CheckedBorderBrush = Brushes.Brown });
        var part = Find<Border>(box, BoxName);
        var middle = Find<Border>(box, MiddleBorderName);
        var mark = Find<System.Windows.Shapes.Path>(box, CheckMarkName);
        var plain = (Edge: part.BorderBrush, Fill: middle.Background);
        var plainMark = (mark.Opacity, mark.HasAnimatedProperties);

        box.IsChecked = true;
        var isChecked = (Edge: part.BorderBrush, InnerEdge: middle.BorderBrush, Fill: middle.Background, Fading: mark.HasAnimatedProperties);
        box.IsChecked = false;
        var restored = (Edge: part.BorderBrush, Fill: middle.Background);

        await Assert.That(plainMark).IsEqualTo((0, false));
        await Assert.That(isChecked.Edge).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(isChecked.InnerEdge).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(isChecked.Fill).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(isChecked.Fading).IsTrue();
        await Assert.That(restored).IsEqualTo(plain);
    }

    /// <summary>Verifies the mouse over, a press and the keyboard cues change the box, and the mouse over lights the box of a checked check box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MouseOverPressAndCuesChangeTheBox()
    {
        var box = new PressableCheckBox
        {
            Label = Label,
            MouseOverBackground = Brushes.Orange,
            MouseOverBorderBrush = Brushes.Brown,
            PressedBackground = Brushes.Blue,
            PressedBorderBrush = Brushes.Red,
        };
        _ = Create(box);
        var part = Find<Border>(box, BoxName);
        var middle = Find<Border>(box, MiddleBorderName);
        var inner = Find<Border>(box, InnerBorderName);
        var focus = Find<Rectangle>(box, FocusVisualName);

        SetMouseOver(box, true);
        var hot = (Edge: part.BorderBrush, Fill: middle.Background);
        box.IsChecked = true;
        var lit = inner.Background;
        box.IsChecked = false;
        box.Press(true);
        var pressed = (Edge: part.BorderBrush, Fill: middle.Background);
        box.Press(false);
        SetMouseOver(box, false);
        SetService(box, "SetShowKeyboardCues", true);
        var cues = focus.Visibility;

        await Assert.That(hot.Edge).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(hot.Fill).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(lit).IsTypeOf<LinearGradientBrush>();
        await Assert.That(pressed.Edge).IsSameReferenceAs(Brushes.Red);
        await Assert.That(pressed.Fill).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(cues).IsEqualTo(Visibility.Visible);
    }

    /// <summary>Verifies a check box in a control group draws only the line to the next control.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GroupedCheckBoxDrawsOnlyTheSeparatingLine()
    {
        var ribbon = new System.Windows.Controls.Ribbon.Ribbon { BorderBrush = Brushes.Blue };
        var box = Create(new() { Label = Label });
        SetService(box, "SetRibbon", ribbon);
        var main = Find<Border>(box, MainBorderName);

        SetService(box, "SetIsInControlGroup", true);
        var grouped = (main.BorderBrush, main.BorderThickness.Left, main.BorderThickness.Right);

        await Assert.That(grouped.BorderBrush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That((grouped.Left, grouped.Right)).IsEqualTo((0.0, 1.0));
    }

    /// <summary>Verifies the tooltip properties build a ribbon tooltip, which a tooltip of its own replaces and an emptied title removes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToolTipPropertiesBuildARibbonToolTip()
    {
        var box = new RibbonCheckBox();
        var without = box.ToolTip;

        box.ToolTipTitle = ToolTipTitle;
        box.ToolTipDescription = ToolTipDescription;
        var built = box.ToolTip as RibbonToolTip;
        box.ToolTip = Label;
        var own = box.ToolTip;
        box.ClearValue(FrameworkElement.ToolTipProperty);
        box.ToolTipTitle = null;
        box.ToolTipDescription = null;
        var removed = box.ToolTip;

        await Assert.That(without).IsNull();
        await Assert.That(built).IsNotNull();
        await Assert.That((built!.Title, built.Description)).IsEqualTo((ToolTipTitle, ToolTipDescription));
        await Assert.That(own).IsEqualTo(Label);
        await Assert.That(removed).IsNull();
    }

    /// <summary>Verifies the automation toggle flips the check box without a click, and the key tip raises the click, flips the check box and asks the popups to close.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToggleAndKeyTipChangeTheStateAndDismissPopups()
    {
        var box = new RibbonCheckBox { KeyTip = KeyTip };
        var clicks = 0;
        var dismissals = 0;
        box.Click += (_, _) => clicks++;
        RibbonControlService.AddDismissPopupHandler(box, (_, _) => dismissals++);

        ((IToggleProvider)UIElementAutomationPeer.CreatePeerForElement(box)!.GetPattern(PatternInterface.Toggle)!).Toggle();
        var afterToggle = (clicks, dismissals, box.IsChecked);
        var accessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent };
        box.RaiseEvent(accessed);
        var afterKeyTip = (clicks, dismissals, accessed.Handled, box.IsChecked);
        box.RaiseEvent(new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent });
        var afterSecondKeyTip = (clicks, dismissals, box.IsChecked);

        await Assert.That(afterToggle).IsEqualTo((0, 0, (bool?)true));
        await Assert.That(afterKeyTip).IsEqualTo((1, 1, true, (bool?)false));
        await Assert.That(afterSecondKeyTip).IsEqualTo((Twice, Twice, (bool?)true));
    }

    /// <summary>Verifies the key tip is placed for the size of the check box: below a large one, at the box of a smaller one, and at the middle in the quick access toolbar.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipIsPlacedForTheSizeOfTheCheckBox()
    {
        var size = new RibbonControlSizeDefinition { ImageSize = RibbonImageSize.Large };
        var box = Create(new() { Label = Label, KeyTip = KeyTip, ControlSizeDefinition = size });
        var part = Find<Border>(box, BoxName);

        var large = Activate(box);
        size.ImageSize = RibbonImageSize.Small;
        var small = Activate(box);
        SetService(box, "SetIsInQuickAccessToolBar", true);
        var inToolBar = Activate(box);

        await Assert.That((large.KeyTipHorizontalPlacement, large.KeyTipVerticalPlacement))
            .IsEqualTo((KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter, KeyTipVerticalPlacement.KeyTipCenterAtTargetBottom));
        await Assert.That((small.KeyTipHorizontalPlacement, small.KeyTipVerticalPlacement))
            .IsEqualTo((KeyTipHorizontalPlacement.KeyTipLeftAtTargetCenter, KeyTipVerticalPlacement.KeyTipCenterAtTargetCenter));
        await Assert.That(small.PlacementTarget).IsSameReferenceAs(part);
        await Assert.That(inToolBar.KeyTipVerticalPlacement).IsEqualTo(KeyTipVerticalPlacement.KeyTipTopAtTargetCenter);
    }

    /// <summary>Verifies the automation peer takes its name from the label, its access key from the key tip and its help text from the tooltip, and reports the toggle state.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerDescribesTheCheckBox()
    {
        var box = new RibbonCheckBox { Label = Label, KeyTip = KeyTip, ToolTipTitle = ToolTipTitle, ToolTipDescription = ToolTipDescription, IsChecked = true };
        var peer = UIElementAutomationPeer.CreatePeerForElement(box)!;
        var state = ((IToggleProvider)peer.GetPattern(PatternInterface.Toggle)!).ToggleState;

        await Assert.That(peer).IsTypeOf<RibbonCheckBoxAutomationPeer>();
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonCheckBox));
        await Assert.That(peer.GetName()).IsEqualTo(Label);
        await Assert.That(peer.GetAccessKey()).IsEqualTo(KeyTip);
        await Assert.That(peer.GetHelpText()).IsEqualTo(ToolTipDescription);
        await Assert.That(state).IsEqualTo(ToggleState.On);
    }

    /// <summary>Raises the event that asks a check box where its key tip goes.</summary>
    /// <param name="box">The check box.</param>
    /// <returns>The event data with the placement the check box chose.</returns>
    private static ActivatingKeyTipEventArgs Activate(RibbonCheckBox box)
    {
        var args = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent };
        box.RaiseEvent(args);
        return args;
    }

    /// <summary>Activates the default style of a check box and applies its template.</summary>
    /// <param name="box">The check box to prepare.</param>
    /// <returns>The same check box, with its template applied.</returns>
    private static RibbonCheckBox Create(RibbonCheckBox box)
    {
        box.UpdateDefaultStyle();
        _ = box.ApplyTemplate();
        return box;
    }

    /// <summary>Finds a named element of the template of a check box.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="box">The check box.</param>
    /// <param name="name">The name of the element.</param>
    /// <returns>The element.</returns>
    private static T Find<T>(RibbonCheckBox box, string name)
        where T : FrameworkElement => (T)box.Template!.FindName(name, box)!;

    /// <summary>Sets a property of the ribbon control service that only the ribbon sets, the way the ribbon does.</summary>
    /// <param name="box">The check box.</param>
    /// <param name="setter">The name of the internal setter.</param>
    /// <param name="value">The value.</param>
    private static void SetService(RibbonCheckBox box, string setter, object value) =>
        _ = typeof(RibbonControlService).GetMethod(setter, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [box, value]);

    /// <summary>Sets whether the mouse is over the check box, the way the input system does.</summary>
    /// <param name="box">The check box.</param>
    /// <param name="value">Whether the mouse is over the check box.</param>
    private static void SetMouseOver(RibbonCheckBox box, bool value) =>
        _ = typeof(UIElement).GetMethod(nameof(SetMouseOver), BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(box, [value]);

    /// <summary>A check box whose pressed state a test sets.</summary>
    private sealed class PressableCheckBox : RibbonCheckBox
    {
        /// <summary>Sets whether the check box is pressed.</summary>
        /// <param name="value">Whether the check box is pressed.</param>
        public void Press(bool value) => IsPressed = value;
    }
}
