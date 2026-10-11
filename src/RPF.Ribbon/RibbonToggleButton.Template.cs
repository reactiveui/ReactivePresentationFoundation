// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the toggle button, which WPF reads from its theme dictionary.</content>
public partial class RibbonToggleButton
{
    /// <summary>The name of the grid that holds the borders and the foreground of the button.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the border that draws the background and the border of the button.</summary>
    private const string OuterBorderName = "OuterBorder";

    /// <summary>The name of the border that lies over the background of the button.</summary>
    private const string MiddleBorderName = "MiddleBorder";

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
        var style = new Style(typeof(RibbonToggleButton));
        style.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(CornerRadiusProperty, new CornerRadius(Corner)));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(MouseOverBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBorderBrushProperty)));
        style.Setters.Add(new Setter(MouseOverBackgroundProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBackgroundProperty)));
        style.Setters.Add(new Setter(PressedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.PressedBorderBrushProperty)));
        style.Setters.Add(new Setter(PressedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.PressedBackgroundProperty)));
        style.Setters.Add(new Setter(CheckedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.CheckedBorderBrushProperty)));
        style.Setters.Add(new Setter(CheckedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.CheckedBackgroundProperty)));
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
        var template = new ControlTemplate(typeof(RibbonToggleButton)) { Factory = CreateTemplateTree };
        AddSizeTriggers(template.Triggers);
        AddStateTriggers(template.Triggers);
        AddCheckedHighlightTriggers(template.Triggers);
        template.Triggers.Add(TemplateTree.CreateTrigger(
            IsInControlGroupProperty,
            true,
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, BorderBrushProperty), OuterBorderName),
            new Setter(Border.BorderThicknessProperty, GroupedBorderThickness, OuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), OuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), InnerBorderName)));
        AddHighContrastTriggers(template.Triggers);
        AddHighContrastStateTriggers(template.Triggers);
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
            new Setter(RibbonTwoLineText.TextProperty, null, TwoLineTextName),
            new Setter(MarginProperty, default(Thickness), TwoLineTextName)));
        triggers.Add(TemplateTree.CreateDataTrigger(imageSize, RibbonImageSize.Collapsed, new Setter(VisibilityProperty, Visibility.Collapsed, ImageTemplatePart)));
    }

    /// <summary>Adds the triggers that show the mouse, the focus, the disabled state, the checked state and a press.</summary>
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
            IsEnabledProperty,
            false,
            new Setter(OpacityProperty, DisabledImageOpacity, ImageTemplatePart),
            new Setter(TextElement.ForegroundProperty, DisabledForeground, MainGridName),
            new Setter(RibbonTwoLineText.PathFillProperty, DisabledForeground, TwoLineTextName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsCheckedProperty,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(CheckedBackgroundProperty), OuterBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(CheckedBorderBrushProperty), OuterBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.CheckedInnerHighlight, InnerBorderName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsPressedProperty,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(PressedBackgroundProperty), OuterBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(PressedBorderBrushProperty), OuterBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, InnerBorderName)));
    }

    /// <summary>Adds the triggers that light a checked button while the mouse is over it or it has the focus, or a pressed button that has the focus.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddCheckedHighlightTriggers(TriggerCollection triggers)
    {
        var highlight = new Setter(Border.BackgroundProperty, TemplateTree.CheckedMiddleHighlight, MiddleBorderName);
        triggers.Add(TemplateTree.CreateMultiTrigger([(IsCheckedProperty, true), (IsMouseOverProperty, true)], highlight));
        triggers.Add(TemplateTree.CreateMultiTrigger([(IsCheckedProperty, true), (IsKeyboardFocusedProperty, true)], highlight));
        triggers.Add(TemplateTree.CreateMultiTrigger([(IsPressedProperty, true), (IsKeyboardFocusedProperty, true)], highlight));
    }

    /// <summary>Adds the triggers that replace the brushes of the application with the system colors under high contrast.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddHighContrastTriggers(TriggerCollection triggers)
    {
        var highContrast = SystemParametersProxy.CreateHighContrastBinding();
        var parentMouseOver = TemplateTree.TemplatedParentBinding(IsMouseOverProperty);
        triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), MainGridName),
            new Setter(RibbonTwoLineText.PathFillProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), TwoLineTextName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), OuterBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, OuterBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, OuterBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsCheckedProperty), true), (highContrast, true)],
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), OuterBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), OuterBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, InnerBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, MiddleBorderName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), MainGridName),
            new Setter(RibbonTwoLineText.PathFillProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), TwoLineTextName)));

        // A button inside the template of another control, such as a split button, follows the mouse over that control.
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(parentMouseOver, true), (highContrast, true)],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightBrushKey), OuterBorderName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), MainGridName),
            new Setter(RibbonTwoLineText.PathFillProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), TwoLineTextName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(parentMouseOver, true), (TemplateTree.SelfBinding(IsEnabledProperty), false), (highContrast, true)],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), OuterBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(parentMouseOver, true), (TemplateTree.SelfBinding(IsCheckedProperty), true), (highContrast, true)],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), OuterBorderName)));
        var parentChecked = TemplateTree.TemplatedParentBinding(IsCheckedProperty);
        parentChecked.FallbackValue = false;
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(parentChecked, true), (parentMouseOver, false), (highContrast, true)],
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, OuterBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), OuterBorderName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), MainGridName),
            new Setter(RibbonTwoLineText.PathFillProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), TwoLineTextName)));
    }

    /// <summary>Adds the triggers that show the mouse, the focus, a press, a control group and the disabled state under high contrast.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddHighContrastStateTriggers(TriggerCollection triggers)
    {
        var highContrast = SystemParametersProxy.CreateHighContrastBinding();
        triggers.Add(CreateHighlightTrigger(IsMouseOverProperty, highContrast));
        triggers.Add(CreateHighlightTrigger(IsKeyboardFocusedProperty, highContrast));
        triggers.Add(CreateCheckedBorderTrigger(IsMouseOverProperty, highContrast));
        triggers.Add(CreateCheckedBorderTrigger(IsKeyboardFocusedProperty, highContrast));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsPressedProperty), true), (highContrast, true)],
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), OuterBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), OuterBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, MiddleBorderName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), MainGridName),
            new Setter(RibbonTwoLineText.PathFillProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), TwoLineTextName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsInControlGroupProperty), true), (highContrast, true)],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), OuterBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsEnabledProperty), false), (highContrast, true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), MainGridName),
            new Setter(RibbonTwoLineText.PathFillProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TwoLineTextName)));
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
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, InnerBorderName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), MainGridName),
            new Setter(RibbonTwoLineText.PathFillProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), TwoLineTextName));

    /// <summary>Creates the trigger that draws the border of a checked button in the highlight color under high contrast while a state property is on.</summary>
    /// <param name="state">The state property of the button.</param>
    /// <param name="highContrast">The binding to the high contrast setting.</param>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateCheckedBorderTrigger(DependencyProperty state, Data.Binding highContrast) =>
        TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(state), true), (TemplateTree.SelfBinding(IsCheckedProperty), true), (highContrast, true)],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), OuterBorderName));

    /// <summary>Builds the tree of the default template: the image above, or beside, the label inside three borders.</summary>
    /// <param name="owner">The button.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner)
    {
        var mainGrid = new Grid { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(mainGrid);
        _ = TemplateTree.Named(names, MainGridName, mainGrid);

        var outerBorder = TemplateTree.Named(names, OuterBorderName, new Border());
        TemplateTree.Bind(outerBorder, Border.CornerRadiusProperty, owner, CornerRadiusProperty);
        TemplateTree.Bind(outerBorder, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(outerBorder, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(outerBorder, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        _ = mainGrid.Children.Add(outerBorder);

        var middleBorder = TemplateTree.Named(names, MiddleBorderName, new Border { BorderBrush = Brushes.Transparent });
        middleBorder.SetTemplateValue(Border.BackgroundProperty, Brushes.Transparent);
        TemplateTree.Bind(middleBorder, Border.CornerRadiusProperty, owner, CornerRadiusProperty);
        TemplateTree.Bind(middleBorder, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        _ = mainGrid.Children.Add(middleBorder);

        var innerBorder = TemplateTree.Named(names, InnerBorderName, new Border { Background = Brushes.Transparent });
        innerBorder.SetTemplateValue(Border.BorderBrushProperty, Brushes.Transparent);
        TemplateTree.Bind(innerBorder, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        TemplateTree.Bind(innerBorder, Border.PaddingProperty, owner, PaddingProperty);
        TemplateTree.Bind(innerBorder, Border.CornerRadiusProperty, owner, CornerRadiusProperty);
        middleBorder.Child = innerBorder;

        var panel = TemplateTree.Named(names, StackPanelName, new StackPanel());
        TemplateTree.Bind(panel, HorizontalAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        TemplateTree.Bind(panel, VerticalAlignmentProperty, owner, VerticalContentAlignmentProperty);
        _ = panel.Children.Add(CreateImage(owner, names));
        _ = panel.Children.Add(CreateLabel(owner, names));
        innerBorder.Child = panel;
        return mainGrid;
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
        TemplateTree.Bind(label, RibbonTwoLineText.HasTwoLinesProperty, owner, RibbonTwoLineText.HasTwoLinesProperty);
        TemplateTree.Bind(label, RibbonTwoLineText.PathDataProperty, owner, RibbonTwoLineText.PathDataProperty);
        TemplateTree.Bind(label, RibbonTwoLineText.PathFillProperty, owner, ForegroundProperty);
        _ = grid.Children.Add(label);
        return grid;
    }
}
