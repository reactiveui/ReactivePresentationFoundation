// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the styles of the toggle button of a collapsed group: the large one, and the small one of the quick access toolbar.</content>
public partial class RibbonGroup
{
    /// <summary>The name of the grid that holds the borders and the foreground of the large button.</summary>
    private const string ButtonGridName = "MainGrid";

    /// <summary>The name of the border inside the large button.</summary>
    private const string ButtonInnerBorderName = "ButtonInnerBorder";

    /// <summary>The name of the border that draws the background and the border of the large button.</summary>
    private const string ButtonOuterBorderName = "ButtonOuterBorder";

    /// <summary>The name of the highlight of the large button.</summary>
    private const string ButtonHotBackgroundName = "PART_HotBackground";

    /// <summary>The name of the border around the image of the large button.</summary>
    private const string ImageOuterBorderName = "ImageOuterBorder";

    /// <summary>The name of the border that frames the image of the large button.</summary>
    private const string ImageMiddleBorderName = "ImageMiddleBorder";

    /// <summary>The name of the border inside the frame of the image.</summary>
    private const string ImageInnerBorderName = "ImageInnerBorder";

    /// <summary>The name of the image of the buttons.</summary>
    private const string GroupImageName = "GroupImage";

    /// <summary>The name of the border around the label of the large button.</summary>
    private const string LabelBorderName = "LabelBorder";

    /// <summary>The name of the border that draws the background and the border of the small button.</summary>
    private const string SmallOuterBorderName = "OuterBorder";

    /// <summary>The name of the highlight of the small button.</summary>
    private const string SmallInnerBorderName = "InnerBorder";

    /// <summary>The number of rows the label of the large button spans.</summary>
    private const int LabelRowSpan = 2;

    /// <summary>The side of the large image.</summary>
    private const double LargeImageSize = 32;

    /// <summary>The side of the small image.</summary>
    private const double SmallImageSize = 16;

    /// <summary>The radius of the corners of the frame of the image and of the small button.</summary>
    private const double ImageCorner = 3;

    /// <summary>The opacity of the image of a disabled button.</summary>
    private const double DisabledImageOpacity = 0.5;

    /// <summary>The height of a line of the label.</summary>
    private const double LabelLineHeight = 13;

    /// <summary>The margin of the label of the large button.</summary>
    private static readonly Thickness LabelMargin = new(2, 4, 2, 0);

    /// <summary>The margin of the frame of the large image.</summary>
    private static readonly Thickness ImageFrameMargin = new(3);

    /// <summary>The margin of the content of the large button.</summary>
    private static readonly Thickness ContentMargin = new(2);

    /// <summary>The margin of the image of the small button.</summary>
    private static readonly Thickness SmallImageMargin = new(3, 2, 3, 2);

    /// <summary>The background of the frame of a small image in the large button.</summary>
    private static readonly Brush ImageFrameBackground = Frozen(new LinearGradientBrush { StartPoint = default, EndPoint = new(0, 1) }, (0x88FFFFFF, 0), (0x88DBE7F4, 1));

    /// <summary>The background of the label of the large button.</summary>
    private static readonly Brush LabelBackground =
        Frozen(new RadialGradientBrush { GradientOrigin = new(0.5, 1), Center = new(0.5, 0.5), RadiusX = 1, RadiusY = 0.5 }, (0x30FFFFFF, 0), (0x08808080, 1));

    /// <summary>The background of the label of the large button while it is checked.</summary>
    private static readonly Brush CheckedLabelBackground =
        Frozen(new RadialGradientBrush { GradientOrigin = new(0.5, 0.95), Center = new(0.5, 1), RadiusX = 0.9, RadiusY = 0.5 }, (0xAAFFFFFF, 0), (0x40BBBBBB, 1));

    /// <summary>The background of the small button while the mouse is over it.</summary>
    private static readonly Brush SmallMouseOverBackground =
        Frozen(new LinearGradientBrush { StartPoint = default, EndPoint = new(1, 1) }, (0x80FFFFFF, 0), (0x60FFFFFF, 0.5), (0x40808080, 1));

    /// <summary>The background of the small button while it is checked.</summary>
    private static readonly Brush SmallCheckedBackground =
        Frozen(new LinearGradientBrush { StartPoint = default, EndPoint = new(1, 1) }, (0x80808080, 0), (0x80FFFFFF, 1));

    /// <summary>The arrow that the label of the button draws when it has two lines.</summary>
    private static readonly Geometry TwoLineTextArrow = CreateArrow();

    /// <summary>The key of the style of the button of a collapsed group, among the resources of the style of the group.</summary>
    private static readonly ComponentResourceKey CollapsedToggleButtonStyleKey = new(typeof(RibbonGroup), "CollapsedToggleButtonStyle");

    /// <summary>The key of the style of the button of a collapsed group in the quick access toolbar, among the resources of the style of the group.</summary>
    private static readonly ComponentResourceKey QuickAccessToolBarToggleButtonStyleKey = new(typeof(RibbonGroup), "QuickAccessToolBarToggleButtonStyle");

    /// <summary>Creates a frozen solid brush from an argb value.</summary>
    /// <param name="argb">The color value.</param>
    /// <returns>The brush.</returns>
    private static SolidColorBrush Solid(uint argb) =>
        TemplateTree.CreateFrozenBrush(Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb));

    /// <summary>Creates a frozen gradient brush.</summary>
    /// <param name="brush">The brush without stops.</param>
    /// <param name="stops">The stops: an argb value and an offset.</param>
    /// <returns>The brush.</returns>
    private static GradientBrush Frozen(GradientBrush brush, params (uint Argb, double Offset)[] stops)
    {
        foreach (var (argb, offset) in stops)
        {
            brush.GradientStops.Add(new(Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb), offset));
        }

        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a binding to a property of the group the button is in.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding GroupBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(RibbonGroup), 1), Path = new(property) };

    /// <summary>Creates the style of the button of a collapsed group: a large image above a label, in a bordered button.</summary>
    /// <returns>The style.</returns>
    private static Style CreateCollapsedToggleButtonStyle()
    {
        var style = new Style(typeof(RibbonToggleButton));
        style.Setters.Add(new Setter(FocusableProperty, true));
        style.Setters.Add(new Setter(BorderBrushProperty, GroupBinding(BorderBrushProperty)));
        style.Setters.Add(new Setter(RibbonToggleButton.MouseOverBorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(RibbonToggleButton.MouseOverBackgroundProperty, Solid(0x40FFFFFF)));
        style.Setters.Add(new Setter(RibbonToggleButton.FocusedBackgroundProperty, TemplateTree.SelfBinding(RibbonToggleButton.RibbonProperty, Ribbon.FocusedBackgroundProperty)));
        style.Setters.Add(new Setter(RibbonToggleButton.FocusedBorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(RibbonToggleButton.CheckedBackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(RibbonToggleButton.CheckedBorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Press));
        style.Setters.Add(new Setter(TemplateProperty, CreateCollapsedToggleButtonTemplate()));
        return style;
    }

    /// <summary>Creates the template of the button of a collapsed group, with the triggers for its images, states and the high contrast colors.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateCollapsedToggleButtonTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonToggleButton)) { Factory = CreateCollapsedToggleButtonTree };
        template.Resources.Add(new DataTemplateKey(typeof(string)), CreateLabelTemplate());
        var triggers = template.Triggers;
        var withoutLargeImage = new Trigger { Property = RibbonToggleButton.LargeImageSourceProperty, Value = null };
        foreach (var setter in new[]
        {
            new Setter(Image.SourceProperty, TemplateTree.TemplatedParentBinding(RibbonToggleButton.SmallImageSourceProperty), GroupImageName),
            new Setter(WidthProperty, SmallImageSize, GroupImageName),
            new Setter(HeightProperty, SmallImageSize, GroupImageName),
            new Setter(Border.BorderThicknessProperty, new Thickness(1), ImageMiddleBorderName),
            new Setter(Border.BackgroundProperty, ImageFrameBackground, ImageMiddleBorderName),
            new Setter(Border.BorderThicknessProperty, new Thickness(1), ImageInnerBorderName),
            new Setter(Border.BackgroundProperty, Solid(0x50FFFFFF), ImageInnerBorderName),
        })
        {
            withoutLargeImage.Setters.Add(setter);
        }

        triggers.Add(withoutLargeImage);
        triggers.Add(TemplateTree.CreateTrigger(
            IsEnabledProperty,
            false,
            new Setter(OpacityProperty, DisabledImageOpacity, GroupImageName),
            new Setter(TextElement.ForegroundProperty, DisabledForeground, ButtonGridName)));
        AddCollapsedToggleHighContrastTriggers(triggers);
        AddCollapsedToggleStateTriggers(triggers);
        triggers.Add(CreateDisabledHighContrastToggleTrigger());
        return template;
    }

    /// <summary>Creates the trigger that shows the text of a disabled button in the gray text color in high contrast.</summary>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateDisabledHighContrastToggleTrigger() =>
        TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsEnabledProperty), false), (SystemParametersProxy.CreateHighContrastBinding(), true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), ButtonGridName));

    /// <summary>Adds the triggers of the large button for the high contrast colors.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddCollapsedToggleHighContrastTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), ButtonGridName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, ImageMiddleBorderName),
            new Setter(Border.BorderThicknessProperty, default(Thickness), ImageMiddleBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, ImageInnerBorderName),
            new Setter(Border.BorderThicknessProperty, default(Thickness), ImageInnerBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, ButtonHotBackgroundName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, LabelBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, ButtonOuterBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), ButtonOuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), ButtonOuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), ButtonInnerBorderName),
            new Setter(Border.BorderThicknessProperty, new Thickness(0, 1, 0, 0), ButtonInnerBorderName)));
        foreach (var state in new[] { IsMouseOverProperty, IsKeyboardFocusedProperty })
        {
            triggers.Add(TemplateTree.CreateMultiDataTrigger(
                [(SystemParametersProxy.CreateHighContrastBinding(), true), (TemplateTree.SelfBinding(state), true)],
                new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), ButtonInnerBorderName),
                new Setter(Border.BorderThicknessProperty, new Thickness(1), ButtonInnerBorderName),
                new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), ButtonGridName)));
        }

        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(SystemParametersProxy.CreateHighContrastBinding(), true), (TemplateTree.SelfBinding(ToggleButton.IsCheckedProperty), true)],
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), ButtonOuterBorderName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), ButtonGridName)));
    }

    /// <summary>Adds the triggers of the large button for the mouse, the focus and the checked state.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddCollapsedToggleStateTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(IsMouseOverProperty, true), (ToggleButton.IsCheckedProperty, false)],
            new Setter(OpacityProperty, 1.0, ButtonHotBackgroundName)));
        var notHighContrast = SystemParametersProxy.CreateHighContrastBinding();
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(notHighContrast, false), (TemplateTree.SelfBinding(IsKeyboardFocusedProperty), true), (TemplateTree.SelfBinding(ToggleButton.IsCheckedProperty), false)],
            new Setter(OpacityProperty, 1.0, ButtonHotBackgroundName),
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(RibbonToggleButton.FocusedBackgroundProperty), ButtonHotBackgroundName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonToggleButton.FocusedBorderBrushProperty), ButtonHotBackgroundName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(SystemParametersProxy.CreateHighContrastBinding(), false), (TemplateTree.SelfBinding(ToggleButton.IsCheckedProperty), true)],
            new Setter(OpacityProperty, 1.0, ButtonHotBackgroundName),
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(RibbonToggleButton.CheckedBackgroundProperty), ButtonHotBackgroundName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonToggleButton.CheckedBorderBrushProperty), ButtonHotBackgroundName),
            new Setter(Border.BackgroundProperty, Solid(0x20BBBBBB), ImageOuterBorderName),
            new Setter(Border.BackgroundProperty, CheckedLabelBackground, LabelBorderName)));
    }

    /// <summary>Builds the tree of the template of the large button.</summary>
    /// <param name="owner">The button.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateCollapsedToggleButtonTree(Control owner)
    {
        var mainGrid = new Grid { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(mainGrid);
        _ = TemplateTree.Named(names, ButtonGridName, mainGrid);
        var inner = TemplateTree.Named(names, ButtonInnerBorderName, new Border { Margin = new(1) });
        inner.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        inner.SetTemplateValue(Border.BorderThicknessProperty, new Thickness(1));
        inner.SetTemplateValue(Border.BorderBrushProperty, Solid(0xFFEAF1FB));
        _ = mainGrid.Children.Add(inner);
        var outer = TemplateTree.Named(names, ButtonOuterBorderName, new Border { BorderThickness = new(1) });
        outer.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        TemplateTree.Bind(outer, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(outer, Border.BackgroundProperty, owner, BackgroundProperty);
        _ = mainGrid.Children.Add(outer);
        var hot = TemplateTree.Named(names, ButtonHotBackgroundName, new Border { CornerRadius = new(Corner), BorderThickness = new(1) });
        hot.SetTemplateValue(OpacityProperty, 0.0);
        TemplateTree.Bind(hot, Border.BackgroundProperty, owner, RibbonToggleButton.MouseOverBackgroundProperty);
        TemplateTree.Bind(hot, Border.BorderBrushProperty, owner, RibbonToggleButton.MouseOverBorderBrushProperty);
        _ = mainGrid.Children.Add(hot);

        var content = new Grid { Margin = ContentMargin };
        content.RowDefinitions.Add(new() { Height = GridLength.Auto });
        content.RowDefinitions.Add(new());
        _ = content.Children.Add(CreateImageBorder(owner, names));
        _ = content.Children.Add(CreateLabelBorder(names));
        _ = mainGrid.Children.Add(content);
        return mainGrid;
    }

    /// <summary>Builds the border that frames the large image.</summary>
    /// <param name="owner">The button.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The outer border of the image.</returns>
    private static Border CreateImageBorder(Control owner, NameScope names)
    {
        var imageOuter = TemplateTree.Named(names, ImageOuterBorderName, new Border());
        var middle = TemplateTree.Named(names, ImageMiddleBorderName, new Border
        {
            Margin = ImageFrameMargin,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Center,
            BorderBrush = Solid(0xFFAEBECF),
            Width = LargeImageSize,
            Height = LargeImageSize,
            CornerRadius = new(ImageCorner),
        });
        middle.SetTemplateValue(Border.BorderThicknessProperty, default(Thickness));
        imageOuter.Child = middle;
        var grid = new Grid();
        middle.Child = grid;
        var imageInner = TemplateTree.Named(names, ImageInnerBorderName, new Border { BorderBrush = Solid(0xFFFCFCFC), CornerRadius = new(ImageCorner) });
        imageInner.SetTemplateValue(Border.BorderThicknessProperty, default(Thickness));
        _ = grid.Children.Add(imageInner);
        var image = TemplateTree.Named(names, GroupImageName, new Image { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        image.SetTemplateValue(WidthProperty, LargeImageSize);
        image.SetTemplateValue(HeightProperty, LargeImageSize);
        TemplateTree.Bind(image, Image.SourceProperty, owner, RibbonToggleButton.LargeImageSourceProperty);
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
        _ = grid.Children.Add(image);
        return imageOuter;
    }

    /// <summary>Builds the border around the label of the large button.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateLabelBorder(NameScope names)
    {
        var border = TemplateTree.Named(names, LabelBorderName, new Border());
        border.SetTemplateValue(Border.BackgroundProperty, LabelBackground);
        Grid.SetRow(border, 1);
        Grid.SetRowSpan(border, LabelRowSpan);
        var presenter = new ContentPresenter();
        RibbonTwoLineText.SetHasTwoLines(presenter, true);
        RibbonTwoLineText.SetPathData(presenter, TwoLineTextArrow);
        border.Child = presenter;
        _ = presenter.SetTemplateBinding(ContentPresenter.ContentProperty, TemplateTree.TemplatedParentBinding(ContentControl.ContentProperty));
        _ = presenter.SetTemplateBinding(ContentPresenter.ContentTemplateProperty, TemplateTree.TemplatedParentBinding(ContentControl.ContentTemplateProperty));
        _ = presenter.SetTemplateBinding(ContentPresenter.ContentTemplateSelectorProperty, TemplateTree.TemplatedParentBinding(ContentControl.ContentTemplateSelectorProperty));
        _ = presenter.SetTemplateBinding(ContentPresenter.ContentStringFormatProperty, TemplateTree.TemplatedParentBinding(ContentControl.ContentStringFormatProperty));
        return border;
    }

    /// <summary>Creates the arrow below the label of the button.</summary>
    /// <returns>The frozen geometry.</returns>
    private static Geometry CreateArrow()
    {
        var geometry = Geometry.Parse("M 0 0 L 2.5 3 L 5 0 Z");
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Creates the template that shows a string as a label of two lines.</summary>
    /// <returns>The template.</returns>
    private static DataTemplate CreateLabelTemplate() => new()
    {
        DataType = typeof(string),
        Factory = static _ =>
        {
            var text = new RibbonTwoLineText
            {
                Margin = LabelMargin,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                LineHeight = LabelLineHeight,
                LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            };
            _ = text.SetBinding(RibbonTwoLineText.TextProperty, new Binding());
            _ = text.SetBinding(RibbonTwoLineText.HasTwoLinesProperty, TemplateTree.TemplatedParentBinding(RibbonTwoLineText.HasTwoLinesProperty));
            _ = text.SetBinding(RibbonTwoLineText.PathFillProperty, TemplateTree.TemplatedParentBinding(TextElement.ForegroundProperty));
            _ = text.SetBinding(RibbonTwoLineText.PathDataProperty, TemplateTree.TemplatedParentBinding(RibbonTwoLineText.PathDataProperty));
            return text;
        },
    };

    /// <summary>Creates the style of the button of a collapsed group in the quick access toolbar: a small image in a rounded button.</summary>
    /// <returns>The style.</returns>
    private static Style CreateQuickAccessToolBarToggleButtonStyle()
    {
        var style = new Style(typeof(RibbonToggleButton));
        style.Setters.Add(new Setter(RenderOptions.BitmapScalingModeProperty, BitmapScalingMode.NearestNeighbor));
        style.Setters.Add(new Setter(FocusableProperty, true));
        style.Setters.Add(new Setter(BorderBrushProperty, Solid(0x80808080)));
        style.Setters.Add(new Setter(BackgroundProperty, Solid(0xAAFFFFFF)));
        style.Setters.Add(new Setter(RibbonToggleButton.MouseOverBorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(RibbonToggleButton.MouseOverBackgroundProperty, SmallMouseOverBackground));
        style.Setters.Add(new Setter(RibbonToggleButton.FocusedBackgroundProperty, TemplateTree.SelfBinding(RibbonToggleButton.RibbonProperty, Ribbon.FocusedBackgroundProperty)));
        style.Setters.Add(new Setter(RibbonToggleButton.FocusedBorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(RibbonToggleButton.CheckedBackgroundProperty, SmallCheckedBackground));
        style.Setters.Add(new Setter(RibbonToggleButton.CheckedBorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(MarginProperty, new Thickness(0, -1, 0, 0)));
        style.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Press));
        style.Setters.Add(new Setter(TemplateProperty, CreateQuickAccessToolBarToggleButtonTemplate()));
        return style;
    }

    /// <summary>Creates the template of the small button, with the triggers for its states and the high contrast colors.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateQuickAccessToolBarToggleButtonTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonToggleButton)) { Factory = CreateQuickAccessToolBarToggleButtonTree };
        var triggers = template.Triggers;
        triggers.Add(TemplateTree.CreateTrigger(IsEnabledProperty, false, new Setter(OpacityProperty, DisabledImageOpacity, GroupImageName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(SystemParametersProxy.CreateHighContrastBinding(), false), (TemplateTree.SelfBinding(BackgroundProperty), Brushes.Transparent)],
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(RibbonToggleButton.RibbonProperty, BackgroundProperty), SmallOuterBorderName)));
        AddQuickAccessToolBarStateTriggers(triggers);
        triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), SmallOuterBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), SmallOuterBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SmallOuterBorderName)));
        foreach (var state in new[] { IsMouseOverProperty, IsKeyboardFocusedProperty })
        {
            triggers.Add(TemplateTree.CreateMultiDataTrigger(
                [(SystemParametersProxy.CreateHighContrastBinding(), true), (TemplateTree.SelfBinding(state), true)],
                new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), SmallOuterBorderName)));
        }

        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(SystemParametersProxy.CreateHighContrastBinding(), true), (TemplateTree.SelfBinding(ToggleButton.IsCheckedProperty), true)],
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), SmallOuterBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), SmallOuterBorderName)));
        return template;
    }

    /// <summary>Adds the triggers of the small button for the mouse, the focus and the checked state.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddQuickAccessToolBarStateTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(SystemParametersProxy.CreateHighContrastBinding(), false), (TemplateTree.SelfBinding(IsMouseOverProperty), true), (TemplateTree.SelfBinding(ToggleButton.IsCheckedProperty), false)],
            new Setter(OpacityProperty, 1.0, SmallInnerBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SmallOuterBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [
                (SystemParametersProxy.CreateHighContrastBinding(), false),
                (TemplateTree.SelfBinding(IsKeyboardFocusedProperty), true),
                (TemplateTree.SelfBinding(ToggleButton.IsCheckedProperty), false),
            ],
            new Setter(OpacityProperty, 1.0, SmallInnerBorderName),
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(RibbonToggleButton.FocusedBackgroundProperty), SmallInnerBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonToggleButton.FocusedBorderBrushProperty), SmallInnerBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SmallOuterBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(SystemParametersProxy.CreateHighContrastBinding(), false), (TemplateTree.SelfBinding(ToggleButton.IsCheckedProperty), true)],
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(RibbonToggleButton.CheckedBackgroundProperty), SmallInnerBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonToggleButton.CheckedBorderBrushProperty), SmallInnerBorderName),
            new Setter(OpacityProperty, 1.0, SmallInnerBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SmallOuterBorderName),
            new Setter(Border.BorderBrushProperty, Solid(0xAA808080), SmallOuterBorderName)));
    }

    /// <summary>Builds the tree of the template of the small button.</summary>
    /// <param name="owner">The button.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateQuickAccessToolBarToggleButtonTree(Control owner)
    {
        var outer = new Border { BorderThickness = new(1) };
        outer.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(ImageCorner));
        var names = TemplateTree.CreateNames(outer);
        _ = TemplateTree.Named(names, SmallOuterBorderName, outer);
        TemplateTree.Bind(outer, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(outer, Border.BackgroundProperty, owner, BackgroundProperty);
        var grid = new Grid();
        outer.Child = grid;
        var inner = TemplateTree.Named(names, SmallInnerBorderName, new Border { CornerRadius = new(ImageCorner) });
        inner.SetTemplateValue(OpacityProperty, 0.0);
        TemplateTree.Bind(inner, Border.BackgroundProperty, owner, RibbonToggleButton.MouseOverBackgroundProperty);
        TemplateTree.Bind(inner, Border.BorderBrushProperty, owner, RibbonToggleButton.MouseOverBorderBrushProperty);
        _ = grid.Children.Add(inner);
        var image = TemplateTree.Named(names, GroupImageName, new Image
        {
            Margin = SmallImageMargin,
            Width = SmallImageSize,
            Height = SmallImageSize,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        });
        TemplateTree.Bind(image, Image.SourceProperty, owner, RibbonToggleButton.SmallImageSourceProperty);
        TemplateTree.Bind(image, RenderOptions.BitmapScalingModeProperty, owner, RenderOptions.BitmapScalingModeProperty);
        _ = grid.Children.Add(image);
        return outer;
    }
}
