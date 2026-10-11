// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationUI/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace System.Windows.Controls;

/// <content>The style, the templates and the parts of the sticky note control.</content>
internal static partial class PresentationUIResources
{
    /// <summary>The identifier of the style of the sticky note.</summary>
    internal const string StickyNoteStyleId = "StickyNoteControlStyleKey";

    /// <summary>The identifier of the width of the icon of a sticky note.</summary>
    internal const string StickyNoteIconWidthId = "StickyNoteDefaultIconWidth";

    /// <summary>The identifier of the height of the icon of a sticky note.</summary>
    internal const string StickyNoteIconHeightId = "StickyNoteDefaultIconHeight";

    /// <summary>The identifier of the style of the buttons of a sticky note.</summary>
    internal const string StickyNoteButtonStyleId = "StickyNoteButtonStyleKey";

    /// <summary>The identifier of the style of the thumb that moves a sticky note.</summary>
    internal const string StickyNoteTitleThumbStyleId = "StickyNoteTitleThumbStyleKey";

    /// <summary>The identifier of the style of the thumb that resizes a sticky note.</summary>
    internal const string StickyNoteResizeThumbStyleId = "StickyNoteResizeBottomRightThumbStyleKey";

    /// <summary>The identifier of the style of the button that closes a sticky note.</summary>
    internal const string StickyNoteCloseButtonStyleId = "StickyNoteCloseButtonStyleKey";

    /// <summary>The identifier of the style of the focus visual of the icon of a sticky note.</summary>
    internal const string StickyNoteIconFocusVisualStyleId = "StickyNoteIconFocusVisualStyleKey";

    /// <summary>The identifier of the template of an expanded sticky note with text.</summary>
    internal const string StickyNoteExpandedTextTemplateId = "StickyNoteExpandedTextTemplate";

    /// <summary>The identifier of the template of an expanded sticky note with ink.</summary>
    internal const string StickyNoteExpandedInkTemplateId = "StickyNoteExpandedInkTemplate";

    /// <summary>The identifier of the template of a sticky note that is shown as an icon.</summary>
    internal const string StickyNoteIconTemplateId = "StickyNoteIconTemplate";

    /// <summary>The name of the thumb that moves the note.</summary>
    internal const string TitleThumbName = "PART_TitleThumb";

    /// <summary>The name of the button that closes the note.</summary>
    internal const string CloseButtonName = "PART_CloseButton";

    /// <summary>The name of the menu item that copies.</summary>
    internal const string CopyMenuItemName = "PART_CopyMenuItem";

    /// <summary>The name of the menu item that pastes.</summary>
    internal const string PasteMenuItemName = "PART_PasteMenuItem";

    /// <summary>The name of the separator behind the clipboard menu items.</summary>
    internal const string ClipboardSeparatorName = "PART_ClipboardSeparator";

    /// <summary>The name of the menu item that deletes the note.</summary>
    internal const string DeleteMenuItemName = "PART_DeleteMenuItem";

    /// <summary>The name of the menu item that selects the ink mode.</summary>
    internal const string InkMenuItemName = "PART_InkMenuItem";

    /// <summary>The name of the menu item that selects the select mode.</summary>
    internal const string SelectMenuItemName = "PART_SelectMenuItem";

    /// <summary>The name of the menu item that selects the erase mode.</summary>
    internal const string EraseMenuItemName = "PART_EraseMenuItem";

    /// <summary>The name of the control that holds the text or the ink.</summary>
    internal const string NoteContentName = "PART_ContentControl";

    /// <summary>The name of the thumb that resizes the note.</summary>
    internal const string ResizeThumbName = "PART_ResizeBottomRightThumb";

    /// <summary>The name of the button of the icon.</summary>
    internal const string IconButtonName = "PART_IconButton";

    /// <summary>The width of the icon of a sticky note.</summary>
    private const double StickyIconWidth = 40;

    /// <summary>The height of the icon of a sticky note.</summary>
    private const double StickyIconHeight = 30;

    /// <summary>The name of the border around the note.</summary>
    private const string NoteBorderName = "NoteBorder";

    /// <summary>The name of the border around the menu.</summary>
    private const string MenuBorderName = "MenuBorder";

    /// <summary>The name of the border around the author.</summary>
    private const string TitleBorderName = "TitleBorder";

    /// <summary>The name of the separator in front of the ink modes of the menu.</summary>
    private const string InkSeparatorName = "InkMenuItemsSeparator";

    /// <summary>The thickness of the stroke of the focus visual of the icon.</summary>
    private const double FocusStroke = 2;

    /// <summary>The size of the square of the focus visual of the icon.</summary>
    private const double FocusSquare = 14;

    /// <summary>The name of the scroll viewer around the ink.</summary>
    private const string InkScrollViewerName = "ScrollViewer";

    /// <summary>The height of the thumb that moves the note.</summary>
    private const double TitleThumbHeight = 20;

    /// <summary>The width of the grip on the thumb that moves the note.</summary>
    private const double GripWidth = 40;

    /// <summary>The height of the grip on the thumb that moves the note.</summary>
    private const double GripHeight = 4;

    /// <summary>The size of the tiles of the dots on the thumb that moves the note.</summary>
    private const double DotTile = 4;

    /// <summary>The width of the button that closes the note.</summary>
    private const double CloseWidth = 24;

    /// <summary>The height of the button that closes the note.</summary>
    private const double CloseHeight = 18;

    /// <summary>The thickness of the stroke of the sign of the close button.</summary>
    private const double CloseStroke = 1.5;

    /// <summary>The width and height of the icon button of a collapsed note.</summary>
    private const double CollapsedSize = 16;

    /// <summary>The width of the icon button while the note is not hovered or focused.</summary>
    private const double IdleIconWidth = 10;

    /// <summary>The height of the icon button while the note is not hovered or focused.</summary>
    private const double IdleIconHeight = 5;

    /// <summary>The width of an expanded note.</summary>
    private const double ExpandedWidth = 220;

    /// <summary>The height of an expanded note.</summary>
    private const double ExpandedHeight = 169;

    /// <summary>The smallest width of an expanded note.</summary>
    private const double ExpandedMinWidth = 190;

    /// <summary>The smallest height of an expanded note.</summary>
    private const double ExpandedMinHeight = 73;

    /// <summary>The size of the font of the captions, in points.</summary>
    private const double CaptionFontPoints = 9;

    /// <summary>The border thickness of an expanded note.</summary>
    private const double NoteBorderThickness = 2;

    /// <summary>The corner radius of the note.</summary>
    private const double NoteCorner = 6;

    /// <summary>The opacity of the author text.</summary>
    private const double AuthorOpacity = 0.5;

    /// <summary>The margin of the author text.</summary>
    private const string AuthorMargin = "3,0,3,0";

    /// <summary>The padding of the menu item that opens the edit menu.</summary>
    private const string EditMenuPadding = "6,0,6,0";

    /// <summary>The margin of the scroll viewer around the ink.</summary>
    private const string InkMargin = "3,0,3,0";

    /// <summary>The color of the border of the parts of a note.</summary>
    private const string NoteLine = "#FF2DB32D";

    /// <summary>The color of the border of an active note.</summary>
    private const string NoteBorderColor = "#FF008000";

    /// <summary>The geometry of the dots of the resize grip.</summary>
    private const string ResizeDots = "M 5.8 12.8 A 0.8 0.8 0 1 0 5.8 12.9 z M 9.8 8.8 A 0.8 0.8 0 1 0 9.8 8.9 z M 13.8 4.8 A 0.8 0.8 0 1 0 13.8 4.9 z "
        + "M 9.8 12.8 A 0.8 0.8 0 1 0 9.8 12.9 z M 13.8 8.8 A 0.8 0.8 0 1 0 13.8 8.9 z M 13.8 12.8 A 0.8 0.8 0 1 0 13.8 12.9 z";

    /// <summary>The geometry of the dark centers of the dots of the resize grip.</summary>
    private const string ResizeDotCenters = "M 5 12 A 0.7 0.7 0 1 0 5 12.1 z M 9 8 A 0.7 0.7 0 1 0 9 8.1 z M 13 4 A 0.7 0.7 0 1 0 13 4.1 z "
        + "M 9 12 A 0.7 0.7 0 1 0 9 12.1 z M 13 8 A 0.7 0.7 0 1 0 13 8.1 z M 13 12 A 0.7 0.7 0 1 0 13 12.1 z";

    /// <summary>The end point of the gradient of the background of a note, which WPF gives for a rotated rectangle of 400 by 300.</summary>
    private static readonly Point NoteGradientEnd = new(163.650855, 449.627030);

    /// <summary>The rectangle that the gradient of the background of a note fills.</summary>
    private static readonly Rect NoteBackgroundRectangle = new(0, 0, 400, 300);

    /// <summary>Gets the key of the style of the buttons of a sticky note.</summary>
    private static ComponentResourceKey StickyButtonKey { get; } = Key(StickyNoteButtonStyleId);

    /// <summary>Gets the key of the style of the thumb that moves a sticky note.</summary>
    private static ComponentResourceKey StickyTitleThumbKey { get; } = Key(StickyNoteTitleThumbStyleId);

    /// <summary>Gets the key of the style of the thumb that resizes a sticky note.</summary>
    private static ComponentResourceKey StickyResizeThumbKey { get; } = Key(StickyNoteResizeThumbStyleId);

    /// <summary>Gets the key of the style of the button that closes a sticky note.</summary>
    private static ComponentResourceKey StickyCloseButtonKey { get; } = Key(StickyNoteCloseButtonStyleId);

    /// <summary>Gets the key of the style of the focus visual of the icon.</summary>
    private static ComponentResourceKey StickyIconFocusKey { get; } = Key(StickyNoteIconFocusVisualStyleId);

    /// <summary>Adds the resources of the sticky note to the dictionary.</summary>
    /// <param name="dictionary">The generic dictionary.</param>
    private static void AddStickyNoteResources(ResourceDictionary dictionary)
    {
        dictionary.Add(Key(StickyNoteIconWidthId), StickyIconWidth);
        dictionary.Add(Key(StickyNoteIconHeightId), StickyIconHeight);
        var button = CreateStickyButtonStyle();
        dictionary.Add(StickyButtonKey, button);
        dictionary.Add(StickyTitleThumbKey, CreateStickyTitleThumbStyle());
        dictionary.Add(StickyResizeThumbKey, CreateStickyResizeThumbStyle());
        dictionary.Add(StickyCloseButtonKey, CreateStickyCloseButtonStyle(button));
        dictionary.Add(StickyIconFocusKey, CreateStickyIconFocusStyle());
        dictionary.Add(Key(StickyNoteExpandedTextTemplateId), CreateExpandedTemplate(false));
        dictionary.Add(Key(StickyNoteExpandedInkTemplateId), CreateExpandedTemplate(true));
        dictionary.Add(Key(StickyNoteIconTemplateId), CreateStickyIconTemplate());
        dictionary.Add(Key(StickyNoteStyleId), CreateStickyNoteStyle());
    }

    /// <summary>Creates the style of the buttons of a sticky note: a border in the background with the foreground drawn inside it.</summary>
    /// <returns>The style.</returns>
    private static Style CreateStickyButtonStyle()
    {
        var inner = new FrameworkElementFactory(typeof(Border));
        Bind(inner, Border.BackgroundProperty, Control.ForegroundProperty);
        var outer = new FrameworkElementFactory(typeof(Border));
        Bind(outer, Border.BackgroundProperty, Control.BackgroundProperty);
        Bind(outer, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        Bind(outer, Border.BorderBrushProperty, Control.BorderBrushProperty);
        outer.AppendChild(inner);
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(Control.TemplateProperty, Seal(new ControlTemplate(typeof(Button)) { VisualTree = outer })));
        return Seal(style);
    }

    /// <summary>Creates the style of the thumb that moves a sticky note: a green bar with a grip of dots that is brighter while the pointer is over it.</summary>
    /// <returns>The style.</returns>
    private static Style CreateStickyTitleThumbStyle()
    {
        var grip = new FrameworkElementFactory(typeof(Border));
        grip.SetValue(FrameworkElement.MarginProperty, Margin("0,3,0,0"));
        grip.SetValue(FrameworkElement.WidthProperty, GripWidth);
        grip.SetValue(FrameworkElement.HeightProperty, GripHeight);
        Bind(grip, Border.BackgroundProperty, Control.ForegroundProperty);
        grip.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        grip.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        var bar = new FrameworkElementFactory(typeof(Border));
        Bind(bar, Border.BackgroundProperty, Control.BackgroundProperty);
        bar.SetValue(Border.CornerRadiusProperty, new CornerRadius(NoteCorner - 1, NoteCorner - 1, 0, 0));
        bar.AppendChild(grip);
        var style = new Style(typeof(Thumb));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, TitleThumbHeight));
        style.Setters.Add(new Setter(Control.BackgroundProperty, CreateGradient(GreenColor("#FFC1EFC1"), GreenColor("#FF6CDA6C"))));
        style.Setters.Add(new Setter(Control.TemplateProperty, Seal(new ControlTemplate(typeof(Thumb)) { VisualTree = bar })));
        style.Setters.Add(new Setter(Control.ForegroundProperty, CreateDotBrush()));
        style.Triggers.Add(CreateTrigger(UIElement.IsMouseOverProperty, true, new Setter(Control.BackgroundProperty, CreateGradient(GreenColor("#FFA4E8A4"), GreenColor("#FF28A028")))));
        var idle = new MultiTrigger();
        idle.Conditions.Add(new(UIElement.IsMouseOverProperty, false));
        idle.Conditions.Add(new(StickyNoteControl.IsActiveProperty, false));
        idle.Setters.Add(new Setter(Control.BackgroundProperty, CreateGradient(GreenColor("#FFECF9EC"), GreenColor("#FFC3EBC3"))));
        style.Triggers.Add(idle);
        return Seal(style);
    }

    /// <summary>Creates the brush of the dots on the grip of the thumb that moves a sticky note.</summary>
    /// <returns>The frozen brush.</returns>
    private static DrawingBrush CreateDotBrush()
    {
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brushes.White, null, Geometry.Parse("M 0.6 0.3 A 0.7 0.7 0 1 0 0.6 0.61 z")));
        group.Children.Add(new GeometryDrawing(SystemColors.ControlDarkDarkBrush, null, Geometry.Parse("M 0 0 A 0.6 0.6 0 1 0 0 0.01 z")));
        var brush = new DrawingBrush(group)
        {
            Viewbox = new(0, 0, 1, 1),
            Viewport = new(0, 0, DotTile, DotTile),
            ViewportUnits = BrushMappingMode.Absolute,
            TileMode = TileMode.Tile,
            AlignmentX = AlignmentX.Left,
            AlignmentY = AlignmentY.Top,
        };
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the style of the thumb that resizes a sticky note: dots in the bottom right corner.</summary>
    /// <returns>The style.</returns>
    private static Style CreateStickyResizeThumbStyle()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        Bind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brushes.White, null, Geometry.Parse(ResizeDots)));
        group.Children.Add(new GeometryDrawing(SystemColors.ControlDarkDarkBrush, null, Geometry.Parse(ResizeDotCenters)));
        var dots = new DrawingBrush(group) { AlignmentX = AlignmentX.Center, AlignmentY = AlignmentY.Center, TileMode = TileMode.None, Stretch = Stretch.None };
        dots.Freeze();
        var style = new Style(typeof(Thumb));
        style.Setters.Add(new Setter(Control.TemplateProperty, Seal(new ControlTemplate(typeof(Thumb)) { VisualTree = border })));
        style.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.SizeNWSE));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, dots));
        style.Triggers.Add(CreateTrigger(FrameworkElement.FlowDirectionProperty, FlowDirection.RightToLeft, new Setter(FrameworkElement.CursorProperty, Cursors.SizeNESW)));
        return Seal(style);
    }

    /// <summary>Creates the style of the button that closes a sticky note: a small green button with a bar.</summary>
    /// <param name="baseStyle">The style of the buttons of a sticky note.</param>
    /// <returns>The style.</returns>
    private static Style CreateStickyCloseButtonStyle(Style baseStyle)
    {
        var bar = new GeometryDrawing(null, new Pen(Brushes.Black, CloseStroke) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, Geometry.Parse("M 6,12 L 18,12"));
        var sign = new DrawingBrush(bar)
        {
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewbox = new(0, 0, CloseWidth, CloseHeight),
            Viewport = new(0, 0, 1, 1),
            TileMode = TileMode.Tile,
        };
        sign.Freeze();
        var style = new Style(typeof(Button), baseStyle);
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, CloseWidth));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, CloseHeight));
        style.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, new SolidColorBrush(GreenColor("#FF60BB60"))));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, CreateGradient(GreenColor("#FFD8F5D8"), GreenColor("#FFADEBAD"))));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, Margin("0,0,3,0")));
        style.Setters.Add(new Setter(Control.ForegroundProperty, sign));
        return Seal(style);
    }

    /// <summary>Creates the style of the focus visual of the icon of a sticky note: a dashed square.</summary>
    /// <returns>The style.</returns>
    private static Style CreateStickyIconFocusStyle()
    {
        var square = new FrameworkElementFactory(typeof(Rectangle), "r1");
        square.SetValue(Shape.StrokeThicknessProperty, FocusStroke);
        square.SetValue(Shape.StrokeDashArrayProperty, new DoubleCollection { 1, 1 });
        square.SetValue(FrameworkElement.WidthProperty, FocusSquare);
        square.SetValue(FrameworkElement.HeightProperty, FocusSquare);
        square.SetValue(Shape.StrokeProperty, Brushes.Black);
        square.SetValue(FrameworkElement.MarginProperty, new Thickness(1));
        var canvas = new FrameworkElementFactory(typeof(Canvas));
        canvas.AppendChild(square);
        var style = new Style(typeof(Control));
        style.Setters.Add(new Setter(Control.TemplateProperty, Seal(new ControlTemplate(typeof(Control)) { VisualTree = canvas })));
        return Seal(style);
    }

    /// <summary>Creates the style of the sticky note: a small square that becomes the expanded note, with the template of its type, while it is expanded.</summary>
    /// <returns>The style.</returns>
    private static Style CreateStickyNoteStyle()
    {
        var style = new Style(typeof(StickyNoteControl));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, CollapsedSize));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, CollapsedSize));
        style.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.Arrow));
        style.Setters.Add(new Setter(Control.FontFamilyProperty, new FontFamily("Verdana")));
        style.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle));
        style.Setters.Add(new Setter(KeyboardNavigation.ControlTabNavigationProperty, KeyboardNavigationMode.Once));
        style.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.MessageFontSizeKey)));
        style.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.MessageFontStyleKey)));
        style.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.MessageFontWeightKey)));
        style.Setters.Add(new Setter(StickyNoteControl.CaptionFontFamilyProperty, new FontFamily("Segoe UI,Arial")));
        style.Setters.Add(new Setter(StickyNoteControl.CaptionFontSizeProperty, CaptionFontPoints));
        style.Setters.Add(new Setter(StickyNoteControl.CaptionFontStyleProperty, new DynamicResourceExtension(SystemFonts.MessageFontStyleKey)));
        style.Setters.Add(new Setter(StickyNoteControl.CaptionFontWeightProperty, new DynamicResourceExtension(SystemFonts.MessageFontWeightKey)));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(NoteBorderThickness)));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, new SolidColorBrush(GreenColor(NoteBorderColor))));
        style.Setters.Add(new Setter(Control.BackgroundProperty, CreateNoteBackground()));
        style.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(Key(StickyNoteIconTemplateId))));
        style.Triggers.Add(CreateExpandedTrigger(StickyNoteType.Ink, StickyNoteExpandedInkTemplateId));
        style.Triggers.Add(CreateExpandedTrigger(StickyNoteType.Text, StickyNoteExpandedTextTemplateId));
        style.Triggers.Add(
            CreateTrigger(
                StickyNoteControl.IsExpandedProperty,
                true,
                new Setter(FrameworkElement.WidthProperty, ExpandedWidth),
                new Setter(FrameworkElement.HeightProperty, ExpandedHeight),
                new Setter(FrameworkElement.MinWidthProperty, ExpandedMinWidth),
                new Setter(FrameworkElement.MinHeightProperty, ExpandedMinHeight)));
        style.Triggers.Add(CreateTrigger(StickyNoteControl.IsActiveProperty, false, new Setter(Control.BackgroundProperty, new SolidColorBrush(GreenColor("#FFE1F5E1")))));
        return Seal(style);
    }

    /// <summary>Creates the trigger that gives an expanded note of a type the template of the type.</summary>
    /// <param name="type">The type of the note.</param>
    /// <param name="templateId">The identifier of the template.</param>
    /// <returns>The trigger.</returns>
    private static MultiTrigger CreateExpandedTrigger(StickyNoteType type, string templateId)
    {
        var trigger = new MultiTrigger();
        trigger.Conditions.Add(new(StickyNoteControl.IsExpandedProperty, true));
        trigger.Conditions.Add(new(StickyNoteControl.StickyNoteTypeProperty, type));
        trigger.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(Key(templateId))));
        return trigger;
    }

    /// <summary>Creates the background of a sticky note: a green gradient that WPF draws as a rotated rectangle.</summary>
    /// <returns>The frozen brush.</returns>
    private static DrawingBrush CreateNoteBackground()
    {
        var fill = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = NoteGradientEnd, MappingMode = BrushMappingMode.Absolute };
        fill.GradientStops.Add(new(GreenColor("#FFD3F4D3"), 0));
        fill.GradientStops.Add(new(GreenColor("#FFAFEBAF"), 1));
        var brush = new DrawingBrush(new GeometryDrawing(fill, null, new RectangleGeometry(NoteBackgroundRectangle)));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a color from its notation.</summary>
    /// <param name="notation">The color as a hexadecimal number behind a number sign.</param>
    /// <returns>The color.</returns>
    private static Color GreenColor(string notation) => (Color)ColorConverter.ConvertFromString(notation)!;

    /// <summary>Creates the template of a sticky note that is shown as a small icon: a button that expands the note.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateStickyIconTemplate()
    {
        var icon = new FrameworkElementFactory(typeof(Button), IconButtonName);
        icon.SetValue(FrameworkElement.WidthProperty, CollapsedSize);
        icon.SetValue(FrameworkElement.HeightProperty, CollapsedSize);
        icon.SetValue(FrameworkElement.StyleProperty, new DynamicResourceExtension(StickyButtonKey));
        icon.SetValue(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(StickyIconFocusKey));
        icon.SetValue(Control.BackgroundProperty, Brushes.Transparent);
        icon.SetValue(Control.ForegroundProperty, CreateNoteIconBrush());
        var canvas = new FrameworkElementFactory(typeof(Canvas));
        canvas.AppendChild(icon);
        var template = new ControlTemplate(typeof(StickyNoteControl)) { VisualTree = canvas };
        var idle = new MultiTrigger();
        idle.Conditions.Add(new(StickyNoteControl.IsMouseOverAnchorProperty, false));
        idle.Conditions.Add(new(UIElement.IsMouseOverProperty, false));
        idle.Conditions.Add(new(UIElement.IsKeyboardFocusWithinProperty, false));
        idle.Setters.Add(new Setter(FrameworkElement.WidthProperty, IdleIconWidth, IconButtonName));
        idle.Setters.Add(new Setter(FrameworkElement.HeightProperty, IdleIconHeight, IconButtonName));
        idle.Setters.Add(new Setter(Control.BorderBrushProperty, new SolidColorBrush(GreenColor(NoteBorderColor)), IconButtonName));
        idle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1), IconButtonName));
        idle.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.Transparent, IconButtonName));
        idle.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(GreenColor("#FFD5FFD5")), IconButtonName));
        idle.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null, IconButtonName));
        template.Triggers.Add(idle);
        return Seal(template);
    }

    /// <summary>Creates the picture on the icon of a collapsed sticky note: a green page with three lines of text.</summary>
    /// <returns>The frozen brush.</returns>
    private static DrawingBrush CreateNoteIconBrush()
    {
        var fill = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1) };
        fill.GradientStops.Add(new(GreenColor("#FFB7FFB7"), 0));
        fill.GradientStops.Add(new(GreenColor("#FF8FD78F"), 1));
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(fill, new Pen(new SolidColorBrush(GreenColor(NoteBorderColor)), 1), Geometry.Parse("M 0,0 L 15,0 L 15,15 L 0,15 L 0,0 Z")));
        foreach (var line in (string[])["M 3,5 L 12,5", "M 3,8 L 12,8", "M 3,11 L 12,11"])
        {
            group.Children.Add(new GeometryDrawing(null, new Pen(new SolidColorBrush(GreenColor("#FF32A12F")), 1), Geometry.Parse(line)));
        }

        var brush = new DrawingBrush(group) { AlignmentX = AlignmentX.Center, AlignmentY = AlignmentY.Center, TileMode = TileMode.None, Stretch = Stretch.None };
        brush.Freeze();
        return brush;
    }
}
