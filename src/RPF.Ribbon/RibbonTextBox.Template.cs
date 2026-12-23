// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Globalization;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the text box, which WPF reads from its theme dictionary.</content>
public partial class RibbonTextBox
{
    /// <summary>The number of background layers in the WPF theme.</summary>
    private const int BackgroundLayerCount = 2;

    /// <summary>The name of the ribbon background rectangle.</summary>
    private const string OpaqueRectangleName = "OpaqueRect";

    /// <summary>The name of the text box background rectangle.</summary>
    private const string OverlayRectangleName = "OverlayRect";

    /// <summary>The scroll viewer name referenced by the WPF theme's offset bindings.</summary>
    private const string SubMenuScrollViewerName = "PART_SubMenuScrollViewer";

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
    private const string BoxBorderName = "Border";

    /// <summary>The column of the image and of the grid with the label and the box.</summary>
    private const int ContentColumn = 1;

    /// <summary>The row of the grid with the label and the box.</summary>
    private const int ContentRow = 1;

    /// <summary>The width of the box in a default style.</summary>
    private const double DefaultTextBoxWidth = 80;

    /// <summary>The side of the large image.</summary>
    private const double LargeImageSize = 32;

    /// <summary>The side of the small image.</summary>
    private const double SmallImageSize = 16;

    /// <summary>The smallest width of a text box with a large image.</summary>
    private const double LargeMinWidth = 44;

    /// <summary>The height of a text box with a large image.</summary>
    private const double LargeHeight = 66;

    /// <summary>The height of a text box with a small image or without an image.</summary>
    private const double SmallHeight = 22;

    /// <summary>The smallest height of the grid with the label and the box of a text box with a large image, which has room for two lines.</summary>
    private const double LargeLabelMinHeight = 26;

    /// <summary>The height of a line of the label.</summary>
    private const double LabelLineHeight = 13;

    /// <summary>The height of the box.</summary>
    private const double BoxHeight = 20;

    /// <summary>The opacity of the image of a disabled text box.</summary>
    private const double DisabledImageOpacity = 0.5;

    /// <summary>The length of a dash of the rectangle that shows the keyboard focus.</summary>
    private const double DashLength = 1;

    /// <summary>The length of a gap of the rectangle that shows the keyboard focus.</summary>
    private const double DashGap = 2;

    /// <summary>The margin of the border around the text box, of the image and of the label panel.</summary>
    private static readonly Thickness UnitMargin = new(1);

    /// <summary>The margin of the grid with the image, the label and the box.</summary>
    private static readonly Thickness OuterGridMargin = new(1, 0, 1, 0);

    /// <summary>The margin of the label of a text box with a large image, and of the box.</summary>
    private static readonly Thickness HorizontalMargin = new(2, 0, 2, 0);

    /// <summary>The margin of the small image.</summary>
    private static readonly Thickness SmallImageMargin = new(2, 0, 1, 0);

    /// <summary>The margin of the label of a text box with a small image.</summary>
    private static readonly Thickness SmallLabelMargin = new(2, 0, 1, 0);

    /// <summary>The margin of the text inside the box.</summary>
    private static readonly Thickness ContentHostMargin = new(0, 1, 0, 1);

    /// <summary>The border of a text box in a control group: only the line that separates it from the next control.</summary>
    private static readonly Thickness GroupedBorderThickness = new(0, 0, 1, 0);

    /// <summary>The background of a text box.</summary>
    private static readonly Brush DefaultBackground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xEE, 0xFF, 0xFF, 0xFF));

    /// <summary>The foreground of a disabled text box.</summary>
    private static readonly Brush DisabledForeground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));

    /// <summary>The background of the box of a disabled text box.</summary>
    private static readonly Brush DisabledBackground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x90, 0xDE, 0xDE, 0xDE));

    /// <summary>The border of the box of a disabled text box.</summary>
    private static readonly Brush DisabledBorderBrush = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x90, 0xB1, 0xBB, 0xC6));

    /// <summary>Creates the default style: a text box that takes the brushes of its states from its ribbon.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonTextBox));
        style.Setters.Add(new Setter(BackgroundProperty, DefaultBackground));
        style.Setters.Add(new Setter(BorderBrushProperty, TemplateTree.RibbonValue(BorderBrushProperty)));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(AllowDropProperty, true));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(TextBoxWidthProperty, DefaultTextBoxWidth));
        style.Setters.Add(new Setter(MouseOverBorderBrushProperty, TemplateTree.RibbonValue(BorderBrushProperty)));
        style.Setters.Add(new Setter(MouseOverBackgroundProperty, Brushes.White));
        style.Setters.Add(new Setter(FocusedBorderBrushProperty, TemplateTree.RibbonValue(BorderBrushProperty)));
        style.Setters.Add(new Setter(FocusedBackgroundProperty, Brushes.White));
        TemplateTree.AddToolTipTiming(style);
        style.Setters.Add(new Setter(
            QuickAccessToolBarControlSizeDefinitionProperty,
            RibbonControlSizeDefinition.GetFrozenControlSizeDefinition(RibbonImageSize.Collapsed, true)));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        var scrollStyle = new Style(typeof(ScrollViewer));
        scrollStyle.Setters.Add(new Setter(ContentControl.ContentTemplateProperty, CreateClearTypeTemplate()));
        style.Resources.Add(typeof(ScrollViewer), scrollStyle);
        return style;
    }

    /// <summary>Creates the background layers behind the scroll viewer's text.</summary>
    /// <returns>The theme's ClearType content template.</returns>
    private static DataTemplate CreateClearTypeTemplate()
    {
        var template = new DataTemplate
        {
            Factory = static _ =>
            {
                var grid = new Grid();
                RenderOptions.SetClearTypeHint(grid, ClearTypeHint.Enabled);
                var names = TemplateTree.CreateNames(grid);
                var canvas = TemplateTree.Named(names, "BackgroundCanvas", new Canvas
                {
                    Width = 0,
                    Height = 0,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                });
                for (var i = 0; i < BackgroundLayerCount; i++)
                {
                    var rectangle = TemplateTree.Named(names, i == 0 ? OpaqueRectangleName : OverlayRectangleName, new Rectangle());
                    _ = rectangle.SetBinding(HeightProperty, new Binding("ActualHeight") { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(ScrollViewer), 1) });
                    _ = rectangle.SetBinding(WidthProperty, new Binding("ActualWidth") { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(ScrollViewer), 1) });
                    _ = rectangle.SetBinding(Shape.FillProperty, new Binding("Background")
                    {
                        RelativeSource = new(RelativeSourceMode.FindAncestor, i == 0 ? typeof(Ribbon) : typeof(RibbonTextBox), 1),
                    });
                    _ = canvas.Children.Add(rectangle);
                }

                _ = grid.Children.Add(canvas);
                var presenter = new ContentPresenter();
                _ = presenter.SetBinding(ContentPresenter.ContentProperty, new Binding());
                _ = grid.Children.Add(presenter);
                return grid;
            },
        };
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(new Setter(VisibilityProperty, Visibility.Collapsed, "BackgroundCanvas")));
        var offsets = TemplateTree.CreateDataTrigger(
            new("CanContentScroll") { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(ScrollViewer), 1) },
            false,
            new Setter(Canvas.TopProperty, new Binding("VerticalOffset") { ElementName = SubMenuScrollViewerName }, OpaqueRectangleName),
            new Setter(Canvas.LeftProperty, new Binding("HorizontalOffset") { ElementName = SubMenuScrollViewerName }, OpaqueRectangleName),
            new Setter(Canvas.TopProperty, new Binding("VerticalOffset") { ElementName = SubMenuScrollViewerName }, OverlayRectangleName),
            new Setter(Canvas.LeftProperty, new Binding("HorizontalOffset") { ElementName = SubMenuScrollViewerName }, OverlayRectangleName));
        template.Triggers.Add(offsets);
        return template;
    }

    /// <summary>Creates the default template with the triggers for the size, the state and the high contrast colors of the text box.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonTextBox)) { Factory = CreateTemplateTree };
        AddSizeTriggers(template.Triggers);
        AddStateTriggers(template.Triggers);
        AddHighContrastTriggers(template.Triggers);
        return template;
    }

    /// <summary>Adds the triggers that arrange the image, the label and the box for the size the ribbon gives the text box.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddSizeTriggers(TriggerCollection triggers)
    {
        var imageSize = TemplateTree.SelfBinding(ControlSizeDefinitionProperty, RibbonControlSizeDefinition.ImageSizeProperty);
        var starWidth = TemplateTree.SelfBinding(ControlSizeDefinitionProperty, RibbonControlSizeDefinition.WidthProperty);
        starWidth.Converter = StarWidthConverter.Instance;
        triggers.Add(TemplateTree.CreateDataTrigger(
            starWidth,
            true,
            new Setter(WidthProperty, double.NaN, ContentHostTemplatePartName),
            new Setter(HorizontalAlignmentProperty, HorizontalAlignment.Stretch, BoxBorderName),
            new Setter(HorizontalAlignmentProperty, HorizontalAlignment.Stretch, GridName),
            new Setter(HorizontalAlignmentProperty, HorizontalAlignment.Stretch, InnerGridName)));
        triggers.Add(TemplateTree.CreateDataTrigger(
            imageSize,
            RibbonImageSize.Large,
            new Setter(MinWidthProperty, LargeMinWidth),
            new Setter(HeightProperty, LargeHeight),
            new Setter(HeightProperty, LargeImageSize, ImageName),
            new Setter(WidthProperty, LargeImageSize, ImageName),
            new Setter(MinHeightProperty, LargeLabelMinHeight, GridName),
            new Setter(RibbonTwoLineText.HasTwoLinesProperty, true, TwoLineTextName)));
        triggers.Add(TemplateTree.CreateDataTrigger(
            imageSize,
            RibbonImageSize.Small,
            new Setter(HeightProperty, SmallHeight),
            new Setter(Image.SourceProperty, TemplateTree.TemplatedParentBinding(SmallImageSourceProperty), ImageName),
            new Setter(HeightProperty, SmallImageSize, ImageName),
            new Setter(WidthProperty, SmallImageSize, ImageName),
            new Setter(HorizontalAlignmentProperty, HorizontalAlignment.Left, ImageName),
            new Setter(MarginProperty, SmallImageMargin, ImageName),
            new Setter(MarginProperty, SmallLabelMargin, TwoLineTextName),
            new Setter(RibbonTwoLineText.HasTwoLinesProperty, false, TwoLineTextName),
            new Setter(Grid.ColumnProperty, 0, ImageName),
            new Setter(Grid.RowProperty, ContentRow, ImageName),
            new Setter(MarginProperty, default(Thickness), InnerGridName)));
        triggers.Add(TemplateTree.CreateDataTrigger(imageSize, RibbonImageSize.Collapsed, new Setter(VisibilityProperty, Visibility.Collapsed, ImageName)));
        triggers.Add(TemplateTree.CreateDataTrigger(
            TemplateTree.SelfBinding(ControlSizeDefinitionProperty, RibbonControlSizeDefinition.IsLabelVisibleProperty),
            false,
            new Setter(VisibilityProperty, Visibility.Collapsed, TwoLineTextPanelName)));
    }

    /// <summary>Adds the triggers that show the mouse, the focus, the keyboard cues, the disabled state and a control group.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddStateTriggers(TriggerCollection triggers)
    {
        // The focused state of WPF uses the brushes of the mouse over state; the focused brushes are not used by the template.
        triggers.Add(CreateStateTrigger(IsMouseOverProperty));
        triggers.Add(CreateStateTrigger(IsKeyboardFocusedProperty));
        triggers.Add(TemplateTree.CreateTrigger(ShowKeyboardCuesProperty, true, new Setter(VisibilityProperty, Visibility.Visible, FocusVisualName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsEnabledProperty,
            false,
            new Setter(OpacityProperty, DisabledImageOpacity, ImageName),
            new Setter(Border.BackgroundProperty, DisabledBackground, BoxBorderName),
            new Setter(Border.BorderBrushProperty, DisabledBorderBrush, BoxBorderName),
            new Setter(TextElement.ForegroundProperty, DisabledForeground, MainBorderName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsInControlGroupProperty,
            true,
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, BorderBrushProperty), MainBorderName),
            new Setter(Border.BorderThicknessProperty, GroupedBorderThickness, MainBorderName)));
    }

    /// <summary>Adds the triggers that replace the brushes of the application with the system colors under high contrast.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddHighContrastTriggers(TriggerCollection triggers)
    {
        var highContrast = SystemParametersProxy.CreateHighContrastBinding();

        // WPF sets the background of the text box so that the caret is visible; the text box of RPF takes its caret from the foreground.
        triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightBrushKey), BoxBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, BoxBorderName),
            new Setter(Shape.StrokeProperty, new DynamicResourceExtension(SystemColors.WindowFrameBrushKey), FocusVisualName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), MainBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsInControlGroupProperty), true), (highContrast, true)],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), MainBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsEnabledProperty), false), (highContrast, true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), MainBorderName)));
    }

    /// <summary>Creates the trigger that gives the box the brushes of the mouse over state while a state is on and the desktop does not use high contrast.</summary>
    /// <param name="state">The state property of the text box.</param>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateStateTrigger(DependencyProperty state) =>
        TemplateTree.CreateMultiDataTrigger(
            [(SystemParametersProxy.CreateHighContrastBinding(), false), (TemplateTree.SelfBinding(state), true)],
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(MouseOverBackgroundProperty), BoxBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty), BoxBorderName));

    /// <summary>Builds the tree of the default template: the image, the label and the box with the text inside a border.</summary>
    /// <param name="owner">The text box.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateTemplateTree(Control owner)
    {
        var mainBorder = new Border { Margin = UnitMargin };
        var names = TemplateTree.CreateNames(mainBorder);
        _ = TemplateTree.Named(names, MainBorderName, mainBorder);
        var outer = new Grid { Margin = OuterGridMargin, SnapsToDevicePixels = true };
        outer.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        outer.ColumnDefinitions.Add(CreateColumn(owner));
        outer.RowDefinitions.Add(new() { Height = GridLength.Auto });
        outer.RowDefinitions.Add(new() { Height = GridLength.Auto });
        _ = outer.Children.Add(CreateImage(owner, names));
        _ = outer.Children.Add(CreateContent(owner, names));
        mainBorder.Child = outer;
        return mainBorder;
    }

    /// <summary>Creates a column whose width is automatic, or a star while the size definition of the text box has a star width.</summary>
    /// <param name="owner">The text box.</param>
    /// <returns>The column.</returns>
    private static ColumnDefinition CreateColumn(Control owner)
    {
        var column = new ColumnDefinition { Width = GridLength.Auto };
        var binding = TemplateTree.OwnerBinding(owner, ControlSizeDefinitionProperty, RibbonControlSizeDefinition.WidthProperty);
        binding.Converter = StarColumnConverter.Instance;
        _ = BindingOperations.SetBinding(column, ColumnDefinition.WidthProperty, binding);
        return column;
    }

    /// <summary>Builds the image of the template, which shows the large image above the label.</summary>
    /// <param name="owner">The text box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The image.</returns>
    private static Image CreateImage(Control owner, NameScope names)
    {
        var image = TemplateTree.Named(names, ImageName, new Image { VerticalAlignment = VerticalAlignment.Center });
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
        image.SetTemplateValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        image.SetTemplateValue(Grid.RowProperty, 0);
        image.SetTemplateValue(Grid.ColumnProperty, ContentColumn);
        image.SetTemplateValue(MarginProperty, UnitMargin);
        image.SetTemplateValue(WidthProperty, LargeImageSize);
        image.SetTemplateValue(HeightProperty, LargeImageSize);
        TemplateTree.Bind(image, Image.SourceProperty, owner, LargeImageSourceProperty);
        return image;
    }

    /// <summary>Builds the grid that holds the label and the box.</summary>
    /// <param name="owner">The text box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateContent(Control owner, NameScope names)
    {
        var grid = TemplateTree.Named(names, GridName, new Grid { VerticalAlignment = VerticalAlignment.Center });
        grid.SetTemplateValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        Grid.SetRow(grid, ContentRow);
        Grid.SetColumn(grid, ContentColumn);
        var inner = TemplateTree.Named(names, InnerGridName, new Grid { VerticalAlignment = VerticalAlignment.Top });
        inner.SetTemplateValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        inner.SetTemplateValue(MarginProperty, UnitMargin);
        inner.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        inner.ColumnDefinitions.Add(CreateColumn(owner));
        _ = inner.Children.Add(CreateLabel(owner, names));
        _ = inner.Children.Add(CreateBox(owner, names));
        _ = grid.Children.Add(inner);
        return grid;
    }

    /// <summary>Builds the label of the template with the rectangle that shows the keyboard focus.</summary>
    /// <param name="owner">The text box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The grid with the label.</returns>
    private static Grid CreateLabel(Control owner, NameScope names)
    {
        var panel = TemplateTree.Named(names, TwoLineTextPanelName, new Grid { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center });
        var label = TemplateTree.Named(names, TwoLineTextName, new RibbonTwoLineText
        {
            TextAlignment = TextAlignment.Center,
            LineHeight = LabelLineHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
        });
        label.SetTemplateValue(MarginProperty, HorizontalMargin);
        TemplateTree.Bind(label, RibbonTwoLineText.TextProperty, owner, LabelProperty);
        _ = panel.Children.Add(label);
        var focusVisual = TemplateTree.Named(names, FocusVisualName, new Rectangle
        {
            Margin = UnitMargin,
            StrokeThickness = 1,
            StrokeDashArray = [DashLength, DashGap],
        });
        focusVisual.SetTemplateValue(Shape.StrokeProperty, Brushes.Black);
        focusVisual.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        _ = panel.Children.Add(focusVisual);
        Grid.SetColumn(panel, 0);
        return panel;
    }

    /// <summary>Builds the border around the text, whose content host shows the text of the text box.</summary>
    /// <param name="owner">The text box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateBox(Control owner, NameScope names)
    {
        var box = TemplateTree.Named(names, BoxBorderName, new Border
        {
            Height = BoxHeight,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = HorizontalMargin,
        });
        box.SetTemplateValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        TemplateTree.Bind(box, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        TemplateTree.Bind(box, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(box, Border.BackgroundProperty, owner, BackgroundProperty);
        Grid.SetColumn(box, ContentColumn);

        // ScrollViewer picks up the horizontal content alignment of the template in WPF, so it is not set here.
        var contentHost = TemplateTree.Named(names, ContentHostTemplatePartName, new ScrollViewer { Margin = ContentHostMargin, VerticalAlignment = VerticalAlignment.Center });
        TemplateTree.Bind(contentHost, WidthProperty, owner, TextBoxWidthProperty);
        box.Child = contentHost;
        return box;
    }

    /// <summary>Tells whether a width of a size definition is a star width.</summary>
    private sealed class StarWidthConverter : IValueConverter
    {
        /// <summary>Gets the only instance.</summary>
        internal static StarWidthConverter Instance { get; } = new();

        /// <summary>Converts the width of the size definition.</summary>
        /// <param name="value">The width.</param>
        /// <param name="targetType">The type of the target property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>True when the width is a star width.</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is RibbonControlLength { IsStar: true };

        /// <summary>Not supported.</summary>
        /// <param name="value">The value.</param>
        /// <param name="targetType">The type of the source property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>Nothing.</returns>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Gives a column of the template a star width while the width of the size definition is a star width.</summary>
    private sealed class StarColumnConverter : IValueConverter
    {
        /// <summary>Gets the only instance.</summary>
        internal static StarColumnConverter Instance { get; } = new();

        /// <summary>Converts the width of the size definition.</summary>
        /// <param name="value">The width.</param>
        /// <param name="targetType">The type of the target property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>The width of the column.</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            value is RibbonControlLength { IsStar: true } ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;

        /// <summary>Not supported.</summary>
        /// <param name="value">The value.</param>
        /// <param name="targetType">The type of the source property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>Nothing.</returns>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
