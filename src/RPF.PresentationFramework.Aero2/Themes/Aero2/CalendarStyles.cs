// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>The styles of the Aero2 theme dictionary for <see cref="Calendar"/>, <see cref="CalendarItem"/>, <see cref="CalendarDayButton"/> and <see cref="CalendarButton"/>.</summary>
internal static class CalendarStyles
{
    /// <summary>The name of the root panel of the calendar template.</summary>
    internal const string CalendarRootName = "PART_Root";

    /// <summary>The name of the calendar item of the calendar template.</summary>
    internal const string CalendarItemName = "PART_CalendarItem";

    /// <summary>The name of the root grid of the calendar item template.</summary>
    internal const string ItemRootName = "PART_Root";

    /// <summary>The name of the button that moves to the previous page.</summary>
    internal const string PreviousButtonName = "PART_PreviousButton";

    /// <summary>The name of the button that moves to the next page.</summary>
    internal const string NextButtonName = "PART_NextButton";

    /// <summary>The name of the button that shows the title of the page and changes the mode.</summary>
    internal const string HeaderButtonName = "PART_HeaderButton";

    /// <summary>The name of the grid of the days of a month.</summary>
    internal const string MonthViewName = "PART_MonthView";

    /// <summary>The name of the grid of the months of a year or the years of a decade.</summary>
    internal const string YearViewName = "PART_YearView";

    /// <summary>The name of the visual that covers a disabled calendar item.</summary>
    internal const string DisabledVisualName = "PART_DisabledVisual";

    /// <summary>The name of the presenter of a day or of the content of a calendar button.</summary>
    internal const string NormalTextName = "NormalText";

    /// <summary>The name of the group of the selection states.</summary>
    internal const string SelectionStates = "SelectionStates";

    /// <summary>The name of the group of the active states.</summary>
    internal const string ActiveStates = "ActiveStates";

    /// <summary>The name of the group of the focus states of the buttons of a calendar.</summary>
    internal const string FocusStates = "CalendarButtonFocusStates";

    /// <summary>The name of the rectangle that shows a selected day or period.</summary>
    internal const string SelectedBackgroundName = "SelectedBackground";

    /// <summary>The name of the rectangle that shows the focus of a day.</summary>
    internal const string DayFocusVisualName = "DayButtonFocusVisual";

    /// <summary>The name of the rectangle that shows the focus of a period.</summary>
    internal const string PeriodFocusVisualName = "CalendarButtonFocusVisual";

    /// <summary>The name of the rectangle that highlights a day.</summary>
    internal const string HighlightBackgroundName = "HighlightBackground";

    /// <summary>The name of the path that shows a blacked out day.</summary>
    internal const string BlackoutName = "Blackout";

    /// <summary>The name of the rectangle that shows today.</summary>
    internal const string TodayBackgroundName = "TodayBackground";

    /// <summary>The name of the rectangle that highlights a calendar button.</summary>
    internal const string ButtonBackgroundName = "Background";

    /// <summary>The name of the path of the arrow of the previous and next buttons.</summary>
    private const string ArrowName = "path";

    /// <summary>The name of the presenter of the header button.</summary>
    private const string HeaderContentName = "buttonContent";

    /// <summary>The text color of the calendar.</summary>
    private const string TextColor = "#FF333333";

    /// <summary>The text color of the days and periods that are not displayed.</summary>
    private const string InactiveColor = "#FF777777";

    /// <summary>The color of the mouse over state of the arrows and the header.</summary>
    private const string HotColor = "#FF73A9D8";

    /// <summary>The color of the focus visual of the days and periods.</summary>
    private const string FocusColor = "#FF45D6FA";

    /// <summary>The color that covers a disabled calendar item.</summary>
    private const string DisabledColor = "#A5FFFFFF";

    /// <summary>The color of the background of a selected or highlighted day or period.</summary>
    private const string SelectedColor = "#FFBADDE9";

    /// <summary>The generated duration of the transitions of the common states.</summary>
    private const string CommonDuration = "0:0:0.1";

    /// <summary>The generated duration of the transitions of the other states.</summary>
    private const string NoDuration = "0";

    /// <summary>The geometry of the arrow of the previous button.</summary>
    private const string PreviousArrow = "M288.75,232.25 L288.75,240.625 L283,236.625 z";

    /// <summary>The geometry of the arrow of the next button.</summary>
    private const string NextArrow = "M282.875,231.875 L282.875,240.375 L288.625,236 z";

    /// <summary>The first part of the geometry of the cross of a blacked out day.</summary>
    private const string BlackoutCross = "M8.1772461,11.029181 L10.433105,11.029181 L11.700684,12.801641 L12.973633,11.029181 L15.191895,11.029181 L12.844727,13.999395 ";

    /// <summary>The second part of the geometry of the cross of a blacked out day.</summary>
    private const string BlackoutCrossEnd = "L15.21875,17.060919 L12.962891,17.060919 L11.673828,15.256231 L10.352539,17.060919 L8.1396484,17.060919 L10.519043,14.042364 z";

    /// <summary>The number of rows of the month view.</summary>
    private const int MonthRows = 7;

    /// <summary>The number of columns of the month view.</summary>
    private const int MonthColumns = 7;

    /// <summary>The number of rows of the year view.</summary>
    private const int YearRows = 3;

    /// <summary>The number of columns of the year view.</summary>
    private const int YearColumns = 4;

    /// <summary>The number of columns of the header row of the calendar item.</summary>
    private const int HeaderColumns = 3;

    /// <summary>The column of the header button.</summary>
    private const int HeaderColumn = 1;

    /// <summary>The column of the next button.</summary>
    private const int NextColumn = 2;

    /// <summary>The opacity of the highlight of a hovered or pressed day.</summary>
    private const double HighlightOpacity = 0.5;

    /// <summary>The opacity of a selected day or period.</summary>
    private const double SelectedOpacity = 0.75;

    /// <summary>The opacity of the text of a disabled day.</summary>
    private const double DisabledTextOpacity = 0.35;

    /// <summary>The opacity of the cross of a blacked out day.</summary>
    private const double BlackoutOpacity = 0.2;

    /// <summary>The opacity of a disabled arrow or header.</summary>
    private const double DisabledOpacity = 0.5;

    /// <summary>The corner radius of the rectangles of the days and periods.</summary>
    private const double DayRadius = 1;

    /// <summary>The corner radius of the cover of a disabled calendar item.</summary>
    private const double CoverRadius = 2;

    /// <summary>The height of the previous and next buttons.</summary>
    private const double NavigationHeight = 20;

    /// <summary>The width of the previous and next buttons.</summary>
    private const double NavigationWidth = 28;

    /// <summary>The width of the arrow of the previous and next buttons.</summary>
    private const double ArrowWidth = 6;

    /// <summary>The height of the arrow of the previous and next buttons.</summary>
    private const double ArrowHeight = 10;

    /// <summary>The font size of the header button.</summary>
    private const double HeaderFontSize = 10.5;

    /// <summary>The minimum size of a day button.</summary>
    private const double DayMinimum = 5;

    /// <summary>The font size of the day and period buttons.</summary>
    private const double DayFontSize = 10;

    /// <summary>The minimum width of a calendar button.</summary>
    private const double PeriodMinWidth = 40;

    /// <summary>The minimum height of a calendar button.</summary>
    private const double PeriodMinHeight = 42;

    /// <summary>The font size of the day titles.</summary>
    private const double TitleFontSize = 9.5;

    /// <summary>The thickness of the white inner border of the calendar item.</summary>
    private const double InnerBorderThickness = 2;

    /// <summary>The center of the render transform origin of the blackout.</summary>
    private const double Center = 0.5;

    /// <summary>The margin of the blackout cross.</summary>
    private const double BlackoutMargin = 3;

    /// <summary>The fixed 1 of margins, thicknesses and the corner radius.</summary>
    private const double One = 1;

    /// <summary>The star length of the second row of the calendar item.</summary>
    private static readonly GridLength StarLength = new(1, GridUnitType.Star);

    /// <summary>Adds the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(typeof(Calendar), CreateCalendarStyle());
        dictionary.Add(typeof(CalendarItem), CreateItemStyle());
        dictionary.Add(typeof(CalendarDayButton), CreateDayButtonStyle());
        dictionary.Add(typeof(CalendarButton), CreateButtonStyle());
    }

    /// <summary>Creates the style of a calendar: its colors and a stack panel that holds the calendar item.</summary>
    /// <returns>The style.</returns>
    private static Style CreateCalendarStyle()
    {
        var item = new FrameworkElementFactory(typeof(CalendarItem), CalendarItemName);
        ThemeParts.TemplateBind(item, FrameworkElement.StyleProperty, Calendar.CalendarItemStyleProperty);
        ThemeParts.TemplateBind(item, Control.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(item, Control.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(item, Control.BorderThicknessProperty, Control.BorderThicknessProperty);
        var root = new FrameworkElementFactory(typeof(StackPanel), CalendarRootName);
        root.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        root.AppendChild(item);
        var style = new Style(typeof(Calendar));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.CreateBrush(TextColor)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, ThemeParts.CreateStopsGradient("0.5,0", "0.5,1", "#FFE4EAF0 0; #FFECF0F4 0.16; #FFFCFCFD 0.16; #FFFFFFFF 1")));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeParts.CreateStopsGradient("0.5,0", "0.5,1", "#FFA3AEB9 0; #FF8399A9 0.375; #FF718597 0.375; #FF617584 1")));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(One)));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Calendar)) { VisualTree = root }));
        return style;
    }

    /// <summary>Creates the style of a calendar item: the margin and the template of the page.</summary>
    /// <returns>The style.</returns>
    private static Style CreateItemStyle()
    {
        var style = new Style(typeof(CalendarItem));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("0,3,0,3")));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateItemTemplate()));
        return style;
    }

    /// <summary>Creates the data template of the title of a day of the week, which shows the name that the item gives it as its data.</summary>
    /// <returns>The data template.</returns>
    private static DataTemplate CreateDayTitleTemplate()
    {
        var title = new FrameworkElementFactory(typeof(TextBlock));
        title.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold);
        title.SetValue(TextBlock.FontFamilyProperty, new FontFamily("Verdana"));
        title.SetValue(TextBlock.FontSizeProperty, TitleFontSize);
        title.SetValue(TextBlock.ForegroundProperty, ThemeParts.CreateBrush(TextColor));
        title.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        title.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding());
        title.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("0,6,0,6"));
        title.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        return new() { VisualTree = title };
    }

    /// <summary>Creates the template of a calendar item: the border, the row of the buttons, the month and year views and the cover of a disabled item.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateItemTemplate()
    {
        var content = new FrameworkElementFactory(typeof(Grid));
        content.AppendChild(CreateDefinition(typeof(RowDefinition), GridLength.Auto));
        content.AppendChild(CreateDefinition(typeof(RowDefinition), StarLength));
        for (var column = 0; column < HeaderColumns; column++)
        {
            content.AppendChild(CreateDefinition(typeof(ColumnDefinition), GridLength.Auto));
        }

        content.AppendChild(CreatePreviousButton());
        content.AppendChild(CreateHeaderButton());
        content.AppendChild(CreateNextButton());
        content.AppendChild(CreateView(MonthViewName, "6,-1,6,6", Visibility.Visible, MonthRows, MonthColumns));
        content.AppendChild(CreateView(YearViewName, "6,-3,7,6", Visibility.Hidden, YearRows, YearColumns));
        var inner = new FrameworkElementFactory(typeof(Border));
        inner.SetValue(Border.CornerRadiusProperty, new CornerRadius(One));
        inner.SetValue(Border.BorderBrushProperty, Brushes.White);
        inner.SetValue(Border.BorderThicknessProperty, new Thickness(InnerBorderThickness));
        inner.AppendChild(content);
        var outer = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(outer, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(outer, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(outer, Border.BackgroundProperty, Control.BackgroundProperty);
        outer.SetValue(Border.CornerRadiusProperty, new CornerRadius(One));
        outer.AppendChild(inner);
        var cover = new FrameworkElementFactory(typeof(Rectangle), DisabledVisualName);
        cover.SetValue(UIElement.OpacityProperty, 0.0);
        cover.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        cover.SetValue(Shape.StretchProperty, Stretch.Fill);
        cover.SetValue(Shape.StrokeThicknessProperty, One);
        cover.SetValue(Rectangle.RadiusXProperty, CoverRadius);
        cover.SetValue(Rectangle.RadiusYProperty, CoverRadius);
        cover.SetValue(Shape.StrokeProperty, ThemeParts.CreateBrush(DisabledColor));
        cover.SetValue(Shape.FillProperty, ThemeParts.CreateBrush(DisabledColor));
        var root = new FrameworkElementFactory(typeof(Grid), ItemRootName);
        root.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeStates.Groups(CreateItemGroups));
        root.AppendChild(outer);
        root.AppendChild(cover);
        var template = new ControlTemplate(typeof(CalendarItem)) { VisualTree = root };
        template.Resources.Add(CalendarItem.DayTitleTemplateResourceKey, CreateDayTitleTemplate());
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(UIElement.VisibilityProperty, Visibility.Visible, DisabledVisualName)));
        template.Triggers.Add(CreateModeTrigger(CalendarMode.Year));
        template.Triggers.Add(CreateModeTrigger(CalendarMode.Decade));
        return template;
    }

    /// <summary>Creates the state groups of a calendar item: it covers itself while it is disabled.</summary>
    /// <returns>The groups.</returns>
    private static VisualStateGroup[] CreateItemGroups() =>
    [
        ThemeStates.Group(
            ThemeStates.CommonStates,
            null,
            ThemeStates.State(ThemeStates.Normal),
            ThemeStates.State(ThemeStates.Disabled, ThemeStates.DoubleTo(DisabledVisualName, UIElement.OpacityProperty, One))),
    ];

    /// <summary>Creates the trigger that shows the year view instead of the month view while the calendar is in a mode that shows years.</summary>
    /// <param name="mode">The display mode of the calendar.</param>
    /// <returns>The trigger.</returns>
    private static DataTrigger CreateModeTrigger(CalendarMode mode)
    {
        var trigger = new DataTrigger { Binding = ThemeParts.CreateAncestorBinding(typeof(Calendar), Calendar.DisplayModeProperty), Value = mode };
        trigger.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Hidden, MonthViewName));
        trigger.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, YearViewName));
        return trigger;
    }

    /// <summary>Creates a row or column definition.</summary>
    /// <param name="type">The type of the definition.</param>
    /// <param name="size">The height or width.</param>
    /// <returns>The factory of the definition.</returns>
    private static FrameworkElementFactory CreateDefinition(Type type, GridLength size)
    {
        var definition = new FrameworkElementFactory(type);
        definition.SetValue(type == typeof(RowDefinition) ? RowDefinition.HeightProperty : ColumnDefinition.WidthProperty, size);
        return definition;
    }

    /// <summary>Creates the grid of the month view or the year view, which holds the rows and columns of the cells that the item adds.</summary>
    /// <param name="name">The name of the grid.</param>
    /// <param name="margin">The margin in XAML notation.</param>
    /// <param name="visibility">The initial visibility.</param>
    /// <param name="rows">The number of rows.</param>
    /// <param name="columns">The number of columns.</param>
    /// <returns>The factory of the grid.</returns>
    private static FrameworkElementFactory CreateView(string name, string margin, Visibility visibility, int rows, int columns)
    {
        var view = new FrameworkElementFactory(typeof(Grid), name);
        view.SetValue(Grid.RowProperty, 1);
        view.SetValue(Grid.ColumnSpanProperty, HeaderColumns);
        view.SetValue(UIElement.VisibilityProperty, visibility);
        view.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(margin));
        view.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        for (var row = 0; row < rows; row++)
        {
            view.AppendChild(CreateDefinition(typeof(RowDefinition), GridLength.Auto));
        }

        for (var column = 0; column < columns; column++)
        {
            view.AppendChild(CreateDefinition(typeof(ColumnDefinition), GridLength.Auto));
        }

        return view;
    }

    /// <summary>Creates a button of the header row of the calendar item.</summary>
    /// <param name="name">The name of the part.</param>
    /// <param name="column">The column of the button.</param>
    /// <param name="template">The template of the button.</param>
    /// <returns>The factory of the button.</returns>
    private static FrameworkElementFactory CreateHeaderRowButton(string name, int column, ControlTemplate template)
    {
        var button = new FrameworkElementFactory(typeof(Button), name);
        button.SetValue(Grid.RowProperty, 0);
        button.SetValue(Grid.ColumnProperty, column);
        button.SetValue(Control.TemplateProperty, template);
        button.SetValue(UIElement.FocusableProperty, false);
        return button;
    }

    /// <summary>Creates the button that moves to the previous page.</summary>
    /// <returns>The factory of the button.</returns>
    private static FrameworkElementFactory CreatePreviousButton()
    {
        var button = CreateHeaderRowButton(PreviousButtonName, 0, CreateArrowTemplate(PreviousArrow, "14,-6,0,0", HorizontalAlignment.Left));
        button.SetValue(FrameworkElement.HeightProperty, NavigationHeight);
        button.SetValue(FrameworkElement.WidthProperty, NavigationWidth);
        button.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        return button;
    }

    /// <summary>Creates the button that moves to the next page.</summary>
    /// <returns>The factory of the button.</returns>
    private static FrameworkElementFactory CreateNextButton()
    {
        var button = CreateHeaderRowButton(NextButtonName, NextColumn, CreateArrowTemplate(NextArrow, "0,-6,14,0", HorizontalAlignment.Right));
        button.SetValue(FrameworkElement.HeightProperty, NavigationHeight);
        button.SetValue(FrameworkElement.WidthProperty, NavigationWidth);
        button.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        return button;
    }

    /// <summary>Creates the button that shows the title of the page and changes the mode.</summary>
    /// <returns>The factory of the button.</returns>
    private static FrameworkElementFactory CreateHeaderButton()
    {
        var button = CreateHeaderRowButton(HeaderButtonName, HeaderColumn, CreateHeaderTemplate());
        button.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        button.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        button.SetValue(Control.FontWeightProperty, FontWeights.Bold);
        button.SetValue(Control.FontSizeProperty, HeaderFontSize);
        return button;
    }

    /// <summary>Creates the template of the previous or next button: an arrow over a faint background that turns light blue under the mouse.</summary>
    /// <param name="data">The geometry of the arrow.</param>
    /// <param name="margin">The margin of the arrow in XAML notation.</param>
    /// <param name="alignment">The horizontal alignment of the arrow.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateArrowTemplate(string data, string margin, HorizontalAlignment alignment)
    {
        var arrow = new FrameworkElementFactory(typeof(ShapePath), ArrowName);
        arrow.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(margin));
        arrow.SetValue(FrameworkElement.HeightProperty, ArrowHeight);
        arrow.SetValue(FrameworkElement.WidthProperty, ArrowWidth);
        arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        arrow.SetValue(FrameworkElement.HorizontalAlignmentProperty, alignment);
        arrow.SetValue(Shape.StretchProperty, Stretch.Fill);
        arrow.SetValue(ShapePath.DataProperty, ThemeParts.CreateGeometry(data));
        arrow.SetValue(Shape.FillProperty, ThemeStates.FreshBrush(TextColor));
        var holder = new FrameworkElementFactory(typeof(Grid));
        holder.AppendChild(arrow);
        var backdrop = new FrameworkElementFactory(typeof(Rectangle));
        backdrop.SetValue(Shape.FillProperty, ThemeParts.CreateBrush("#11E5EBF1"));
        backdrop.SetValue(Shape.StretchProperty, Stretch.Fill);
        backdrop.SetValue(UIElement.OpacityProperty, 1.0);
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(FrameworkElement.CursorProperty, Cursors.Hand);
        root.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeStates.Groups(CreateArrowGroups));
        root.AppendChild(backdrop);
        root.AppendChild(holder);
        return new(typeof(Button)) { VisualTree = root };
    }

    /// <summary>Creates the state groups of the previous and next buttons.</summary>
    /// <returns>The groups.</returns>
    private static VisualStateGroup[] CreateArrowGroups() =>
    [
        ThemeStates.Group(
            ThemeStates.CommonStates,
            null,
            ThemeStates.State(ThemeStates.Normal),
            ThemeStates.State(ThemeStates.MouseOver, ThemeStates.FillColor(ArrowName, HotColor)),
            ThemeStates.State(
                ThemeStates.Disabled,
                ThemeStates.DoubleTo(ArrowName, new PropertyPath("(0).(1)", Shape.FillProperty, Brush.OpacityProperty), DisabledOpacity))),
    ];

    /// <summary>Creates the template of the header button: its content, which turns light blue under the mouse.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateHeaderTemplate()
    {
        var content = new FrameworkElementFactory(typeof(ContentPresenter), HeaderContentName);
        ThemeParts.TemplateBind(content, ContentPresenter.ContentProperty, ContentControl.ContentProperty);
        ThemeParts.TemplateBind(content, ContentPresenter.ContentTemplateProperty, ContentControl.ContentTemplateProperty);
        content.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("1,4,1,9"));
        ThemeParts.TemplateBind(content, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(content, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        content.SetValue(TextElement.ForegroundProperty, ThemeStates.FreshBrush(TextColor));
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(FrameworkElement.CursorProperty, Cursors.Hand);
        root.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeStates.Groups(CreateHeaderGroups));
        root.AppendChild(content);
        return new(typeof(Button)) { VisualTree = root };
    }

    /// <summary>Creates the state groups of the header button.</summary>
    /// <returns>The groups.</returns>
    private static VisualStateGroup[] CreateHeaderGroups() =>
    [
        ThemeStates.Group(
            ThemeStates.CommonStates,
            null,
            ThemeStates.State(ThemeStates.Normal),
            ThemeStates.State(ThemeStates.MouseOver, ThemeStates.TextColor(HeaderContentName, HotColor)),
            ThemeStates.State(ThemeStates.Disabled, ThemeStates.DoubleTo(HeaderContentName, UIElement.OpacityProperty, DisabledOpacity))),
    ];

    /// <summary>Creates a rounded rectangle that is invisible until a state shows it.</summary>
    /// <param name="name">The name of the rectangle.</param>
    /// <param name="fill">The fill, or null when the fill is the background of the control.</param>
    /// <returns>The factory of the rectangle.</returns>
    private static FrameworkElementFactory CreateBackdrop(string name, string? fill)
    {
        var rectangle = new FrameworkElementFactory(typeof(Rectangle), name);
        rectangle.SetValue(Rectangle.RadiusXProperty, DayRadius);
        rectangle.SetValue(Rectangle.RadiusYProperty, DayRadius);
        rectangle.SetValue(UIElement.OpacityProperty, 0.0);
        if (fill is null)
        {
            ThemeParts.TemplateBind(rectangle, Shape.FillProperty, Control.BackgroundProperty);
        }
        else
        {
            rectangle.SetValue(Shape.FillProperty, ThemeParts.CreateBrush(fill));
        }

        return rectangle;
    }

    /// <summary>Creates the rectangle that shows the focus of a day or a period.</summary>
    /// <param name="name">The name of the rectangle.</param>
    /// <returns>The factory of the rectangle.</returns>
    private static FrameworkElementFactory CreateFocusVisual(string name)
    {
        var rectangle = new FrameworkElementFactory(typeof(Rectangle), name);
        rectangle.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        rectangle.SetValue(UIElement.IsHitTestVisibleProperty, false);
        rectangle.SetValue(Rectangle.RadiusXProperty, DayRadius);
        rectangle.SetValue(Rectangle.RadiusYProperty, DayRadius);
        rectangle.SetValue(Shape.StrokeProperty, ThemeParts.CreateBrush(FocusColor));
        return rectangle;
    }

    /// <summary>Creates the presenter of the content of a day or a period, with the text foreground that the states change.</summary>
    /// <param name="margin">The margin in XAML notation.</param>
    /// <returns>The factory of the presenter.</returns>
    private static FrameworkElementFactory CreateNormalText(string margin)
    {
        var text = new FrameworkElementFactory(typeof(ContentPresenter), NormalTextName);
        ThemeParts.TemplateBind(text, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(text, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        text.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(margin));
        text.SetValue(TextElement.ForegroundProperty, ThemeStates.FreshBrush(TextColor));
        return text;
    }

    /// <summary>Creates the group of the selection states: a selected day or period shows its selected background.</summary>
    /// <returns>The group.</returns>
    private static VisualStateGroup CreateSelectionGroup() => ThemeStates.Group(
        SelectionStates,
        NoDuration,
        ThemeStates.State(VisualStates.StateUnselected),
        ThemeStates.State(VisualStates.StateSelected, ThemeStates.DoubleTo(SelectedBackgroundName, UIElement.OpacityProperty, SelectedOpacity)));

    /// <summary>Creates the group of the active states: a day or period that is not displayed has gray text.</summary>
    /// <returns>The group.</returns>
    private static VisualStateGroup CreateActiveGroup() => ThemeStates.Group(
        ActiveStates,
        NoDuration,
        ThemeStates.State(VisualStates.StateActive),
        ThemeStates.State(VisualStates.StateInactive, ThemeStates.TextColor(NormalTextName, InactiveColor)));

    /// <summary>Creates the group of the focus states: the focus visual is shown while the keyboard focus is in the button.</summary>
    /// <param name="visualName">The name of the focus visual.</param>
    /// <returns>The group.</returns>
    private static VisualStateGroup CreateFocusGroup(string visualName) => ThemeStates.Group(
        FocusStates,
        NoDuration,
        ThemeStates.State(VisualStates.StateCalendarButtonFocused, ThemeStates.VisibilityTo(visualName, Visibility.Visible)),
        ThemeStates.State(VisualStates.StateCalendarButtonUnfocused, ThemeStates.VisibilityTo(visualName, Visibility.Collapsed)));

    /// <summary>Creates the style of a day button: its sizes and the template of a day.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDayButtonStyle()
    {
        var style = new Style(typeof(CalendarDayButton));
        style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, DayMinimum));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, DayMinimum));
        style.Setters.Add(new Setter(Control.FontSizeProperty, DayFontSize));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateDayTemplate()));
        return style;
    }

    /// <summary>Creates the template of a day: the backgrounds of today, a selection and the mouse, the content, the blackout cross and the focus visual.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDayTemplate()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        var blackout = new FrameworkElementFactory(typeof(ShapePath), BlackoutName);
        blackout.SetValue(UIElement.OpacityProperty, 0.0);
        blackout.SetValue(FrameworkElement.MarginProperty, new Thickness(BlackoutMargin));
        blackout.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        blackout.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        blackout.SetValue(UIElement.RenderTransformOriginProperty, new Point(Center, Center));
        blackout.SetValue(Shape.FillProperty, Brushes.Black);
        blackout.SetValue(Shape.StretchProperty, Stretch.Fill);
        blackout.SetValue(ShapePath.DataProperty, ThemeParts.CreateGeometry(BlackoutCross + BlackoutCrossEnd));
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeStates.Groups(CreateDayGroups));
        root.AppendChild(CreateBackdrop(TodayBackgroundName, "#FFAAAAAA"));
        root.AppendChild(CreateBackdrop(SelectedBackgroundName, SelectedColor));
        root.AppendChild(border);
        root.AppendChild(CreateBackdrop(HighlightBackgroundName, SelectedColor));
        root.AppendChild(CreateNormalText("5,1,5,1"));
        root.AppendChild(blackout);
        root.AppendChild(CreateFocusVisual(DayFocusVisualName));
        return new(typeof(CalendarDayButton)) { VisualTree = root };
    }

    /// <summary>Creates the state groups of a day.</summary>
    /// <returns>The groups.</returns>
    private static VisualStateGroup[] CreateDayGroups() =>
    [
        ThemeStates.Group(
            ThemeStates.CommonStates,
            CommonDuration,
            ThemeStates.State(ThemeStates.Normal),
            ThemeStates.State(ThemeStates.MouseOver, ThemeStates.DoubleTo(HighlightBackgroundName, UIElement.OpacityProperty, HighlightOpacity)),
            ThemeStates.State(ThemeStates.Pressed, ThemeStates.DoubleTo(HighlightBackgroundName, UIElement.OpacityProperty, HighlightOpacity)),
            ThemeStates.State(
                ThemeStates.Disabled,
                ThemeStates.DoubleTo(HighlightBackgroundName, UIElement.OpacityProperty, 0),
                ThemeStates.DoubleTo(NormalTextName, UIElement.OpacityProperty, DisabledTextOpacity))),
        CreateSelectionGroup(),
        CreateFocusGroup(DayFocusVisualName),
        CreateActiveGroup(),
        ThemeStates.Group(
            "DayStates",
            NoDuration,
            ThemeStates.State(VisualStates.StateRegularDay),
            ThemeStates.State(
                VisualStates.StateToday,
                ThemeStates.DoubleTo(TodayBackgroundName, UIElement.OpacityProperty, One),
                ThemeStates.TextColor(NormalTextName, "#FFFFFFFF"))),
        ThemeStates.Group(
            "BlackoutDayStates",
            NoDuration,
            ThemeStates.State(VisualStates.StateNormalDay),
            ThemeStates.State(VisualStates.StateBlackoutDay, ThemeStates.DoubleTo(BlackoutName, UIElement.OpacityProperty, BlackoutOpacity))),
    ];

    /// <summary>Creates the style of a calendar button, which shows a month of a year or a year of a decade.</summary>
    /// <returns>The style.</returns>
    private static Style CreateButtonStyle()
    {
        var style = new Style(typeof(CalendarButton));
        style.Setters.Add(new Setter(Control.BackgroundProperty, ThemeParts.CreateBrush(SelectedColor)));
        style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, PeriodMinWidth));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, PeriodMinHeight));
        style.Setters.Add(new Setter(Control.FontSizeProperty, DayFontSize));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateButtonTemplate()));
        return style;
    }

    /// <summary>Creates the template of a calendar button: the backgrounds of a selection and the mouse, the content and the focus visual.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateButtonTemplate()
    {
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeStates.Groups(CreateButtonGroups));
        root.AppendChild(CreateBackdrop(SelectedBackgroundName, null));
        root.AppendChild(CreateBackdrop(ButtonBackgroundName, null));
        root.AppendChild(CreateNormalText("1,0,1,1"));
        root.AppendChild(CreateFocusVisual(PeriodFocusVisualName));
        var template = new ControlTemplate(typeof(CalendarButton)) { VisualTree = root };
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsFocusedProperty, true, new Setter(UIElement.VisibilityProperty, Visibility.Visible, PeriodFocusVisualName)));
        return template;
    }

    /// <summary>Creates the state groups of a calendar button.</summary>
    /// <returns>The groups.</returns>
    private static VisualStateGroup[] CreateButtonGroups() =>
    [
        ThemeStates.Group(
            ThemeStates.CommonStates,
            CommonDuration,
            ThemeStates.State(ThemeStates.Normal),
            ThemeStates.State(ThemeStates.MouseOver, ThemeStates.DoubleTo(ButtonBackgroundName, UIElement.OpacityProperty, DisabledOpacity)),
            ThemeStates.State(ThemeStates.Pressed, ThemeStates.DoubleTo(ButtonBackgroundName, UIElement.OpacityProperty, DisabledOpacity))),
        CreateSelectionGroup(),
        CreateActiveGroup(),
        CreateFocusGroup(PeriodFocusVisualName),
    ];
}
