// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the button of the ribbon.</summary>
public sealed class RibbonButtonTests
{
    /// <summary>The label of the button.</summary>
    private const string Label = "Paste";

    /// <summary>The key tip of the button.</summary>
    private const string KeyTip = "V";

    /// <summary>The title of the tooltip.</summary>
    private const string ToolTipTitle = "Paste (Ctrl+V)";

    /// <summary>The description in the tooltip.</summary>
    private const string ToolTipDescription = "Paste the contents of the clipboard.";

    /// <summary>The name of the template part that shows the image.</summary>
    private const string ImagePart = "PART_Image";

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
        var button = new RibbonButton { Label = Label, KeyTip = KeyTip };

        await Assert.That(RibbonButton.LabelProperty).IsSameReferenceAs(RibbonControlService.LabelProperty);
        await Assert.That(RibbonButton.LargeImageSourceProperty).IsSameReferenceAs(RibbonControlService.LargeImageSourceProperty);
        await Assert.That(RibbonButton.ControlSizeDefinitionProperty).IsSameReferenceAs(RibbonControlService.ControlSizeDefinitionProperty);
        await Assert.That(RibbonButton.KeyTipProperty).IsSameReferenceAs(KeyTipService.KeyTipProperty);
        await Assert.That(RibbonControlService.GetLabel(button)).IsEqualTo(Label);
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
        var ribbon = new System.Windows.Controls.Ribbon.Ribbon { MouseOverBackground = Brushes.Orange, PressedBorderBrush = Brushes.Brown };
        var button = Create(new());
        var toolBarSize = button.QuickAccessToolBarControlSizeDefinition;

        SetService(button, "SetRibbon", ribbon);

        await Assert.That(button.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(button.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(button.BorderThickness.Left).IsEqualTo(1);
        await Assert.That(button.CornerRadius.TopLeft).IsEqualTo(Corner);
        await Assert.That(button.FocusVisualStyle).IsNull();
        await Assert.That(button.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Center);
        await Assert.That(toolBarSize.ImageSize).IsEqualTo(RibbonImageSize.Small);
        await Assert.That(toolBarSize.IsLabelVisible).IsFalse();
        await Assert.That(button.MouseOverBackground).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(button.PressedBorderBrush).IsSameReferenceAs(Brushes.Brown);
    }

    /// <summary>Verifies a button with a large image shows it above a label of two lines.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LargeButtonShowsTheImageAboveTheLabel()
    {
        var large = new DrawingImage();
        var button = Create(new() { Label = Label, LargeImageSource = large, ControlSizeDefinition = new() { ImageSize = RibbonImageSize.Large } });
        var image = Find<Image>(button, ImagePart);
        var label = Find<RibbonTwoLineText>(button, "TwoLineText");
        var panel = Find<StackPanel>(button, nameof(StackPanel));

        await Assert.That((button.Height, button.MinWidth)).IsEqualTo((LargeHeight, LargeMinWidth));
        await Assert.That((image.Width, image.Height)).IsEqualTo((LargeImageSize, LargeImageSize));
        await Assert.That(image.Source).IsSameReferenceAs(large);
        await Assert.That(image.Margin.Bottom).IsEqualTo(Corner);
        await Assert.That(label.Text).IsEqualTo(Label);
        await Assert.That(RibbonTwoLineText.GetHasTwoLines(label)).IsTrue();
        await Assert.That(panel.Orientation).IsEqualTo(Orientation.Vertical);
    }

    /// <summary>Verifies a button with a small image shows it beside its label, hides the label or the image when the size says so, and gives up its height in the quick access toolbar.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SmallButtonShowsTheImageBesideTheLabel()
    {
        var small = new DrawingImage();
        var size = new RibbonControlSizeDefinition { ImageSize = RibbonImageSize.Small };
        var button = Create(new() { Label = Label, LargeImageSource = new DrawingImage(), SmallImageSource = small, ControlSizeDefinition = size });
        var image = Find<Image>(button, ImagePart);
        var label = Find<RibbonTwoLineText>(button, "TwoLineText");
        var panel = Find<StackPanel>(button, nameof(StackPanel));
        var arranged = (button.Height, image.Width, image.Source, panel.Orientation, label.HorizontalAlignment, label.Visibility);

        size.IsLabelVisible = false;
        var withoutLabel = label.Visibility;
        size.ImageSize = RibbonImageSize.Collapsed;
        var withoutImage = image.Visibility;
        size.ImageSize = RibbonImageSize.Small;
        SetService(button, "SetIsInQuickAccessToolBar", true);

        await Assert.That(arranged.Height).IsEqualTo(SmallHeight);
        await Assert.That(arranged.Width).IsEqualTo(SmallImageSize);
        await Assert.That(arranged.Source).IsSameReferenceAs(small);
        await Assert.That(arranged.Orientation).IsEqualTo(Orientation.Horizontal);
        await Assert.That(arranged.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(arranged.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(withoutLabel).IsEqualTo(Visibility.Collapsed);
        await Assert.That(withoutImage).IsEqualTo(Visibility.Collapsed);
        await Assert.That(double.IsNaN(button.Height)).IsTrue();
    }

    /// <summary>Verifies a disabled button dims its image and its text, and a button in a control group draws only the line to the next button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisabledAndGroupedButtonsChangeTheirLook()
    {
        var ribbon = new System.Windows.Controls.Ribbon.Ribbon { BorderBrush = Brushes.Blue };
        var button = Create(new() { Label = Label, BorderBrush = Brushes.Red });
        SetService(button, "SetRibbon", ribbon);
        var outer = Find<Border>(button, "OuterBorder");
        var image = Find<Image>(button, ImagePart);
        var normal = (outer.BorderBrush, outer.BorderThickness.Left, outer.CornerRadius.TopLeft, image.Opacity);

        button.IsEnabled = false;
        var disabled = (image.Opacity, TextElement.GetForeground(outer));
        button.IsEnabled = true;
        SetService(button, "SetIsInControlGroup", true);

        await Assert.That(normal).IsEqualTo((Brushes.Red, 1.0, Corner, 1.0));
        await Assert.That(disabled.Opacity).IsEqualTo(DisabledImageOpacity);
        await Assert.That(((SolidColorBrush)disabled.Item2).Color).IsEqualTo(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));
        await Assert.That(outer.BorderBrush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That((outer.BorderThickness.Left, outer.BorderThickness.Right)).IsEqualTo((0.0, 1.0));
        await Assert.That(outer.CornerRadius.TopLeft).IsEqualTo(0);
    }

    /// <summary>Verifies the tooltip properties build a ribbon tooltip, which a tooltip of its own replaces and an emptied title removes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToolTipPropertiesBuildARibbonToolTip()
    {
        var button = new RibbonButton();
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

    /// <summary>Verifies a click, and the key tip of the button being typed, raise the click and ask the popups the button is in to close.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ClickAndKeyTipDismissPopups()
    {
        var button = new RibbonButton { KeyTip = KeyTip };
        var clicks = 0;
        var dismissals = 0;
        button.Click += (_, _) => clicks++;
        RibbonControlService.AddDismissPopupHandler(button, (_, _) => dismissals++);

        ((IInvokeProvider)UIElementAutomationPeer.CreatePeerForElement(button)!.GetPattern(PatternInterface.Invoke)!).Invoke();
        var afterInvoke = (clicks, dismissals);
        var accessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent };
        button.RaiseEvent(accessed);

        await Assert.That(afterInvoke).IsEqualTo((1, 1));
        await Assert.That((clicks, dismissals)).IsEqualTo((Twice, Twice));
        await Assert.That(accessed.Handled).IsTrue();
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

    /// <summary>Verifies the automation peer takes its name from the label, its access key from the key tip and its help text from the tooltip.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerDescribesTheButton()
    {
        var button = new RibbonButton { Label = Label, KeyTip = KeyTip, ToolTipTitle = ToolTipTitle, ToolTipDescription = ToolTipDescription };
        var peer = UIElementAutomationPeer.CreatePeerForElement(button)!;

        await Assert.That(peer).IsTypeOf<RibbonButtonAutomationPeer>();
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonButton));
        await Assert.That(peer.GetName()).IsEqualTo(Label);
        await Assert.That(peer.GetAccessKey()).IsEqualTo(KeyTip);
        await Assert.That(peer.GetHelpText()).IsEqualTo(ToolTipDescription);
    }

    /// <summary>Raises the event that asks a button where its key tip goes.</summary>
    /// <param name="button">The button.</param>
    /// <returns>The event data with the placement the button chose.</returns>
    private static ActivatingKeyTipEventArgs Activate(RibbonButton button)
    {
        var args = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent };
        button.RaiseEvent(args);
        return args;
    }

    /// <summary>Activates the default style of a button and applies its template.</summary>
    /// <param name="button">The button to prepare.</param>
    /// <returns>The same button, with its template applied.</returns>
    private static RibbonButton Create(RibbonButton button)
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
    private static T Find<T>(RibbonButton button, string name)
        where T : FrameworkElement => (T)button.Template!.FindName(name, button)!;

    /// <summary>Sets a property of the ribbon control service that only the ribbon sets, the way the ribbon does.</summary>
    /// <param name="button">The button.</param>
    /// <param name="setter">The name of the internal setter.</param>
    /// <param name="value">The value.</param>
    private static void SetService(RibbonButton button, string setter, object value) =>
        _ = typeof(RibbonControlService).GetMethod(setter, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [button, value]);
}
