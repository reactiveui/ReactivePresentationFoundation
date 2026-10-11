// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Shell;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the caption of the default template: the icon and the minimize, restore, maximize and close buttons.</content>
public partial class RibbonWindow
{
    /// <summary>The name of the border at the top left of a caption button.</summary>
    private const string OuterTopLeftBorderName = "OuterTopLeftBorder";

    /// <summary>The name of the border at the bottom right of a caption button.</summary>
    private const string OuterBottomRightBorderName = "OuterBottomRightBorder";

    /// <summary>The name of the inner border at the top left of a caption button.</summary>
    private const string InnerTopLeftBorderName = "InnerTopLeftBorder";

    /// <summary>The name of the inner border at the bottom right of a caption button.</summary>
    private const string InnerBottomRightBorderName = "InnerBottomRightBorder";

    /// <summary>The column of the restore and maximize buttons.</summary>
    private const int RestoreColumn = 1;

    /// <summary>The column of the close button.</summary>
    private const int CloseColumn = 3;

    /// <summary>The width of the gap between the maximize and the close button.</summary>
    private const double ButtonGap = 2;

    /// <summary>The stroke thickness of the glyph of the minimize button.</summary>
    private const double MinimizeStroke = 2;

    /// <summary>The stroke thickness of the glyphs of the restore and maximize buttons.</summary>
    private const double BoxStroke = 1;

    /// <summary>The stroke thickness of the glyph of the close button.</summary>
    private const double CloseStroke = 1.5;

    /// <summary>The geometry of the glyph of the minimize button.</summary>
    private const string MinimizeData = "M0,6 L6,6";

    /// <summary>The geometry of the glyph of the restore button.</summary>
    private const string RestoreData = "M0,3 L0,8 5,8 5,3 0,3 0,4 5,4 5,5 7,5 7,0 2,0 2,1 7,1 M2,1 L2,3";

    /// <summary>The geometry of the glyph of the maximize button.</summary>
    private const string MaximizeData = "M0,0 L0,8 8,8 8,0 0,0 M0.5,1 L7.5,1";

    /// <summary>The geometry of the glyph of the close button.</summary>
    private const string CloseData = "M0,0 L8,7 M8,0 L0,7";

    /// <summary>The margin of the border around the minimize button.</summary>
    private static readonly Thickness MinimizeMargin = new(4, 2, -4, 3);

    /// <summary>The margin of the border around the restore and maximize buttons.</summary>
    private static readonly Thickness RestoreMargin = new(2, 2, -2, 3);

    /// <summary>The margin of the border around the close button.</summary>
    private static readonly Thickness CloseMargin = new(0, 2, 0, 3);

    /// <summary>The padding of the border around a caption button.</summary>
    private static readonly Thickness ButtonPadding = new(0, 0, 2, 0);

    /// <summary>The thickness of the outer and inner edges at the top and the left of a caption button.</summary>
    private static readonly Thickness ButtonLightEdge = new(1, 1, 0, 0);

    /// <summary>The thickness of the outer and inner edges at the bottom and the right of a caption button.</summary>
    private static readonly Thickness ButtonDarkEdge = new(0, 0, 1, 1);

    /// <summary>The style of the caption buttons.</summary>
    private static readonly Style CaptionButtonStyle = CreateCaptionButtonStyle();

    /// <summary>The geometry of the glyph of the minimize button.</summary>
    private static readonly Geometry MinimizeGeometry = CreateGeometry(MinimizeData);

    /// <summary>The geometry of the glyph of the restore button.</summary>
    private static readonly Geometry RestoreGeometry = CreateGeometry(RestoreData);

    /// <summary>The geometry of the glyph of the maximize button.</summary>
    private static readonly Geometry MaximizeGeometry = CreateGeometry(MaximizeData);

    /// <summary>The geometry of the glyph of the close button.</summary>
    private static readonly Geometry CloseGeometry = CreateGeometry(CloseData);

    /// <summary>Creates a frozen geometry from path markup.</summary>
    /// <param name="data">The path markup.</param>
    /// <returns>The geometry.</returns>
    private static Geometry CreateGeometry(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Creates the style of the caption buttons: a classic raised button that looks pressed while it is pressed.</summary>
    /// <returns>The sealed style.</returns>
    private static Style CreateCaptionButtonStyle()
    {
        var template = new ControlTemplate(typeof(Button)) { Factory = CreateCaptionButtonTree };
        template.Triggers.Add(TemplateTree.CreateTrigger(
            ButtonBase.IsPressedProperty,
            true,
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey), OuterTopLeftBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), OuterBottomRightBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), InnerTopLeftBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightBrushKey), InnerBottomRightBorderName)));
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Builds the tree of the template of a caption button.</summary>
    /// <param name="owner">The button.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateCaptionButtonTree(Control owner)
    {
        var grid = new Grid();
        var names = TemplateTree.CreateNames(grid);
        grid.SetTemplateResourceReference(Panel.BackgroundProperty, SystemColors.ControlBrushKey);
        _ = grid.Children.Add(CreateButtonEdge(names, OuterTopLeftBorderName, ButtonLightEdge, default, SystemColors.ControlLightLightBrushKey));
        _ = grid.Children.Add(CreateButtonEdge(names, OuterBottomRightBorderName, ButtonDarkEdge, default, SystemColors.ControlDarkDarkBrushKey));
        _ = grid.Children.Add(CreateButtonEdge(names, InnerTopLeftBorderName, ButtonLightEdge, FrameInset, SystemColors.ControlLightBrushKey));
        _ = grid.Children.Add(CreateButtonEdge(names, InnerBottomRightBorderName, ButtonDarkEdge, FrameInset, SystemColors.ControlDarkBrushKey));
        _ = grid.Children.Add(new ContentPresenter { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        return grid;
    }

    /// <summary>Builds a border that draws one edge of a caption button.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="name">The name of the border.</param>
    /// <param name="thickness">The thickness of the border.</param>
    /// <param name="margin">The margin of the border.</param>
    /// <param name="brushKey">The key of the system brush of the edge.</param>
    /// <returns>The border.</returns>
    private static Border CreateButtonEdge(NameScope names, string name, Thickness thickness, Thickness margin, ResourceKey brushKey) =>
        CreateEdge(names, name, thickness, margin, brushKey);

    /// <summary>Builds the grid with the icon and the caption buttons, which is as high as the caption of the window chrome.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateButtonPanel(NameScope names)
    {
        var panel = TemplateTree.Named(names, ButtonPanelName, new Grid { VerticalAlignment = VerticalAlignment.Top });
        _ = panel.SetTemplateBinding(MarginProperty, CreateChromeBinding(WindowChrome.ResizeBorderThicknessProperty));
        _ = panel.SetTemplateBinding(HeightProperty, CreateChromeBinding(WindowChrome.CaptionHeightProperty));
        panel.SetTemplateValue(Panel.BackgroundProperty, CreateCaptionGradient(true));
        _ = panel.Children.Add(CreateIcon(names));
        _ = panel.Children.Add(CreateButtons(names));
        return panel;
    }

    /// <summary>Builds the image that shows the small icon of the window.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The image.</returns>
    private static Image CreateIcon(NameScope names)
    {
        var image = TemplateTree.Named(names, IconTemplateName, new Image
        {
            Margin = IconMargin,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        });
        WindowChrome.SetIsHitTestVisibleInChrome(image, true);
        var source = TemplateTree.TemplatedParentBinding(IconProperty);
        source.Converter = new Primitives.RibbonWindowSmallIconConverter();
        _ = image.SetTemplateBinding(Image.SourceProperty, source);
        _ = image.SetTemplateBinding(WidthProperty, CreateStaticBinding(typeof(SystemParameters).GetProperty(nameof(SystemParameters.SmallIconWidth))));
        _ = image.SetTemplateBinding(HeightProperty, CreateStaticBinding(typeof(SystemParameters).GetProperty(nameof(SystemParameters.SmallIconHeight))));
        return image;
    }

    /// <summary>Builds the grid with the four caption buttons, which sits at the right edge.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateButtons(NameScope names)
    {
        var grid = new Grid { HorizontalAlignment = HorizontalAlignment.Right };
        _ = grid.SetTemplateBinding(HeightProperty, CreateStaticBinding(typeof(SystemParameters).GetProperty(nameof(SystemParameters.WindowCaptionButtonHeight))));
        var buttonWidth = typeof(SystemParameters).GetProperty(nameof(SystemParameters.WindowCaptionButtonWidth));
        grid.ColumnDefinitions.Add(CreateButtonColumn(CreateStaticBinding(buttonWidth)));
        grid.ColumnDefinitions.Add(CreateButtonColumn(CreateStaticBinding(buttonWidth)));
        grid.ColumnDefinitions.Add(new() { Width = new(ButtonGap) });
        grid.ColumnDefinitions.Add(CreateButtonColumn(CreateStaticBinding(buttonWidth)));

        var minimize = CreateCaptionButton(names, MinimizeButtonName, SystemCommands.MinimizeWindowCommand, MinimizeGeometry, MinimizeStroke);
        _ = grid.Children.Add(CreateButtonCell(0, MinimizeMargin, minimize));

        var restore = CreateCaptionButton(names, RestoreButtonName, SystemCommands.RestoreWindowCommand, RestoreGeometry, BoxStroke);
        restore.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        var maximize = CreateCaptionButton(names, MaximizeButtonName, SystemCommands.MaximizeWindowCommand, MaximizeGeometry, BoxStroke);
        var restoreAndMaximize = new Grid();
        _ = restoreAndMaximize.Children.Add(restore);
        _ = restoreAndMaximize.Children.Add(maximize);
        _ = grid.Children.Add(CreateButtonCell(RestoreColumn, RestoreMargin, restoreAndMaximize));

        var close = CreateCaptionButton(names, CloseButtonName, SystemCommands.CloseWindowCommand, CloseGeometry, CloseStroke);
        _ = grid.Children.Add(CreateButtonCell(CloseColumn, CloseMargin, close));
        return grid;
    }

    /// <summary>Creates a column whose width follows a binding.</summary>
    /// <param name="width">The binding of the width.</param>
    /// <returns>The column.</returns>
    private static ColumnDefinition CreateButtonColumn(Binding width)
    {
        var column = new ColumnDefinition();
        _ = BindingOperations.SetBinding(column, ColumnDefinition.WidthProperty, width);
        return column;
    }

    /// <summary>Builds the border that holds a button or the pair of the restore and maximize buttons.</summary>
    /// <param name="column">The column of the border.</param>
    /// <param name="margin">The margin of the border.</param>
    /// <param name="child">The content of the border.</param>
    /// <returns>The border.</returns>
    private static Border CreateButtonCell(int column, Thickness margin, UIElement child)
    {
        var border = new Border { Margin = margin, Padding = ButtonPadding, Child = child };
        Grid.SetColumn(border, column);
        return border;
    }

    /// <summary>Builds a caption button with the glyph that tells what it does.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="name">The name of the button.</param>
    /// <param name="command">The command of the button.</param>
    /// <param name="glyph">The geometry of the glyph.</param>
    /// <param name="strokeThickness">The thickness of the stroke of the glyph.</param>
    /// <returns>The button.</returns>
    private static Button CreateCaptionButton(NameScope names, string name, ICommand command, Geometry glyph, double strokeThickness)
    {
        var button = TemplateTree.Named(names, name, new Button { Command = command, Focusable = false, Style = CaptionButtonStyle });
        WindowChrome.SetIsHitTestVisibleInChrome(button, true);
        var path = new Shapes.Path { Data = glyph, StrokeThickness = strokeThickness };
        path.SetTemplateResourceReference(Shape.StrokeProperty, SystemColors.MenuTextBrushKey);
        button.Content = path;
        return button;
    }
}
