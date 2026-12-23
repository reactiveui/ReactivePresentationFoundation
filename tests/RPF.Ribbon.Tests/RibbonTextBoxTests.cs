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
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the text box of the ribbon.</summary>
public sealed class RibbonTextBoxTests
{
    /// <summary>The label of the text box.</summary>
    private const string Label = "Zoom";

    /// <summary>The key tip of the text box.</summary>
    private const string KeyTip = "Z";

    /// <summary>The title of the tooltip.</summary>
    private const string ToolTipTitle = "Zoom";

    /// <summary>The description in the tooltip.</summary>
    private const string ToolTipDescription = "Set the zoom.";

    /// <summary>The name of the border around the text box.</summary>
    private const string MainBorderName = "MainBorder";

    /// <summary>The name of the image.</summary>
    private const string ImageName = "Image";

    /// <summary>The name of the grid that stacks the image above the label and the box.</summary>
    private const string GridName = "Grid";

    /// <summary>The name of the grid that holds the label and the box.</summary>
    private const string InnerGridName = "InnerGrid";

    /// <summary>The name of the grid around the label.</summary>
    private const string TwoLineTextPanelName = "TwoLineTextPanel";

    /// <summary>The name of the label.</summary>
    private const string TwoLineTextName = "TwoLineText";

    /// <summary>The name of the rectangle that shows the keyboard focus.</summary>
    private const string FocusVisualName = "FocusVisual";

    /// <summary>The name of the border around the text.</summary>
    private const string BoxName = "Border";

    /// <summary>The name of the part that hosts the text.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>The width of the box in the default style.</summary>
    private const double DefaultBoxWidth = 80;

    /// <summary>The available size of a measure pass.</summary>
    private const double Available = 300;

    /// <summary>The available height of a measure pass.</summary>
    private const double AvailableHeight = 100;

    /// <summary>The width of a wider box.</summary>
    private const double WideBoxWidth = 120;

    /// <summary>The height of a text box with a large image.</summary>
    private const double LargeHeight = 66;

    /// <summary>The smallest width of a text box with a large image.</summary>
    private const double LargeMinWidth = 44;

    /// <summary>The smallest height of the grid with the label and the box of a text box with a large image.</summary>
    private const double LargeGridMinHeight = 26;

    /// <summary>The height of a text box with a small image.</summary>
    private const double SmallHeight = 22;

    /// <summary>The side of the large image.</summary>
    private const double LargeImageSize = 32;

    /// <summary>The side of the small image.</summary>
    private const double SmallImageSize = 16;

    /// <summary>The opacity of the image of a disabled text box.</summary>
    private const double DisabledOpacity = 0.5;

    /// <summary>The alpha of the background of the default style.</summary>
    private const byte DefaultBackgroundAlpha = 0xEE;

    /// <summary>The number of executions after the Enter key was pressed twice.</summary>
    private const int Twice = 2;

    /// <summary>The parameter of the commands.</summary>
    private const string Parameter = "parameter";

    /// <summary>The index of the column of the label and the box in a grid with the image.</summary>
    private const int TextColumn = 1;

    /// <summary>Verifies the text box shares the properties of the ribbon control service and the key tip service, and owns its command properties.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesAreTheServicePropertiesAndItsOwn()
    {
        var box = new RibbonTextBox { Label = Label, KeyTip = KeyTip, MouseOverBackground = Brushes.Orange, FocusedBorderBrush = Brushes.Brown };
        var target = new Border();
        box.CommandParameter = Parameter;
        box.CommandTarget = target;
        box.TextBoxWidth = WideBoxWidth;

        await Assert.That(RibbonTextBox.LabelProperty).IsSameReferenceAs(RibbonControlService.LabelProperty);
        await Assert.That(RibbonTextBox.LargeImageSourceProperty).IsSameReferenceAs(RibbonControlService.LargeImageSourceProperty);
        await Assert.That(RibbonTextBox.ControlSizeDefinitionProperty).IsSameReferenceAs(RibbonControlService.ControlSizeDefinitionProperty);
        await Assert.That(RibbonTextBox.FocusedBorderBrushProperty).IsSameReferenceAs(RibbonControlService.FocusedBorderBrushProperty);
        await Assert.That(RibbonTextBox.KeyTipProperty).IsSameReferenceAs(KeyTipService.KeyTipProperty);
        await Assert.That(RibbonTextBox.CommandProperty.OwnerType).IsEqualTo(typeof(RibbonTextBox));
        await Assert.That(RibbonTextBox.TextBoxWidthProperty.OwnerType).IsEqualTo(typeof(RibbonTextBox));
        await Assert.That(RibbonControlService.GetLabel(box)).IsEqualTo(Label);
        await Assert.That(RibbonControlService.GetMouseOverBackground(box)).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(KeyTipService.GetKeyTip(box)).IsEqualTo(KeyTip);
        await Assert.That(box.CommandParameter).IsEqualTo(Parameter);
        await Assert.That(box.CommandTarget).IsSameReferenceAs(target);
        await Assert.That(box.TextBoxWidth).IsEqualTo(WideBoxWidth);
        await Assert.That(box.CanAddToQuickAccessToolBarDirectly).IsTrue();
        await Assert.That(box.IsInControlGroup).IsFalse();
        await Assert.That(box.IsInQuickAccessToolBar).IsFalse();
        await Assert.That(box.Ribbon).IsNull();
    }

    /// <summary>Checks the theme's ClearType background structure.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [NotInParallel]
    public async Task ClearTypeContentTemplateHasTwoBackgroundLayers()
    {
        const int expectedCount = 2;
        var box = Create(new() { Text = "ClearType" });
        using var scene = new KeyTipScene(box);
        KeyTipScene.Pump();
        scene.Window.UpdateLayout();
        KeyTipScene.Pump();
        var host = Find<ScrollViewer>(box, ContentHostName);
        await Assert.That(host.ContentTemplate).IsNotNull();
        var canvasVisual = FindBackgroundCanvas(host);
        await Assert.That(canvasVisual).IsNotNull();
        var grid = (Grid)VisualTreeHelper.GetParent(canvasVisual!)!;
        var canvas = (Canvas)grid.Children[0];
        await Assert.That(RenderOptions.GetClearTypeHint(grid)).IsEqualTo(ClearTypeHint.Enabled);
        await Assert.That(canvas.Width).IsEqualTo(0);
        await Assert.That(canvas.Height).IsEqualTo(0);
        await Assert.That(canvas.Children.Count).IsEqualTo(expectedCount);
        await Assert.That(grid.Children[1] is ContentPresenter).IsTrue();
        await Assert.That(host.ActualWidth).IsGreaterThan(0D);
        await Assert.That(host.ActualHeight).IsGreaterThan(0D);
        await Assert.That(((Rectangle)canvas.Children[0]).Width).IsEqualTo(host.ActualWidth);
        await Assert.That(((Rectangle)canvas.Children[1]).Height).IsEqualTo(host.ActualHeight);
    }

    /// <summary>Verifies the default style: a translucent white box that takes its brushes from its ribbon, and a label in the quick access toolbar.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleIsTheOneOfTheTheme()
    {
        var ribbon = new System.Windows.Controls.Ribbon.Ribbon { BorderBrush = Brushes.Blue };
        var box = Create(new());
        var toolBarSize = box.QuickAccessToolBarControlSizeDefinition;
        var background = ((SolidColorBrush)box.Background!).Color;

        SetService(box, "SetRibbon", ribbon);

        await Assert.That(background.A).IsEqualTo(DefaultBackgroundAlpha);
        await Assert.That(box.BorderBrush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(box.BorderThickness.Left).IsEqualTo(1);
        await Assert.That(box.AllowDrop).IsTrue();
        await Assert.That(box.FocusVisualStyle).IsNull();
        await Assert.That(box.TextBoxWidth).IsEqualTo(DefaultBoxWidth);
        await Assert.That(box.MouseOverBorderBrush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(box.FocusedBorderBrush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(box.MouseOverBackground).IsSameReferenceAs(Brushes.White);
        await Assert.That(box.FocusedBackground).IsSameReferenceAs(Brushes.White);
        await Assert.That(toolBarSize.ImageSize).IsEqualTo(RibbonImageSize.Collapsed);
        await Assert.That(toolBarSize.IsLabelVisible).IsTrue();
    }

    /// <summary>Verifies the template has the parts of the theme, a content host of the width of the box and the default context menu of the ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateHasTheNamedPartsAndTheDefaultContextMenu()
    {
        var box = Create(new() { Label = Label });
        var main = Find<Border>(box, MainBorderName);
        var boxBorder = Find<Border>(box, BoxName);
        var host = Find<ScrollViewer>(box, ContentHostName);
        var label = Find<RibbonTwoLineText>(box, TwoLineTextName);
        var focus = Find<Rectangle>(box, FocusVisualName);
        var image = Find<Image>(box, ImageName);
        var focusVisibility = focus.Visibility;
        var hostWidth = host.Width;
        var menu = box.ContextMenu;
        var shared = (Fill: boxBorder.Background, Edge: boxBorder.BorderBrush, Thickness: boxBorder.BorderThickness.Left);

        await Assert.That(main).IsNotNull();
        await Assert.That(image).IsNotNull();
        await Assert.That(shared.Fill).IsSameReferenceAs(box.Background);
        await Assert.That(shared.Edge).IsSameReferenceAs(box.BorderBrush);
        await Assert.That(shared.Thickness).IsEqualTo(1);
        await Assert.That(hostWidth).IsEqualTo(DefaultBoxWidth);
        await Assert.That(focusVisibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(label.Text).IsEqualTo(Label);
        await Assert.That(menu).IsTypeOf<RibbonContextMenu>();
    }

    /// <summary>Verifies the width of the box follows the text box width, and a star width of the size definition lets the box fill the space.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BoxWidthFollowsTheTextBoxWidthAndAStarWidthStretchesTheBox()
    {
        var size = new RibbonControlSizeDefinition();
        var box = Create(new() { Label = Label, ControlSizeDefinition = size });
        var host = Find<ScrollViewer>(box, ContentHostName);
        var boxBorder = Find<Border>(box, BoxName);
        var grid = Find<Grid>(box, GridName);
        var inner = Find<Grid>(box, InnerGridName);
        var outer = (Grid)Find<Border>(box, MainBorderName).Child;

        box.TextBoxWidth = WideBoxWidth;
        var wide = host.Width;
        var fixedColumns = (Outer: outer.ColumnDefinitions[TextColumn].Width.IsAuto, Inner: inner.ColumnDefinitions[TextColumn].Width.IsAuto);
        size.Width = new(1, RibbonControlLengthUnitType.Star);
        var star = (host.Width, Box: boxBorder.HorizontalAlignment, Grid: grid.HorizontalAlignment, Inner: inner.HorizontalAlignment);
        var starColumns = (Outer: outer.ColumnDefinitions[TextColumn].Width.IsStar, Inner: inner.ColumnDefinitions[TextColumn].Width.IsStar);

        await Assert.That(wide).IsEqualTo(WideBoxWidth);
        await Assert.That(fixedColumns).IsEqualTo((true, true));
        await Assert.That(double.IsNaN(star.Width)).IsTrue();
        await Assert.That((star.Box, star.Grid, star.Inner)).IsEqualTo((HorizontalAlignment.Stretch, HorizontalAlignment.Stretch, HorizontalAlignment.Stretch));
        await Assert.That(starColumns).IsEqualTo((true, true));
    }

    /// <summary>Verifies the content host of the template shows the text of the text box, at the width of the box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ContentHostShowsTheText()
    {
        var box = Create(new() { Label = Label, Text = "text" });
        var host = Find<ScrollViewer>(box, ContentHostName);

        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        var contentName = host.Content?.GetType().Name;
        var width = host.ActualWidth;

        await Assert.That(contentName).IsEqualTo("TextBoxView");
        await Assert.That(width).IsEqualTo(DefaultBoxWidth);
    }

    /// <summary>Verifies a text box with a large image shows it above the label and the box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LargeTextBoxShowsTheImageAboveTheLabel()
    {
        var large = new DrawingImage();
        var box = Create(new() { Label = Label, LargeImageSource = large, ControlSizeDefinition = new() { ImageSize = RibbonImageSize.Large } });
        var image = Find<Image>(box, ImageName);
        var grid = Find<Grid>(box, GridName);
        var label = Find<RibbonTwoLineText>(box, TwoLineTextName);

        await Assert.That((box.Height, box.MinWidth)).IsEqualTo((LargeHeight, LargeMinWidth));
        await Assert.That(image.Source).IsSameReferenceAs(large);
        await Assert.That((image.Width, image.Height)).IsEqualTo((LargeImageSize, LargeImageSize));
        await Assert.That((Grid.GetRow(image), Grid.GetColumn(image))).IsEqualTo((0, TextColumn));
        await Assert.That(grid.MinHeight).IsEqualTo(LargeGridMinHeight);
        await Assert.That(RibbonTwoLineText.GetHasTwoLines(label)).IsTrue();
    }

    /// <summary>Verifies a text box with a small image shows it beside the label, hides the label or the image as its size says.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SmallTextBoxShowsTheImageBesideTheLabel()
    {
        var smallSource = new DrawingImage();
        var size = new RibbonControlSizeDefinition { ImageSize = RibbonImageSize.Small };
        var box = Create(new() { Label = Label, LargeImageSource = new DrawingImage(), SmallImageSource = smallSource, ControlSizeDefinition = size });
        var image = Find<Image>(box, ImageName);
        var inner = Find<Grid>(box, InnerGridName);
        var labelPanel = Find<Grid>(box, TwoLineTextPanelName);
        var label = Find<RibbonTwoLineText>(box, TwoLineTextName);
        var arranged = (
            BoxHeight: box.Height,
            image.Source,
            Side: (image.Width, image.Height),
            Alignment: image.HorizontalAlignment,
            Cell: (Grid.GetRow(image), Grid.GetColumn(image)),
            InnerMargin: inner.Margin.Left,
            LabelLeft: label.Margin.Left,
            TwoLines: RibbonTwoLineText.GetHasTwoLines(label));

        size.IsLabelVisible = false;
        var withoutLabel = labelPanel.Visibility;
        size.ImageSize = RibbonImageSize.Collapsed;
        var withoutImage = image.Visibility;

        await Assert.That(arranged.BoxHeight).IsEqualTo(SmallHeight);
        await Assert.That(arranged.Source).IsSameReferenceAs(smallSource);
        await Assert.That(arranged.Side).IsEqualTo((SmallImageSize, SmallImageSize));
        await Assert.That(arranged.Alignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(arranged.Cell).IsEqualTo((1, 0));
        await Assert.That(arranged.InnerMargin).IsEqualTo(0);
        await Assert.That(arranged.LabelLeft).IsEqualTo(Twice);
        await Assert.That(arranged.TwoLines).IsFalse();
        await Assert.That(withoutLabel).IsEqualTo(Visibility.Collapsed);
        await Assert.That(withoutImage).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>Verifies the mouse over and the keyboard focus give the box the mouse over brushes, the keyboard cues show the focus rectangle, and a disabled text box is dimmed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StatesChangeTheBox()
    {
        var box = Create(new() { Label = Label, MouseOverBackground = Brushes.Orange, MouseOverBorderBrush = Brushes.Brown });
        var boxBorder = Find<Border>(box, BoxName);
        var image = Find<Image>(box, ImageName);
        var main = Find<Border>(box, MainBorderName);
        var focus = Find<Rectangle>(box, FocusVisualName);
        var plain = (boxBorder.Background, boxBorder.BorderBrush);

        SetMouseOver(box, true);
        var hot = (Fill: boxBorder.Background, Edge: boxBorder.BorderBrush);
        SetMouseOver(box, false);
        SetKeyboardFocused(box, true);
        var focused = (Fill: boxBorder.Background, Edge: boxBorder.BorderBrush);
        SetKeyboardFocused(box, false);
        SetService(box, "SetShowKeyboardCues", true);
        var cues = focus.Visibility;
        box.IsEnabled = false;
        var disabled = (ImageOpacity: image.Opacity, Fill: ((SolidColorBrush)boxBorder.Background!).Color.A, Text: ((SolidColorBrush)TextElement.GetForeground(main)!).Color);
        box.IsEnabled = true;
        var enabled = (image.Opacity, boxBorder.Background);

        await Assert.That(hot.Fill).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(hot.Edge).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(focused).IsEqualTo(hot);
        await Assert.That(cues).IsEqualTo(Visibility.Visible);
        await Assert.That(disabled.ImageOpacity).IsEqualTo(DisabledOpacity);
        await Assert.That(disabled.Fill).IsEqualTo((byte)0x90);
        await Assert.That(disabled.Text).IsEqualTo(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));
        await Assert.That(enabled.Opacity).IsEqualTo(1);
        await Assert.That(enabled.Background).IsSameReferenceAs(plain.Background);
    }

    /// <summary>Verifies a text box in a control group draws only the line to the next control.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GroupedTextBoxDrawsOnlyTheSeparatingLine()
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

    /// <summary>Verifies the Enter key runs the command with its parameter, asks the popups to close, and other keys do neither.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EnterRunsTheCommandAndDismissesPopups()
    {
        var command = new CountingCommand();
        var box = new RibbonTextBox { Command = command, CommandParameter = Parameter };
        var dismissals = 0;
        RibbonControlService.AddDismissPopupHandler(box, (_, _) => dismissals++);

        Press(box, Key.A);
        var afterLetter = (command.Executions, dismissals);
        Press(box, Key.Enter);
        var afterEnter = (command.Executions, dismissals, command.LastParameter);
        Press(box, Key.Enter);
        var afterSecondEnter = (command.Executions, dismissals);

        await Assert.That(afterLetter).IsEqualTo((0, 0));
        await Assert.That(afterEnter).IsEqualTo((1, 1, (object)Parameter));
        await Assert.That(afterSecondEnter).IsEqualTo((Twice, Twice));
    }

    /// <summary>Verifies the Enter key without a command only asks the popups to close, and a command that cannot run does not run.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EnterWithoutACommandOnlyDismissesPopups()
    {
        var command = new CountingCommand { Allowed = false };
        var box = new RibbonTextBox();
        var dismissals = 0;
        RibbonControlService.AddDismissPopupHandler(box, (_, _) => dismissals++);

        Press(box, Key.Enter);
        var withoutCommand = dismissals;
        box.Command = command;
        Press(box, Key.Enter);
        var withBlockedCommand = (command.Executions, dismissals);
        command.Allowed = true;
        Press(box, Key.Enter);
        var withAllowedCommand = command.Executions;

        await Assert.That(withoutCommand).IsEqualTo(1);
        await Assert.That(withBlockedCommand).IsEqualTo((0, Twice));
        await Assert.That(withAllowedCommand).IsEqualTo(1);
    }

    /// <summary>Verifies a text box is disabled while its command cannot run, follows the command, and a change of the parameter or of the command asks again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TextBoxIsDisabledWhileTheCommandCannotRun()
    {
        var command = new CountingCommand { Allowed = false };
        var other = new CountingCommand { AllowedParameter = Parameter };
        var box = new RibbonTextBox();
        var enabledWithout = box.IsEnabled;

        box.Command = command;
        var blocked = box.IsEnabled;
        command.Allowed = true;
        var allowed = box.IsEnabled;
        box.Command = other;
        var parameterNeeded = box.IsEnabled;
        box.CommandParameter = Parameter;
        var parameterGiven = box.IsEnabled;
        box.Command = null;
        var restored = box.IsEnabled;
        command.Allowed = false;
        var detached = box.IsEnabled;

        await Assert.That(enabledWithout).IsTrue();
        await Assert.That(blocked).IsFalse();
        await Assert.That(allowed).IsTrue();
        await Assert.That(parameterNeeded).IsFalse();
        await Assert.That(parameterGiven).IsTrue();
        await Assert.That(restored).IsTrue();
        await Assert.That(detached).IsTrue();
    }

    /// <summary>Verifies a routed command runs on the command target, or on the text box itself, when a binding allows it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RoutedCommandRunsOnTheTargetOrOnTheTextBox()
    {
        var routed = new RoutedUICommand("Zoom", "Zoom", typeof(RibbonTextBoxTests));
        var executed = 0;
        var box = new RibbonTextBox { Command = routed, CommandParameter = Parameter };
        var enabledWithoutBinding = box.IsEnabled;
        _ = box.CommandBindings.Add(new(routed, (_, _) => executed++, static (_, e) => e.CanExecute = true));
        box.CommandParameter = null;
        var enabledWithBinding = box.IsEnabled;
        Press(box, Key.Enter);
        var target = new Border();
        var bound = new RibbonTextBox { Command = routed, CommandTarget = target };
        var withoutHandler = bound.IsEnabled;

        await Assert.That(enabledWithoutBinding).IsFalse();
        await Assert.That(enabledWithBinding).IsTrue();
        await Assert.That(executed).IsEqualTo(1);
        await Assert.That(withoutHandler).IsFalse();
    }

    /// <summary>Verifies the editing keys of the text box still work, since the text box of RPF edits in its key down handler.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EditingKeysStillEditTheText()
    {
        var box = new RibbonTextBox { Text = "abc" };
        box.Select("abc".Length, 0);

        Press(box, Key.Back);

        await Assert.That(box.Text).IsEqualTo("ab");
    }

    /// <summary>Verifies the tooltip properties build a ribbon tooltip, which a tooltip of its own replaces and an emptied title removes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToolTipPropertiesBuildARibbonToolTip()
    {
        var box = new RibbonTextBox();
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

    /// <summary>Verifies the key tip is placed for the size of the text box: below a large one, at the box of a smaller one, and at the middle in the quick access toolbar.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipIsPlacedForTheSizeOfTheTextBox()
    {
        var size = new RibbonControlSizeDefinition { ImageSize = RibbonImageSize.Large };
        var box = Create(new() { Label = Label, KeyTip = KeyTip, ControlSizeDefinition = size });
        var host = Find<ScrollViewer>(box, ContentHostName);

        var large = Activate(box);
        size.ImageSize = RibbonImageSize.Small;
        var small = Activate(box);
        SetService(box, "SetIsInQuickAccessToolBar", true);
        var inToolBar = Activate(box);

        await Assert.That((large.KeyTipHorizontalPlacement, large.KeyTipVerticalPlacement))
            .IsEqualTo((KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter, KeyTipVerticalPlacement.KeyTipCenterAtTargetBottom));
        await Assert.That((small.KeyTipHorizontalPlacement, small.KeyTipVerticalPlacement))
            .IsEqualTo((KeyTipHorizontalPlacement.KeyTipLeftAtTargetCenter, KeyTipVerticalPlacement.KeyTipCenterAtTargetCenter));
        await Assert.That(small.PlacementTarget).IsSameReferenceAs(host);
        await Assert.That(inToolBar.KeyTipVerticalPlacement).IsEqualTo(KeyTipVerticalPlacement.KeyTipTopAtTargetCenter);
    }

    /// <summary>Verifies typing the key tip applies the template if needed, handles the event and leaves events of other elements alone.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipAppliesTheTemplateAndHandlesTheEvent()
    {
        var box = new RibbonTextBox { KeyTip = KeyTip };
        box.UpdateDefaultStyle();
        var accessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent };

        box.RaiseEvent(accessed);
        var host = Find<ScrollViewer>(box, ContentHostName);
        var other = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent, Source = new Border() };
        var forwarded = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent };

        await Assert.That(accessed.Handled).IsTrue();
        await Assert.That(host).IsNotNull();
        await Assert.That(other.Handled).IsFalse();
        await Assert.That(forwarded.PlacementTarget).IsNull();
    }

    /// <summary>Verifies the automation peer takes its name from the label, its access key from the key tip, its help text from the tooltip and its accelerator from the command.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerDescribesTheTextBox()
    {
        var command = new RoutedUICommand("Zoom", "Zoom", typeof(RibbonTextBoxTests));
        var box = new RibbonTextBox { Label = Label, KeyTip = KeyTip, ToolTipTitle = ToolTipTitle, ToolTipDescription = ToolTipDescription, Command = command };
        var peer = UIElementAutomationPeer.CreatePeerForElement(box)!;

        await Assert.That(peer).IsTypeOf<RibbonTextBoxAutomationPeer>();
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonTextBox));
        await Assert.That(peer.GetName()).IsEqualTo(Label);
        await Assert.That(peer.GetAccessKey()).IsEqualTo(KeyTip);
        await Assert.That(peer.GetHelpText()).IsEqualTo(ToolTipDescription);
        await Assert.That(peer.GetAcceleratorKey()).IsEqualTo(command.Text);
        await Assert.That(peer.GetPattern(PatternInterface.Invoke)).IsSameReferenceAs(peer);
    }

    /// <summary>Verifies invoking the peer of a disabled text box fails, and invoking that of an enabled one runs the command later.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InvokingThePeerRunsTheCommandLater()
    {
        var command = new CountingCommand();
        var box = new RibbonTextBox { Command = command, CommandParameter = Parameter };
        var provider = (IInvokeProvider)UIElementAutomationPeer.CreatePeerForElement(box)!.GetPattern(PatternInterface.Invoke)!;

        provider.Invoke();
        var before = command.Executions;
        box.Dispatcher.Invoke(static () => { }, DispatcherPriority.Background);
        var after = command.Executions;
        box.IsEnabled = false;

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(after).IsEqualTo(1);
        await Assert.That(() => provider.Invoke()).Throws<ElementNotEnabledException>();
    }

    /// <summary>Finds the instantiated background canvas in the actual content host.</summary>
    /// <param name="visual">The visual to search.</param>
    /// <returns>The background canvas, or null.</returns>
    private static Canvas? FindBackgroundCanvas(DependencyObject visual)
    {
        if (visual is Canvas canvas && canvas.Name == "BackgroundCanvas") return canvas;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(visual); i++)
        {
            var found = FindBackgroundCanvas(VisualTreeHelper.GetChild(visual, i));
            if (found is not null) return found;
        }

        return null;
    }

    /// <summary>Raises the event that asks a text box where its key tip goes.</summary>
    /// <param name="box">The text box.</param>
    /// <returns>The event data with the placement the text box chose.</returns>
    private static ActivatingKeyTipEventArgs Activate(RibbonTextBox box)
    {
        var args = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent };
        box.RaiseEvent(args);
        return args;
    }

    /// <summary>Presses a key on a text box.</summary>
    /// <param name="box">The text box.</param>
    /// <param name="key">The key.</param>
    private static void Press(RibbonTextBox box, Key key) => box.RaiseEvent(new KeyEventArgs(key) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Activates the default style of a text box and applies its template.</summary>
    /// <param name="box">The text box to prepare.</param>
    /// <returns>The same text box, with its template applied.</returns>
    private static RibbonTextBox Create(RibbonTextBox box)
    {
        box.UpdateDefaultStyle();
        _ = box.ApplyTemplate();
        return box;
    }

    /// <summary>Finds a named element of the template of a text box.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="box">The text box.</param>
    /// <param name="name">The name of the element.</param>
    /// <returns>The element.</returns>
    private static T Find<T>(RibbonTextBox box, string name)
        where T : FrameworkElement => (T)box.Template!.FindName(name, box)!;

    /// <summary>Sets a property of the ribbon control service that only the ribbon sets, the way the ribbon does.</summary>
    /// <param name="box">The text box.</param>
    /// <param name="setter">The name of the internal setter.</param>
    /// <param name="value">The value.</param>
    private static void SetService(RibbonTextBox box, string setter, object value) =>
        _ = typeof(RibbonControlService).GetMethod(setter, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [box, value]);

    /// <summary>Sets whether the mouse is over the text box, the way the input system does.</summary>
    /// <param name="box">The text box.</param>
    /// <param name="value">Whether the mouse is over the text box.</param>
    private static void SetMouseOver(RibbonTextBox box, bool value) =>
        _ = typeof(UIElement).GetMethod(nameof(SetMouseOver), BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(box, [value]);

    /// <summary>Sets whether the text box has the keyboard focus, the way the input system does.</summary>
    /// <param name="box">The text box.</param>
    /// <param name="value">Whether the text box has the keyboard focus.</param>
    private static void SetKeyboardFocused(RibbonTextBox box, bool value) =>
        box.SetValue((DependencyPropertyKey)typeof(UIElement).GetField("IsKeyboardFocusedPropertyKey", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!, value);

    /// <summary>A command that counts how often it ran, and can be told whether it can run.</summary>
    private sealed class CountingCommand : ICommand
    {
        /// <summary>The value of <see cref="Allowed"/>.</summary>
        private bool _allowed = true;

        /// <inheritdoc/>
        public event EventHandler? CanExecuteChanged;

        /// <summary>Gets or sets how often the command ran.</summary>
        public int Executions { get; set; }

        /// <summary>Gets the parameter of the last execution.</summary>
        public object? LastParameter { get; private set; }

        /// <summary>Gets or sets the parameter the command can run with; null for any.</summary>
        public object? AllowedParameter { get; set; }

        /// <summary>Gets or sets a value indicating whether the command can run, and tells the sources of the command when it changes.</summary>
        public bool Allowed
        {
            get => _allowed;
            set
            {
                _allowed = value;
                CanExecuteChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <inheritdoc/>
        public bool CanExecute(object? parameter) => _allowed && (AllowedParameter is null || Equals(AllowedParameter, parameter));

        /// <inheritdoc/>
        public void Execute(object? parameter)
        {
            Executions++;
            LastParameter = parameter;
        }
    }
}
