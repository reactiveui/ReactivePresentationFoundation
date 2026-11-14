// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the button, which WPF reads from its theme dictionary.</content>
public partial class RibbonButton
{
    /// <summary>The name of the border that draws the background and the border of the button.</summary>
    private const string OuterBorderName = "OuterBorder";

    /// <summary>The name of the border with the inner highlight.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The name of the panel that stacks the image and the label.</summary>
    private const string StackPanelName = "StackPanel";

    /// <summary>The name of the grid around the label.</summary>
    private const string GridName = "Grid";

    /// <summary>The name of the label.</summary>
    private const string TwoLineTextName = "TwoLineText";

    /// <summary>The side of the large image.</summary>
    private const double LargeImageSize = 32;

    /// <summary>The side of the small image.</summary>
    private const double SmallImageSize = 16;

    /// <summary>The smallest width of a button with a large image.</summary>
    private const double LargeMinWidth = 44;

    /// <summary>The height of a button with a large image.</summary>
    private const double LargeHeight = 66;

    /// <summary>The height of a button with a small image.</summary>
    private const double SmallHeight = 22;

    /// <summary>The smallest height of the label of a button with a large image, which has room for two lines.</summary>
    private const double LargeLabelMinHeight = 26;

    /// <summary>The height of a line of the label.</summary>
    private const double LabelLineHeight = 13;

    /// <summary>The opacity of the image of a disabled button.</summary>
    private const double DisabledImageOpacity = 0.5;

    /// <summary>The radius of the corners of the button.</summary>
    private const double Corner = 2;

    /// <summary>The margin of the large image.</summary>
    private static readonly Thickness LargeImageMargin = new(1, 1, 1, 2);

    /// <summary>The margin of the small image.</summary>
    private static readonly Thickness SmallImageMargin = new(1, 0, 1, 0);

    /// <summary>The margin of the label below a large image.</summary>
    private static readonly Thickness LargeLabelMargin = new(1, 1, 1, 0);

    /// <summary>The border of a button in a control group: only the line that separates it from the next button.</summary>
    private static readonly Thickness GroupedBorderThickness = new(0, 0, 1, 0);

    /// <summary>The highlight inside the border while the mouse is over the button or it has the focus.</summary>
    private static readonly Brush InnerHighlight = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF));

    /// <summary>The foreground of a disabled button.</summary>
    private static readonly Brush DisabledForeground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));

    /// <summary>Creates the default style: a transparent button that takes the brushes of its states from its ribbon.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonButton));
        style.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(CornerRadiusProperty, new CornerRadius(Corner)));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(MouseOverBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBorderBrushProperty)));
        style.Setters.Add(new Setter(MouseOverBackgroundProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBackgroundProperty)));
        style.Setters.Add(new Setter(PressedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.PressedBorderBrushProperty)));
        style.Setters.Add(new Setter(PressedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.PressedBackgroundProperty)));
        style.Setters.Add(new Setter(FocusedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.FocusedBorderBrushProperty)));
        style.Setters.Add(new Setter(FocusedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.FocusedBackgroundProperty)));
        TemplateTree.AddToolTipTiming(style);
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        style.Setters.Add(new Setter(
            QuickAccessToolBarControlSizeDefinitionProperty,
            RibbonControlSizeDefinition.GetFrozenControlSizeDefinition(RibbonImageSize.Small, false)));
        style.Resources.Add(TemplateTree.LargeImageMarginKey, LargeImageMargin);
        return style;
    }

    /// <summary>Creates the default template with the triggers for the size, the state and the high contrast colors of the button.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonButton)) { Factory = CreateTemplateTree };
        AddSizeTriggers(template.Triggers);
        AddStateTriggers(template.Triggers);
        AddHighContrastTriggers(template.Triggers);
        return template;
    }

    /// <summary>Adds the triggers that arrange the image and the label for the size the ribbon gives the button.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddSizeTriggers(TriggerCollection triggers)
    {
        var imageSize = TemplateTree.SelfBinding(ControlSizeDefinitionProperty, RibbonControlSizeDefinition.ImageSizeProperty);
        triggers.Add(TemplateTree.CreateDataTrigger(
            imageSize,
            RibbonImageSize.Large,
            new Setter(MinWidthProperty, LargeMinWidth),
            new Setter(HeightProperty, LargeHeight),
            new Setter(MinHeightProperty, LargeLabelMinHeight, GridName),
            new Setter(RibbonTwoLineText.HasTwoLinesProperty, true, TwoLineTextName)));
        triggers.Add(TemplateTree.CreateDataTrigger(
            imageSize,
            RibbonImageSize.Small,
            new Setter(HeightProperty, SmallHeight),
            new Setter(MarginProperty, SmallImageMargin, ImageTemplatePart),
            new Setter(Image.SourceProperty, TemplateTree.TemplatedParentBinding(SmallImageSourceProperty), ImageTemplatePart),
            new Setter(WidthProperty, SmallImageSize, ImageTemplatePart),
            new Setter(HeightProperty, SmallImageSize, ImageTemplatePart),
            new Setter(HorizontalAlignmentProperty, HorizontalAlignment.Left, TwoLineTextName),
            new Setter(MarginProperty, new Thickness(1), TwoLineTextName),
            new Setter(StackPanel.OrientationProperty, Orientation.Horizontal, StackPanelName)));

        // In the quick access toolbar the toolbar decides how high a small button is.
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(imageSize, RibbonImageSize.Small), (TemplateTree.SelfBinding(IsInQuickAccessToolBarProperty), true)],
            new Setter(HeightProperty, double.NaN)));
        triggers.Add(TemplateTree.CreateDataTrigger(
            TemplateTree.SelfBinding(ControlSizeDefinitionProperty, RibbonControlSizeDefinition.IsLabelVisibleProperty),
            false,
            new Setter(VisibilityProperty, Visibility.Collapsed, TwoLineTextName)));
        triggers.Add(TemplateTree.CreateDataTrigger(imageSize, RibbonImageSize.Collapsed, new Setter(VisibilityProperty, Visibility.Collapsed, ImageTemplatePart)));
    }

    /// <summary>Adds the triggers that show the mouse, the focus, a press, a control group and the disabled state.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddStateTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateTrigger(
            IsMouseOverProperty,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(MouseOverBackgroundProperty), OuterBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty), OuterBorderName),
            new Setter(Border.BorderBrushProperty, InnerHighlight, InnerBorderName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsKeyboardFocusedProperty,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(FocusedBackgroundProperty), OuterBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(FocusedBorderBrushProperty), OuterBorderName),
            new Setter(Border.BorderBrushProperty, InnerHighlight, InnerBorderName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsPressedProperty,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(PressedBackgroundProperty), OuterBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(PressedBorderBrushProperty), OuterBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, InnerBorderName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsInControlGroupProperty,
            true,
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, BorderBrushProperty), OuterBorderName),
            new Setter(Border.BorderThicknessProperty, GroupedBorderThickness, OuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), OuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), InnerBorderName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsEnabledProperty,
            false,
            new Setter(OpacityProperty, DisabledImageOpacity, ImageTemplatePart),
            new Setter(TextElement.ForegroundProperty, DisabledForeground, OuterBorderName)));
    }

    /// <summary>Adds the triggers that replace the brushes of the application with the system colors under high contrast.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddHighContrastTriggers(TriggerCollection triggers)
    {
        var highContrast = SystemParametersProxy.CreateHighContrastBinding();
        var parentMouseOver = TemplateTree.TemplatedParentBinding(IsMouseOverProperty);
        var disabled = (TemplateTree.SelfBinding(IsEnabledProperty), (object)false);
        triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), OuterBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, OuterBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, OuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), OuterBorderName)));

        // A button inside the template of another control, such as a split button, follows the mouse over that control.
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(parentMouseOver, true), (highContrast, true)],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightBrushKey), OuterBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(parentMouseOver, true), disabled, (highContrast, true)],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), OuterBorderName)));
        var parentDropDownOpen = TemplateTree.TemplatedParentBinding(RibbonMenuButton.IsDropDownOpenProperty);
        parentDropDownOpen.FallbackValue = false;
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(parentDropDownOpen, true), disabled, (highContrast, true)],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightBrushKey), OuterBorderName)));
        triggers.Add(CreateHighlightTrigger(IsMouseOverProperty, highContrast));
        triggers.Add(CreateHighlightTrigger(IsKeyboardFocusedProperty, highContrast));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsPressedProperty), true), (highContrast, true)],
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), OuterBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), OuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), OuterBorderName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), OuterBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsInControlGroupProperty), true), (highContrast, true)],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), OuterBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [disabled, (highContrast, true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), OuterBorderName)));
    }

    /// <summary>Creates the trigger that highlights the button under high contrast while a state property is on.</summary>
    /// <param name="state">The state property of the button.</param>
    /// <param name="highContrast">The binding to the high contrast setting.</param>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateHighlightTrigger(DependencyProperty state, Data.Binding highContrast) =>
        TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(state), true), (highContrast, true)],
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), OuterBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightBrushKey), OuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), OuterBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, InnerBorderName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), OuterBorderName));

    /// <summary>Builds the tree of the default template: the image above, or beside, the label inside two borders.</summary>
    /// <param name="owner">The button.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateTemplateTree(Control owner)
    {
        var outerBorder = new Border { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(outerBorder);
        _ = TemplateTree.Named(names, OuterBorderName, outerBorder);
        TemplateTree.Bind(outerBorder, Border.CornerRadiusProperty, owner, CornerRadiusProperty);
        TemplateTree.Bind(outerBorder, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(outerBorder, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(outerBorder, Border.BorderThicknessProperty, owner, BorderThicknessProperty);

        var innerBorder = TemplateTree.Named(names, InnerBorderName, new Border());
        innerBorder.SetTemplateValue(Border.BorderBrushProperty, Brushes.Transparent);
        TemplateTree.Bind(innerBorder, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        TemplateTree.Bind(innerBorder, Border.PaddingProperty, owner, PaddingProperty);
        TemplateTree.Bind(innerBorder, Border.CornerRadiusProperty, owner, CornerRadiusProperty);
        outerBorder.Child = innerBorder;

        var panel = TemplateTree.Named(names, StackPanelName, new StackPanel());
        _ = panel.Children.Add(CreateImage(owner, names));
        _ = panel.Children.Add(CreateLabel(owner, names));
        innerBorder.Child = panel;
        return outerBorder;
    }

    /// <summary>Builds the image of the template, which starts as the large image.</summary>
    /// <param name="owner">The button.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The image.</returns>
    private static Image CreateImage(Control owner, NameScope names)
    {
        var image = TemplateTree.Named(names, ImageTemplatePart, new Image { VerticalAlignment = VerticalAlignment.Center });
        image.SetTemplateValue(WidthProperty, LargeImageSize);
        image.SetTemplateValue(HeightProperty, LargeImageSize);
        image.SetTemplateResourceReference(MarginProperty, TemplateTree.LargeImageMarginKey);
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
        TemplateTree.Bind(image, Image.SourceProperty, owner, LargeImageSourceProperty);
        TemplateTree.Bind(image, HorizontalAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        return image;
    }

    /// <summary>Builds the label of the template inside the grid that reserves the height of two lines for a large button.</summary>
    /// <param name="owner">The button.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The grid with the label.</returns>
    private static Grid CreateLabel(Control owner, NameScope names)
    {
        var grid = TemplateTree.Named(names, GridName, new Grid { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center });
        var label = TemplateTree.Named(names, TwoLineTextName, new RibbonTwoLineText
        {
            TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            LineHeight = LabelLineHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
        });
        label.SetTemplateValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        label.SetTemplateValue(MarginProperty, LargeLabelMargin);
        TemplateTree.Bind(label, RibbonTwoLineText.TextProperty, owner, LabelProperty);
        _ = grid.Children.Add(label);
        return grid;
    }
}
