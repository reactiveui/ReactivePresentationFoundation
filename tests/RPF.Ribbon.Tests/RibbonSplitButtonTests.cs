// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the split button of the ribbon: its properties, default styles and templates, the arrangement of its two parts, and its key tips.</summary>
[NotInParallel]
public sealed class RibbonSplitButtonTests
{
    /// <summary>A label.</summary>
    private const string Label = "Paste";

    /// <summary>A title of a tooltip.</summary>
    private const string Title = "Paste options";

    /// <summary>A key tip.</summary>
    private const string KeyTip = "V";

    /// <summary>The name of the header part.</summary>
    private const string HeaderName = "PART_HeaderButton";

    /// <summary>The name of the toggle button.</summary>
    private const string ToggleName = "PART_ToggleButton";

    /// <summary>The name of the border that draws the background of the button.</summary>
    private const string OuterName = "OuterBorder";

    /// <summary>The name of the inner border.</summary>
    private const string InnerName = "InnerBorder";

    /// <summary>The name of the panel that stacks the two parts.</summary>
    private const string StackName = "StackPanel";

    /// <summary>The initial delay of the tooltip of a ribbon control.</summary>
    private const int ShowDelay = 900;

    /// <summary>The height of the header part of a large button.</summary>
    private const double LargeHeaderHeight = 37;

    /// <summary>The height of the toggle button of a large button.</summary>
    private const double LargeToggleHeight = 29;

    /// <summary>The smallest width of a large button.</summary>
    private const double LargeMinWidth = 44;

    /// <summary>The radius of the corners of a button.</summary>
    private const double Corner = 2;

    /// <summary>The name of the setter of the control group of the ribbon control service.</summary>
    private const string SetInGroup = "SetIsInControlGroup";

    /// <summary>The side of the area a button is laid out in.</summary>
    private const double Area = 400;

    /// <summary>The border thickness of the tests of the border.</summary>
    private const double Edge = 2;

    /// <summary>Verifies the properties of the service are shared and the defaults of the properties.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesAndDefaults()
    {
        var button = new RibbonSplitButton { HeaderKeyTip = KeyTip, DropDownToolTipTitle = Title };

        await Assert.That(RibbonSplitButton.CheckedBackgroundProperty).IsSameReferenceAs(RibbonControlService.CheckedBackgroundProperty);
        await Assert.That(RibbonSplitButton.CheckedBorderBrushProperty).IsSameReferenceAs(RibbonControlService.CheckedBorderBrushProperty);
        await Assert.That(button.LabelPosition).IsEqualTo(RibbonSplitButtonLabelPosition.Header);
        await Assert.That(button.IsCheckable).IsFalse();
        await Assert.That(button.IsChecked).IsFalse();
        await Assert.That(button.HeaderKeyTip).IsEqualTo(KeyTip);
        await Assert.That(button.DropDownToolTipTitle).IsEqualTo(Title);
        await Assert.That(button.DropDownToolTipDescription).IsNull();
        await Assert.That(button.DropDownToolTipImageSource).IsNull();
        await Assert.That(button.DropDownToolTipFooterTitle).IsNull();
        await Assert.That(button.DropDownToolTipFooterDescription).IsNull();
        await Assert.That(button.DropDownToolTipFooterImageSource).IsNull();
        await Assert.That(button.HeaderQuickAccessToolBarId).IsNull();
        await Assert.That(button.Command).IsNull();
        await Assert.That(button.CommandParameter).IsNull();
        await Assert.That(button.CommandTarget).IsNull();
        await Assert.That(RibbonSplitButton.IsCheckedProperty.GetMetadata(typeof(RibbonSplitButton)) is FrameworkPropertyMetadata { BindsTwoWayByDefault: true }).IsTrue();
    }

    /// <summary>Verifies the default style: a transparent button with centered content and the brushes of its states from its ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleIsTheOneOfTheTheme()
    {
        var ribbon = new WpfRibbon { MouseOverBackground = Brushes.Orange, CheckedBorderBrush = Brushes.Brown };
        var button = Prepare(new RibbonSplitButton { Label = Label });
        SetService(button, "SetRibbon", ribbon);
        var toolBarSize = button.QuickAccessToolBarControlSizeDefinition;

        await Assert.That(button.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(button.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Center);
        await Assert.That(button.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(button.FocusVisualStyle).IsNull();
        await Assert.That(button.MouseOverBackground).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(button.CheckedBorderBrush).IsSameReferenceAs(Brushes.Brown);
        await Assert.That((toolBarSize.ImageSize, toolBarSize.IsLabelVisible)).IsEqualTo((RibbonImageSize.Small, false));
        await Assert.That(ToolTipService.GetInitialShowDelay(button)).IsEqualTo(ShowDelay);
        await Assert.That(ToolTipService.GetIsEnabled(button)).IsFalse();
    }

    /// <summary>Verifies the template has the header button and the toggle button, which take the properties of the split button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateHasTheTwoPartsThatFollowTheButton()
    {
        var image = new DrawingImage();
        var button = Prepare(new RibbonSplitButton
        {
            Label = Label,
            LargeImageSource = image,
            HeaderKeyTip = KeyTip,
            HeaderQuickAccessToolBarId = "id",
            DropDownToolTipTitle = Title,
            ToolTipTitle = "Header",
        });
        var header = Find<RibbonButton>(button, HeaderName);
        var toggle = Find<RibbonToggleButton>(button, ToggleName);

        await Assert.That(header.Label).IsEqualTo(Label);
        await Assert.That(header.LargeImageSource).IsSameReferenceAs(image);
        await Assert.That(header.ToolTipTitle).IsEqualTo("Header");
        await Assert.That(KeyTipService.GetKeyTip(header)).IsEqualTo(KeyTip);
        await Assert.That(RibbonControlService.GetQuickAccessToolBarId(header)).IsEqualTo("id");
        await Assert.That(header.Focusable).IsFalse();
        await Assert.That(toggle.Label).IsEqualTo(Label);
        await Assert.That(toggle.ToolTipTitle).IsEqualTo(Title);
        await Assert.That(toggle.ClickMode).IsEqualTo(ClickMode.Press);
        await Assert.That(RibbonTwoLineText.GetPathData(toggle)).IsNotNull();
        await Assert.That(Internal<ButtonBase>(button, "HeaderButton")).IsSameReferenceAs(header);
        await Assert.That(Internal<RibbonToggleButton>(button, "PartToggleButton")).IsSameReferenceAs(toggle);
    }

    /// <summary>Verifies a click of the header button raises the click event and runs the command of the button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HeaderClickRaisesTheClickEventAndRunsTheCommand()
    {
        var command = new CountingCommand();
        var button = Prepare(new RibbonSplitButton { Label = Label, Command = command, CommandParameter = Label });
        var clicks = 0;
        button.Click += (_, _) => clicks++;
        var header = Find<RibbonButton>(button, HeaderName);

        Click(header);

        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That((command.Count, command.Parameter)).IsEqualTo((1, (object?)Label));
    }

    /// <summary>Verifies the header part of a checkable button is a toggle button that follows the checked state in both directions.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CheckableButtonHasAToggleButtonAsHeader()
    {
        var button = Prepare(new RibbonSplitButton { Label = Label, IsCheckable = true });
        var header = Find<RibbonToggleButton>(button, HeaderName);

        button.IsChecked = true;
        var fromButton = header.IsChecked;
        header.IsChecked = false;

        await Assert.That(fromButton).IsTrue();
        await Assert.That(button.IsChecked).IsFalse();
        await Assert.That(Find<Border>(button, "OverlayBottomBorder")).IsNotNull();
    }

    /// <summary>Verifies the toggle button follows the drop down and the drop down follows the toggle button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToggleButtonFollowsTheDropDown()
    {
        var window = new Window { Width = Area, Height = Area };
        var button = new RibbonSplitButton { Label = Label };
        _ = button.Items.Add(new RibbonMenuItem { Header = Label });
        window.Content = button;
        window.Show();
        RibbonMenuScene.Pump();
        var toggle = Find<RibbonToggleButton>(button, ToggleName);
        var header = Find<RibbonButton>(button, HeaderName);

        button.IsDropDownOpen = true;
        var opened = (toggle.IsChecked, ToolTipService.GetIsEnabled(header), ToolTipService.GetIsEnabled(toggle));
        toggle.IsChecked = false;
        var closed = button.IsDropDownOpen;
        window.Close();

        await Assert.That(opened).IsEqualTo((true, false, false));
        await Assert.That(closed).IsFalse();
    }

    /// <summary>Verifies a large button stacks the parts, gives them their heights and the label to the toggle button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LargeButtonStacksTheParts()
    {
        var button = Prepare(new RibbonSplitButton { Label = Label, ControlSizeDefinition = Size(RibbonImageSize.Large, true) });
        var header = Find<RibbonButton>(button, HeaderName);
        var toggle = Find<RibbonToggleButton>(button, ToggleName);
        var stack = Find<StackPanel>(button, StackName);

        await Assert.That(button.MinWidth).IsEqualTo(LargeMinWidth);
        await Assert.That((header.Height, toggle.Height)).IsEqualTo((LargeHeaderHeight, LargeToggleHeight));
        await Assert.That(stack.Orientation).IsEqualTo(Orientation.Vertical);
        await Assert.That(RibbonTwoLineText.GetHasTwoLines(toggle)).IsTrue();
        await Assert.That(header.CornerRadius).IsEqualTo(new(Corner, Corner, 0, 0));
        await Assert.That(toggle.CornerRadius).IsEqualTo(new(0, 0, Corner, Corner));
        await Assert.That((toggle.ControlSizeDefinition.ImageSize, toggle.ControlSizeDefinition.IsLabelVisible)).IsEqualTo((RibbonImageSize.Collapsed, true));
    }

    /// <summary>Verifies a small button puts the label at the header part or the drop down part, as the label position says.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SmallButtonPutsTheLabelWhereTheLabelPositionSays()
    {
        var button = Prepare(new RibbonSplitButton { Label = Label, ControlSizeDefinition = Size(RibbonImageSize.Small, true) });
        var header = Find<RibbonButton>(button, HeaderName);
        var toggle = Find<RibbonToggleButton>(button, ToggleName);

        var atHeader = (header.ControlSizeDefinition.ImageSize, header.ControlSizeDefinition.IsLabelVisible);
        button.LabelPosition = RibbonSplitButtonLabelPosition.DropDown;
        var atDropDown = (header.ControlSizeDefinition.IsLabelVisible, toggle.ControlSizeDefinition.ImageSize, toggle.ControlSizeDefinition.IsLabelVisible);
        button.ControlSizeDefinition = Size(RibbonImageSize.Small, false);
        var withoutLabel = (header.ControlSizeDefinition.ImageSize, header.ControlSizeDefinition.IsLabelVisible);

        await Assert.That(atHeader).IsEqualTo((RibbonImageSize.Small, true));
        await Assert.That(atDropDown).IsEqualTo((false, RibbonImageSize.Collapsed, true));
        await Assert.That(withoutLabel).IsEqualTo((RibbonImageSize.Small, false));
    }

    /// <summary>Verifies a button without an image puts the label at the header part or the drop down part, as the label position says.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CollapsedButtonPutsTheLabelWhereTheLabelPositionSays()
    {
        var button = Prepare(new RibbonSplitButton { Label = Label, ControlSizeDefinition = Size(RibbonImageSize.Collapsed, true) });
        var header = Find<RibbonButton>(button, HeaderName);
        var toggle = Find<RibbonToggleButton>(button, ToggleName);

        var atHeader = (header.ControlSizeDefinition.ImageSize, header.ControlSizeDefinition.IsLabelVisible);
        button.LabelPosition = RibbonSplitButtonLabelPosition.DropDown;
        var atDropDown = (header.ControlSizeDefinition.IsLabelVisible, toggle.ControlSizeDefinition.IsLabelVisible);
        button.ControlSizeDefinition = Size(RibbonImageSize.Collapsed, false);
        var withoutLabel = (header.ControlSizeDefinition.ImageSize, header.ControlSizeDefinition.IsLabelVisible);

        await Assert.That(atHeader).IsEqualTo((RibbonImageSize.Collapsed, true));
        await Assert.That(atDropDown).IsEqualTo((false, true));
        await Assert.That(withoutLabel).IsEqualTo((RibbonImageSize.Collapsed, false));
    }

    /// <summary>Verifies the parts of a button in the quick access toolbar take their height from their content, and the header cannot be added by itself.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ButtonInTheToolBarHasNoFixedHeights()
    {
        var button = Prepare(new RibbonSplitButton { Label = Label, ControlSizeDefinition = Size(RibbonImageSize.Large, true), HeaderQuickAccessToolBarId = "id" });
        var header = Find<RibbonButton>(button, HeaderName);
        var toggle = Find<RibbonToggleButton>(button, ToggleName);

        SetService(button, "SetIsInQuickAccessToolBar", true);

        await Assert.That((double.IsNaN(header.Height), double.IsNaN(toggle.Height))).IsEqualTo((true, true));
        await Assert.That(RibbonControlService.GetCanAddToQuickAccessToolBarDirectly(header)).IsFalse();
    }

    /// <summary>Verifies the toggle button loses the edge it shares with the header part, and a button in a control group has no border of its own.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BorderThicknessIsSplitBetweenTheParts()
    {
        var button = Prepare(new RibbonSplitButton { Label = Label, BorderThickness = new(Edge), ControlSizeDefinition = Size(RibbonImageSize.Small, true) });
        var header = Find<RibbonButton>(button, HeaderName);
        var toggle = Find<RibbonToggleButton>(button, ToggleName);

        var beside = toggle.BorderThickness;
        button.ControlSizeDefinition = Size(RibbonImageSize.Large, true);
        var above = toggle.BorderThickness;
        SetService(button, SetInGroup, true);
        var inGroup = (toggle.BorderThickness, header.BorderThickness);

        await Assert.That(beside).IsEqualTo(new(0, Edge, Edge, Edge));
        await Assert.That(above).IsEqualTo(new(Edge, 0, Edge, Edge));
        await Assert.That(inGroup.Item1).IsEqualTo(default(Thickness));
        await Assert.That(inGroup.Item2).IsEqualTo(new(0, 0, 0, 1));
    }

    /// <summary>Verifies a button in a control group draws a single border at its right edge and no corners.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ButtonInAControlGroupHasNoCorners()
    {
        var ribbon = new WpfRibbon { BorderBrush = Brushes.Gray };
        var button = Prepare(new RibbonSplitButton { Label = Label });
        SetService(button, "SetRibbon", ribbon);
        var outer = Find<Border>(button, OuterName);
        var normal = outer.CornerRadius.TopLeft;

        SetService(button, SetInGroup, true);

        await Assert.That(normal).IsEqualTo(Corner);
        await Assert.That(outer.CornerRadius.TopLeft).IsEqualTo(0);
        await Assert.That(outer.BorderThickness).IsEqualTo(new(0, 0, 1, 0));
        await Assert.That(outer.BorderBrush).IsSameReferenceAs(Brushes.Gray);
        await Assert.That(Find<Border>(button, InnerName).CornerRadius.TopLeft).IsEqualTo(0);
    }

    /// <summary>Verifies a checked button draws its background with the checked brush, and the toggle border with the checked border brush.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CheckedButtonUsesTheCheckedBrushes()
    {
        var button = Prepare(new RibbonSplitButton { Label = Label, IsCheckable = true, CheckedBackground = Brushes.Green, CheckedBorderBrush = Brushes.Brown });
        var outer = Find<Border>(button, OuterName);
        var toggle = Find<RibbonToggleButton>(button, ToggleName);

        button.IsChecked = true;

        await Assert.That(outer.Background).IsSameReferenceAs(Brushes.Green);
        await Assert.That(toggle.BorderBrush).IsSameReferenceAs(Brushes.Brown);
    }

    /// <summary>Verifies a disabled button draws its text gray.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisabledButtonHasGrayText()
    {
        var button = Prepare(new RibbonSplitButton { Label = Label });
        var main = Find<Grid>(button, "MainGrid");

        button.IsEnabled = false;

        await Assert.That(((SolidColorBrush)TextElement.GetForeground(main)).Color).IsEqualTo(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));
    }

    /// <summary>Verifies the key tip of the button is placed at the toggle part, and the key tip of the header at its image.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipsFollowTheSizeOfTheButton()
    {
        var button = Prepare(new RibbonSplitButton { Label = Label, ControlSizeDefinition = Size(RibbonImageSize.Large, true) });
        var header = Find<RibbonButton>(button, HeaderName);
        var own = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = button };
        var headers = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = header };

        button.RaiseEvent(own);
        button.RaiseEvent(headers);
        var large = (own.KeyTipVerticalPlacement, headers.KeyTipVerticalPlacement);
        button.ControlSizeDefinition = Size(RibbonImageSize.Small, true);
        button.HeaderKeyTip = KeyTip;
        var smallOwn = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = button };
        var smallHeader = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = header };
        button.RaiseEvent(smallOwn);
        button.RaiseEvent(smallHeader);

        await Assert.That(large).IsEqualTo((KeyTipVerticalPlacement.KeyTipCenterAtTargetBottom, KeyTipVerticalPlacement.KeyTipCenterAtTargetTop));
        await Assert.That(smallOwn.KeyTipHorizontalPlacement).IsEqualTo(KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter);
        await Assert.That(smallOwn.PlacementTarget).IsSameReferenceAs(Find<RibbonToggleButton>(button, ToggleName));
        await Assert.That(smallHeader.KeyTipHorizontalPlacement).IsEqualTo(KeyTipHorizontalPlacement.KeyTipLeftAtTargetCenter);
        await Assert.That(smallHeader.PlacementTarget).IsSameReferenceAs(Internal<Image>(header, nameof(Image)));
    }

    /// <summary>Verifies the split button does not give the control group to the header part, as the base class does to its toggle button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ControlGroupIsNotTransferredToTheToggleButtonByTheBase()
    {
        var button = new RibbonSplitButton { Label = Label };
        SetService(button, SetInGroup, true);
        _ = Prepare(button);
        var toggle = Find<RibbonToggleButton>(button, ToggleName);

        await Assert.That(toggle.IsInControlGroup).IsFalse();
    }

    /// <summary>Verifies the popup of the button opens below it in a shown window and has the containers of the items.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PopupOpensInAWindow()
    {
        var button = new RibbonSplitButton { Label = Label };
        _ = button.Items.Add(new RibbonMenuItem { Header = Label });
        var window = new Window { Content = button, Width = Area, Height = Area };
        window.Show();
        RibbonMenuScene.Pump();
        var popup = Find<Popup>(button, "PART_Popup");

        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var opened = popup.IsOpen;
        var container = button.ItemContainerGenerator.ContainerFromIndex(0);
        window.Close();

        await Assert.That(opened).IsTrue();
        await Assert.That(container).IsTypeOf<RibbonMenuItem>();
    }

    /// <summary>Clicks a button, which runs its command and raises its click event.</summary>
    /// <param name="button">The button.</param>
    private static void Click(ButtonBase button) =>
        _ = typeof(ButtonBase).GetMethod("OnClick", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(button, null);

    /// <summary>Creates a size definition.</summary>
    /// <param name="imageSize">The size of the image.</param>
    /// <param name="isLabelVisible">Whether the label shows.</param>
    /// <returns>The size definition.</returns>
    private static RibbonControlSizeDefinition Size(RibbonImageSize imageSize, bool isLabelVisible) => new() { ImageSize = imageSize, IsLabelVisible = isLabelVisible };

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

    /// <summary>Gives a split button its default style and builds the visual tree of its template.</summary>
    /// <param name="button">The split button.</param>
    /// <returns>The same button, with its template applied.</returns>
    private static RibbonSplitButton Prepare(RibbonSplitButton button)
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
    private static T Find<T>(RibbonSplitButton button, string name)
        where T : FrameworkElement => (T)button.Template!.FindName(name, button)!;

    /// <summary>A command that counts how often it ran and keeps its last parameter.</summary>
    private sealed class CountingCommand : ICommand
    {
        /// <inheritdoc/>
        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        /// <summary>Gets how often the command ran.</summary>
        public int Count { get; private set; }

        /// <summary>Gets the parameter of the last run.</summary>
        public object? Parameter { get; private set; }

        /// <inheritdoc/>
        public bool CanExecute(object? parameter) => true;

        /// <inheritdoc/>
        public void Execute(object? parameter)
        {
            Count++;
            Parameter = parameter;
        }
    }
}
