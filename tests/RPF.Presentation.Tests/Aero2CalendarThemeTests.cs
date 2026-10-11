// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Globalization;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Calendar = System.Windows.Controls.Calendar;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of <see cref="Calendar"/>, <see cref="CalendarItem"/>, <see cref="CalendarDayButton"/> and <see cref="CalendarButton"/> from the
/// Aero2 theme dictionary and the template parts the controls use: the trees, the values, the visual states and the drawing.
/// </summary>
[TUnit.Core.Executors.TestExecutor<CalendarPresentationTestExecutor>]
[NotInParallel]
public sealed class Aero2CalendarThemeTests
{
    /// <summary>The number of rows and columns of the month view.</summary>
    private const int MonthGrid = 7;

    /// <summary>The number of day buttons of the month view.</summary>
    private const int DayCount = 42;

    /// <summary>The number of rows of the year view.</summary>
    private const int YearRows = 3;

    /// <summary>The number of columns of the year view.</summary>
    private const int YearColumns = 4;

    /// <summary>The number of buttons of the year view.</summary>
    private const int YearButtons = 12;

    /// <summary>The number of children of the root grid of the item template.</summary>
    private const int ItemRootChildren = 2;

    /// <summary>The number of stops of the gradients of the calendar.</summary>
    private const int GradientStops = 4;

    /// <summary>The number of children of the root of a day template.</summary>
    private const int DayParts = 7;

    /// <summary>The number of state groups of a day.</summary>
    private const int DayGroups = 6;

    /// <summary>The number of state groups of a period button.</summary>
    private const int PeriodGroups = 4;

    /// <summary>The number of children of the root of a period template.</summary>
    private const int PeriodParts = 4;

    /// <summary>The size of the space the calendars are laid out in.</summary>
    private const double LayoutSize = 600;

    /// <summary>The milliseconds a scenario lets pass before it reads an animated value.</summary>
    private const int TickMilliseconds = 100;

    /// <summary>The opacity of a selected day.</summary>
    private const double SelectedOpacity = 0.75;

    /// <summary>The opacity of the cross of a blacked out day.</summary>
    private const double BlackoutOpacity = 0.2;

    /// <summary>The opacity of the text of a disabled day.</summary>
    private const double DisabledTextOpacity = 0.35;

    /// <summary>The opacity of the highlight of a hovered day.</summary>
    private const double HoverOpacity = 0.5;

    /// <summary>The index of the button of 2026 among the buttons of the decade view of 2020 to 2029, whose first button is 2019.</summary>
    private const int DecadeIndex = 7;

    /// <summary>The day of the month that the tests select, unless it is today.</summary>
    private const int FirstDay = 10;

    /// <summary>The day of the month that the tests black out, unless it is today.</summary>
    private const int SecondDay = 20;

    /// <summary>The top and bottom margin of the item.</summary>
    private const double ItemMargin = 3;

    /// <summary>The height of the arrow of the previous and next buttons.</summary>
    private const double ArrowGlyphHeight = 10;

    /// <summary>The top and bottom margin of the titles of the days of the week.</summary>
    private const double TitleMargin = 6;

    /// <summary>The first day that a calendar with a display start shows as available.</summary>
    private const int StartDay = 10;

    /// <summary>The height of the arrow buttons.</summary>
    private const double ArrowHeight = 20;

    /// <summary>The width of the arrow buttons.</summary>
    private const double ArrowWidth = 28;

    /// <summary>The minimum size of a day button.</summary>
    private const double DayMinimum = 5;

    /// <summary>The font size of the days and periods.</summary>
    private const double DayFontSize = 10;

    /// <summary>The minimum width of a period button.</summary>
    private const double PeriodWidth = 40;

    /// <summary>The minimum height of a period button.</summary>
    private const double PeriodHeight = 42;

    /// <summary>The font size of the header button.</summary>
    private const double HeaderFontSize = 10.5;

    /// <summary>The font size of the titles of the days of the week.</summary>
    private const double TitleFontSize = 9.5;

    /// <summary>The name of the group of the selection states.</summary>
    private const string SelectionGroup = "SelectionStates";

    /// <summary>The name of the group of the active states.</summary>
    private const string ActiveGroup = "ActiveStates";

    /// <summary>The name of the group of the day states.</summary>
    private const string DayGroup = "DayStates";

    /// <summary>The name of the group of the blackout states.</summary>
    private const string BlackoutGroup = "BlackoutDayStates";

    /// <summary>The name of the group of the focus states.</summary>
    private const string FocusGroup = "CalendarButtonFocusStates";

    /// <summary>The name of the group of the common states.</summary>
    private const string CommonGroup = "CommonStates";

    /// <summary>The name of the presenter of the text of a day.</summary>
    private const string NormalText = "NormalText";

    /// <summary>The text color of the calendar.</summary>
    private const string TextColor = "#FF333333";

    /// <summary>The name of the cover of a disabled item.</summary>
    private const string DisabledVisualName = "PART_DisabledVisual";

    /// <summary>The name of the grid of the days of a month.</summary>
    private const string MonthViewName = "PART_MonthView";

    /// <summary>The name of the grid of the months of a year or the years of a decade.</summary>
    private const string YearViewName = "PART_YearView";

    /// <summary>The name of the rectangle that shows a selection.</summary>
    private const string SelectedBackgroundName = "SelectedBackground";

    /// <summary>The name of the state of a selection.</summary>
    private const string SelectedState = "Selected";

    /// <summary>The radius of the corners of the cover of an item.</summary>
    private const double CoverRadius = 2;

    /// <summary>The width of the arrow of the previous and next buttons.</summary>
    private const double ArrowGlyphWidth = 6;

    /// <summary>The index of the border among the children of the root of a day template.</summary>
    private const int BorderIndex = 2;

    /// <summary>The index of the highlight among the children of the root of a day template.</summary>
    private const int HighlightIndex = 3;

    /// <summary>The index of the presenter of the text among the children of the root of a day template.</summary>
    private const int TextIndex = 4;

    /// <summary>The distance from the displayed month to the one before it.</summary>
    private const int PreviousMonthOffset = 2;

    /// <summary>A thickness of one on each side.</summary>
    private static readonly Thickness UnitThickness = new(1);

    /// <summary>The margin of the item.</summary>
    private static readonly Thickness ItemThickness = new(0, ItemMargin, 0, ItemMargin);

    /// <summary>The margin of the titles of the days of the week.</summary>
    private static readonly Thickness TitleThickness = new(0, TitleMargin, 0, TitleMargin);

    /// <summary>The margin of the text of a day.</summary>
    private static readonly Thickness DayTextThickness = new(DayMinimum, 1, DayMinimum, 1);

    /// <summary>The margin of the cross of a blacked out day.</summary>
    private static readonly Thickness BlackoutThickness = new(ItemMargin);

    /// <summary>The margin of the text of a period.</summary>
    private static readonly Thickness PeriodTextThickness = new(1, 0, 1, 1);

    /// <summary>A thickness of the minimum size of a day on each side.</summary>
    private static readonly Thickness MinimumThickness = new(DayMinimum);

    /// <summary>The date that the tests display.</summary>
    private static readonly DateTime Display = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);

    /// <summary>The calendar has the theme values and a template of a stack panel around its item, which takes the style and the look of the calendar.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CalendarTemplateIsAStackPanelAroundTheItem()
    {
        var calendar = Aero2ButtonThemeTests.Host(new Calendar { DisplayDate = Display });
        var root = (StackPanel)VisualTreeHelper.GetChild(calendar, 0);
        var item = (CalendarItem)VisualTreeHelper.GetChild(root, 0);
        await Assert.That(DependencyPropertyHelper.GetValueSource(calendar, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(root.Name).IsEqualTo("PART_Root");
        await Assert.That(root.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Center);
        await Assert.That(item.Name).IsEqualTo("PART_CalendarItem");
        await Assert.That(item.Background).IsSameReferenceAs(calendar.Background);
        await Assert.That(item.BorderBrush).IsSameReferenceAs(calendar.BorderBrush);
        await Assert.That(item.BorderThickness).IsEqualTo(calendar.BorderThickness);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(calendar.Foreground)).IsEqualTo(TextColor);
        await Assert.That(calendar.BorderThickness).IsEqualTo(UnitThickness);
        var background = (LinearGradientBrush)calendar.Background!;
        var border = (LinearGradientBrush)calendar.BorderBrush!;
        await Assert.That(background.GradientStops.Count).IsEqualTo(GradientStops);
        await Assert.That(background.GradientStops[1].Color.ToString(CultureInfo.InvariantCulture)).IsEqualTo("#FFECF0F4");
        await Assert.That(border.GradientStops.Count).IsEqualTo(GradientStops);
        await Assert.That(border.GradientStops[0].Color.ToString(CultureInfo.InvariantCulture)).IsEqualTo("#FFA3AEB9");
    }

    /// <summary>A calendar item style that the calendar gets replaces the style of the item, and the item still has the template of the theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemStyleOfTheCalendarFlowsToTheItem()
    {
        var style = new Style(typeof(CalendarItem));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(DayMinimum)));
        var calendar = Aero2ButtonThemeTests.Host(new Calendar { CalendarItemStyle = style });
        var item = Item(calendar);
        await Assert.That(item.Style).IsSameReferenceAs(style);
        await Assert.That(item.Margin).IsEqualTo(MinimumThickness);
        await Assert.That(DependencyPropertyHelper.GetValueSource(item, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
    }

    /// <summary>The item takes the margin of the theme, and its template is a grid of the bordered content and the cover of a disabled item.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemTemplateHasTheCanonicalParts()
    {
        var item = Item(Aero2ButtonThemeTests.Host(new Calendar { DisplayDate = Display }));
        var root = (Grid)VisualTreeHelper.GetChild(item, 0);
        var cover = Aero2ButtonThemeTests.Part<Rectangle>(item, DisabledVisualName);
        var previous = Aero2ButtonThemeTests.Part<Button>(item, "PART_PreviousButton");
        var next = Aero2ButtonThemeTests.Part<Button>(item, "PART_NextButton");
        var header = Aero2ButtonThemeTests.Part<Button>(item, "PART_HeaderButton");
        var month = Aero2ButtonThemeTests.Part<Grid>(item, MonthViewName);
        var year = Aero2ButtonThemeTests.Part<Grid>(item, YearViewName);
        await Assert.That(item.Margin).IsEqualTo(ItemThickness);
        await Assert.That(root.Name).IsEqualTo("PART_Root");
        await Assert.That(VisualTreeHelper.GetChildrenCount(root)).IsEqualTo(ItemRootChildren);
        await Assert.That(VisualTreeHelper.GetChild(root, 1)).IsSameReferenceAs(cover);
        await Assert.That(cover.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(cover.Opacity).IsEqualTo(0.0);
        await Assert.That(cover.RadiusX).IsEqualTo(CoverRadius);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(cover.Fill)).IsEqualTo("#A5FFFFFF");
        await Assert.That(previous.Height).IsEqualTo(ArrowHeight);
        await Assert.That(previous.Width).IsEqualTo(ArrowWidth);
        await Assert.That(previous.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(previous.Focusable).IsFalse();
        await Assert.That(next.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Right);
        await Assert.That(Grid.GetColumn(header)).IsEqualTo(1);
        await Assert.That(header.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(header.FontSize).IsEqualTo(HeaderFontSize);
        await Assert.That(month.RowDefinitions.Count).IsEqualTo(MonthGrid);
        await Assert.That(month.ColumnDefinitions.Count).IsEqualTo(MonthGrid);
        await Assert.That(month.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(year.RowDefinitions.Count).IsEqualTo(YearRows);
        await Assert.That(year.ColumnDefinitions.Count).IsEqualTo(YearColumns);
        await Assert.That(year.Visibility).IsEqualTo(Visibility.Hidden);
        await Assert.That(item.Focusable).IsFalse();
    }

    /// <summary>The previous and next button get a text for accessibility clients, the arrows are paths in the hot color of the template, and the header shows the title of the page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NavigationButtonsHaveArrowsAndTheHeaderShowsTheTitle()
    {
        var item = Item(Aero2ButtonThemeTests.Host(new Calendar { DisplayDate = Display }));
        var previous = Aero2ButtonThemeTests.Part<Button>(item, "PART_PreviousButton");
        var next = Aero2ButtonThemeTests.Part<Button>(item, "PART_NextButton");
        var header = Aero2ButtonThemeTests.Part<Button>(item, "PART_HeaderButton");
        _ = previous.ApplyTemplate();
        _ = next.ApplyTemplate();
        _ = header.ApplyTemplate();
        var previousArrow = Aero2ButtonThemeTests.Part<ShapePath>(previous, "path");
        var nextArrow = Aero2ButtonThemeTests.Part<ShapePath>(next, "path");
        var title = Aero2ButtonThemeTests.Part<ContentPresenter>(header, "buttonContent");
        await Assert.That(previous.Content).IsEqualTo("Previous button");
        await Assert.That(next.Content).IsEqualTo("Next button");
        await Assert.That(previousArrow.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(nextArrow.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Right);
        await Assert.That(previousArrow.Width).IsEqualTo(ArrowGlyphWidth);
        await Assert.That(previousArrow.Height).IsEqualTo(ArrowGlyphHeight);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(previousArrow.Fill)).IsEqualTo(TextColor);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(title.GetValue(TextElement.ForegroundProperty) as Brush)).IsEqualTo(TextColor);
        await Assert.That(previousArrow.Fill!.IsFrozen).IsFalse();
        await Assert.That(header.Content).IsEqualTo(Display.ToString("Y", CultureInfo.CurrentCulture));
        await Assert.That(VisualTreeHelper.GetChild(previous, 0).GetValue(FrameworkElement.CursorProperty)).IsEqualTo(Cursors.Hand);
    }

    /// <summary>The month view holds a title of the data template for each day of the week, starting with the first day of the week, and forty-two days.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MonthViewHoldsTheDayTitlesAndFortyTwoDays()
    {
        var calendar = Aero2ButtonThemeTests.Host(new Calendar { DisplayDate = Display, FirstDayOfWeek = DayOfWeek.Monday });
        var item = Item(calendar);
        var month = Aero2ButtonThemeTests.Part<Grid>(item, MonthViewName);
        var names = CultureInfo.CurrentCulture.DateTimeFormat.ShortestDayNames;
        await Assert.That(month.Children.Count).IsEqualTo(MonthGrid + DayCount);
        for (var column = 0; column < MonthGrid; column++)
        {
            var title = (TextBlock)month.Children[column];
            await Assert.That(Grid.GetColumn(title)).IsEqualTo(column);
            await Assert.That(Grid.GetRow(title)).IsEqualTo(0);
            await Assert.That(title.DataContext).IsEqualTo(names[((int)DayOfWeek.Monday + column) % MonthGrid]);
            await Assert.That(title.Text).IsEqualTo(names[((int)DayOfWeek.Monday + column) % MonthGrid]);
        }

        var first = (TextBlock)month.Children[0];
        await Assert.That(first.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(first.FontFamily.Source).IsEqualTo("Verdana");
        await Assert.That(first.FontSize).IsEqualTo(TitleFontSize);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(first.Foreground)).IsEqualTo(TextColor);
        await Assert.That(first.Margin).IsEqualTo(TitleThickness);
        for (var index = 0; index < DayCount; index++)
        {
            var button = (CalendarDayButton)month.Children[MonthGrid + index];
            await Assert.That(Grid.GetRow(button)).IsEqualTo((index / MonthGrid) + 1);
            await Assert.That(Grid.GetColumn(button)).IsEqualTo(index % MonthGrid);
        }
    }

    /// <summary>An item whose template has no data template for the titles uses a content control that holds the name as its data, as WPF does.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemWithoutADayTitleTemplateUsesContentControls()
    {
        var grid = new FrameworkElementFactory(typeof(Grid), MonthViewName);
        var template = new ControlTemplate(typeof(CalendarItem)) { VisualTree = grid };
        var style = new Style(typeof(CalendarItem));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        var calendar = Aero2ButtonThemeTests.Host(new Calendar { DisplayDate = Display, CalendarItemStyle = style });
        var item = Item(calendar);
        var month = Aero2ButtonThemeTests.Part<Grid>(item, MonthViewName);
        await Assert.That(month.Children[0]).IsTypeOf<ContentControl>();
        await Assert.That(((FrameworkElement)month.Children[0]).DataContext).IsEqualTo(CultureInfo.CurrentCulture.DateTimeFormat.ShortestDayNames[(int)calendar.FirstDayOfWeek]);
        await Assert.That(month.Children.Count).IsEqualTo(MonthGrid + DayCount);
    }

    /// <summary>The year view holds twelve period buttons in three rows and four columns.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task YearViewHoldsTwelvePeriodButtons()
    {
        var item = Item(Aero2ButtonThemeTests.Host(new Calendar { DisplayDate = Display }));
        var year = Aero2ButtonThemeTests.Part<Grid>(item, YearViewName);
        await Assert.That(year.Children.Count).IsEqualTo(YearButtons);
        for (var index = 0; index < YearButtons; index++)
        {
            var button = (CalendarButton)year.Children[index];
            await Assert.That(Grid.GetRow(button)).IsEqualTo(index / YearColumns);
            await Assert.That(Grid.GetColumn(button)).IsEqualTo(index % YearColumns);
        }
    }

    /// <summary>The year view replaces the month view while the calendar shows years or decades, through the triggers of the item template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisplayModeSwitchesTheViews()
    {
        var calendar = Aero2ButtonThemeTests.Host(new Calendar { DisplayDate = Display });
        var item = Item(calendar);
        var month = Aero2ButtonThemeTests.Part<Grid>(item, MonthViewName);
        var year = Aero2ButtonThemeTests.Part<Grid>(item, YearViewName);
        var views = new List<(Visibility Month, Visibility Year)> { (month.Visibility, year.Visibility) };
        calendar.DisplayMode = CalendarMode.Year;
        views.Add((month.Visibility, year.Visibility));
        calendar.DisplayMode = CalendarMode.Decade;
        views.Add((month.Visibility, year.Visibility));
        calendar.DisplayMode = CalendarMode.Month;
        views.Add((month.Visibility, year.Visibility));
        await Assert.That(views[0]).IsEqualTo((Visibility.Visible, Visibility.Hidden));
        await Assert.That(views[1]).IsEqualTo((Visibility.Hidden, Visibility.Visible));
        await Assert.That(views[2]).IsEqualTo((Visibility.Hidden, Visibility.Visible));
        await Assert.That(views[3]).IsEqualTo((Visibility.Visible, Visibility.Hidden));
    }

    /// <summary>A disabled calendar shows the cover of the item and moves the item to its disabled state, and an enabled one has neither.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledCalendarShowsTheCoverAndTheDisabledState()
    {
        var calendar = Aero2ButtonThemeTests.Host(new Calendar { DisplayDate = Display });
        var item = Item(calendar);
        var cover = Aero2ButtonThemeTests.Part<Rectangle>(item, DisabledVisualName);
        var root = (FrameworkElement)VisualTreeHelper.GetChild(item, 0);
        var enabled = (cover.Visibility, StateOf(root, CommonGroup));
        calendar.IsEnabled = false;
        var disabled = (cover.Visibility, StateOf(root, CommonGroup));
        calendar.IsEnabled = true;
        var again = (cover.Visibility, StateOf(root, CommonGroup));
        await Assert.That(enabled).IsEqualTo((Visibility.Collapsed, "Normal"));
        await Assert.That(disabled).IsEqualTo((Visibility.Visible, "Disabled"));
        await Assert.That(again).IsEqualTo(enabled);
    }

    /// <summary>The disabled state of the item animates the opacity of the cover to one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisabledStateShowsTheCover()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var calendar = new Calendar { DisplayDate = Display };
            var window = new Window { Content = calendar };
            window.Show();
            var item = Item(calendar);
            var cover = Aero2ButtonThemeTests.Part<Rectangle>(item, DisabledVisualName);
            var before = cover.Opacity;
            calendar.IsEnabled = false;
            Tick();
            var disabled = cover.Opacity;
            calendar.IsEnabled = true;
            Tick();
            var after = cover.Opacity;
            window.Close();
            return (before, disabled, after);
        });
        await Assert.That(result).IsEqualTo((0.0, 1.0, 0.0));
    }

    /// <summary>The day style gives the sizes and alignments, and the template of a day is the grid of the backgrounds, the text, the cross and the focus visual.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DayButtonHasTheStyleAndTemplateOfTheTheme()
    {
        var calendar = Aero2ButtonThemeTests.Host(new Calendar { DisplayDate = Display });
        var day = Day(Item(calendar), new(2026, 11, 19, 0, 0, 0, DateTimeKind.Unspecified));
        var root = (Grid)VisualTreeHelper.GetChild(day, 0);
        await Assert.That(day.MinWidth).IsEqualTo(DayMinimum);
        await Assert.That(day.MinHeight).IsEqualTo(DayMinimum);
        await Assert.That(day.FontSize).IsEqualTo(DayFontSize);
        await Assert.That(day.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Center);
        await Assert.That(day.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(VisualTreeHelper.GetChildrenCount(root)).IsEqualTo(DayParts);
        await Assert.That(((FrameworkElement)VisualTreeHelper.GetChild(root, 0)).Name).IsEqualTo("TodayBackground");
        await Assert.That(((FrameworkElement)VisualTreeHelper.GetChild(root, 1)).Name).IsEqualTo(SelectedBackgroundName);
        await Assert.That(VisualTreeHelper.GetChild(root, BorderIndex)).IsTypeOf<Border>();
        await Assert.That(((FrameworkElement)VisualTreeHelper.GetChild(root, HighlightIndex)).Name).IsEqualTo("HighlightBackground");
        var text = Aero2ButtonThemeTests.Part<ContentPresenter>(day, NormalText);
        await Assert.That(VisualTreeHelper.GetChild(root, TextIndex)).IsSameReferenceAs(text);
        await Assert.That(text.Margin).IsEqualTo(DayTextThickness);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(text.GetValue(TextElement.ForegroundProperty) as Brush)).IsEqualTo(TextColor);
        var blackout = Aero2ButtonThemeTests.Part<ShapePath>(day, "Blackout");
        await Assert.That(blackout.Opacity).IsEqualTo(0.0);
        await Assert.That(blackout.Margin).IsEqualTo(BlackoutThickness);
        var focus = Aero2ButtonThemeTests.Part<Rectangle>(day, "DayButtonFocusVisual");
        await Assert.That(focus.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(focus.IsHitTestVisible).IsFalse();
        await Assert.That(Aero2ButtonThemeTests.ColorOf(focus.Stroke)).IsEqualTo("#FF45D6FA");
        await Assert.That(VisualStateManager.GetVisualStateGroups(root).Count).IsEqualTo(DayGroups);
        await Assert.That(day.Content).IsEqualTo("19");
    }

    /// <summary>Two days do not share their state groups.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DaysDoNotShareTheirStateGroups()
    {
        var item = Item(Aero2ButtonThemeTests.Host(new Calendar { DisplayDate = Display }));
        var first = Day(item, new(2026, 11, 19, 0, 0, 0, DateTimeKind.Unspecified));
        var second = Day(item, new(2026, 11, 20, 0, 0, 0, DateTimeKind.Unspecified));
        var firstGroups = VisualStateManager.GetVisualStateGroups((FrameworkElement)VisualTreeHelper.GetChild(first, 0));
        var secondGroups = VisualStateManager.GetVisualStateGroups((FrameworkElement)VisualTreeHelper.GetChild(second, 0));
        await Assert.That(firstGroups[0]).IsNotSameReferenceAs(secondGroups[0]);
    }

    /// <summary>A day goes to the states of its properties, a group at a time, as <c>CalendarDayButton.ChangeVisualState</c> does.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DayStatesFollowTheProperties()
    {
        var today = DateTime.Today;
        var calendar = Aero2ButtonThemeTests.Host(new Calendar { DisplayDate = today, SelectedDate = DateOf(today, SelectedDayOf(today)) });
        calendar.BlackoutDates.Add(new(DateOf(today, BlackoutDayOf(today))));
        var item = Item(calendar);
        var todayButton = Day(item, today);
        var selected = Day(item, DateOf(today, SelectedDayOf(today)));
        var blackedOut = Day(item, DateOf(today, BlackoutDayOf(today)));
        var inactive = FirstInactive(item);
        await Assert.That(StatesOf(todayButton)).IsEqualTo("Active Today Unselected NormalDay CalendarButtonUnfocused Normal");
        await Assert.That(StatesOf(selected)).Contains(SelectedState);
        await Assert.That(StatesOf(blackedOut)).Contains("BlackoutDay");
        await Assert.That(StatesOf(inactive)).StartsWith("Inactive");
        calendar.IsTodayHighlighted = false;
        await Assert.That(StatesOf(todayButton)).Contains("RegularDay");
        calendar.IsTodayHighlighted = true;
        await Assert.That(StatesOf(todayButton)).Contains("Today");
    }

    /// <summary>The visual states of a day animate its parts: today, a selection, an inactive month, a blackout and a disabled day.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DayStoryboardsChangeTheParts()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var today = DateTime.Today;
            var calendar = new Calendar { DisplayDate = today, SelectedDate = DateOf(today, SelectedDayOf(today)) };
            calendar.BlackoutDates.Add(new(DateOf(today, BlackoutDayOf(today))));
            var window = new Window { Content = calendar };
            window.Show();
            var item = Item(calendar);
            Tick();
            var todayButton = Day(item, today);
            var selected = Day(item, DateOf(today, SelectedDayOf(today)));
            var blackedOut = Day(item, DateOf(today, BlackoutDayOf(today)));
            var inactive = FirstInactive(item);
            var todayParts = (Aero2ButtonThemeTests.Part<Rectangle>(todayButton, "TodayBackground").Opacity, TextColorOf(todayButton));
            var selectedOpacity = Aero2ButtonThemeTests.Part<Rectangle>(selected, SelectedBackgroundName).Opacity;
            var blackoutOpacity = Aero2ButtonThemeTests.Part<ShapePath>(blackedOut, "Blackout").Opacity;
            var inactiveColor = TextColorOf(inactive);
            _ = VisualStateManager.GoToState(selected, "MouseOver", false);
            Tick();
            var hover = Aero2ButtonThemeTests.Part<Rectangle>(selected, "HighlightBackground").Opacity;
            window.Close();
            return (todayParts, selectedOpacity, blackoutOpacity, inactiveColor, hover);
        });
        await Assert.That(result.todayParts).IsEqualTo((1.0, "#FFFFFFFF"));
        await Assert.That(result.selectedOpacity).IsEqualTo(SelectedOpacity);
        await Assert.That(result.blackoutOpacity).IsEqualTo(BlackoutOpacity);
        await Assert.That(result.inactiveColor).IsEqualTo("#FF777777");
        await Assert.That(result.hover).IsEqualTo(HoverOpacity);
    }

    /// <summary>A disabled day dims its text and drops the highlight.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisabledDayDimsItsText()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var calendar = new Calendar { DisplayDate = Display, DisplayDateStart = DateOf(Display, StartDay) };
            var window = new Window { Content = calendar };
            window.Show();
            var item = Item(calendar);
            Tick();
            var disabled = Day(item, DateOf(Display, 1));
            var text = Aero2ButtonThemeTests.Part<ContentPresenter>(disabled, NormalText).Opacity;
            window.Close();
            return (disabled.IsEnabled, text);
        });
        await Assert.That(result.IsEnabled).IsFalse();
        await Assert.That(result.text).IsEqualTo(DisabledTextOpacity);
    }

    /// <summary>The period style gives the colors and sizes, and the template is the grid of the two backgrounds, the text and the focus visual.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PeriodButtonHasTheStyleAndTemplateOfTheTheme()
    {
        var calendar = Aero2ButtonThemeTests.Host(new Calendar { DisplayDate = Display, DisplayMode = CalendarMode.Year });
        var item = Item(calendar);
        var button = (CalendarButton)Aero2ButtonThemeTests.Part<Grid>(item, YearViewName).Children[0];
        _ = button.ApplyTemplate();
        var root = (Grid)VisualTreeHelper.GetChild(button, 0);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(button.Background)).IsEqualTo("#FFBADDE9");
        await Assert.That(button.MinWidth).IsEqualTo(PeriodWidth);
        await Assert.That(button.MinHeight).IsEqualTo(PeriodHeight);
        await Assert.That(button.FontSize).IsEqualTo(DayFontSize);
        await Assert.That(VisualTreeHelper.GetChildrenCount(root)).IsEqualTo(PeriodParts);
        var selectedBackground = Aero2ButtonThemeTests.Part<Rectangle>(button, SelectedBackgroundName);
        var background = Aero2ButtonThemeTests.Part<Rectangle>(button, "Background");
        await Assert.That(selectedBackground.Fill).IsSameReferenceAs(button.Background);
        await Assert.That(background.Fill).IsSameReferenceAs(button.Background);
        await Assert.That(selectedBackground.Opacity).IsEqualTo(0.0);
        await Assert.That(Aero2ButtonThemeTests.Part<ContentPresenter>(button, NormalText).Margin).IsEqualTo(PeriodTextThickness);
        await Assert.That(VisualStateManager.GetVisualStateGroups(root).Count).IsEqualTo(PeriodGroups);
        await Assert.That(button.Content).IsEqualTo(CultureInfo.CurrentCulture.DateTimeFormat.AbbreviatedMonthNames[0]);
    }

    /// <summary>A period button of the decade view goes to its selection, active and focus states, and shows its focus visual while it has the focus.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PeriodStatesAndFocusVisual()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var calendar = new Calendar { DisplayDate = Display, SelectedDate = Display, DisplayMode = CalendarMode.Decade };
            var window = new Window { Content = calendar };
            window.Show();
            var item = Item(calendar);
            var year = Aero2ButtonThemeTests.Part<Grid>(item, YearViewName);
            var outside = (CalendarButton)year.Children[0];
            var current = (CalendarButton)year.Children[DecadeIndex];
            _ = outside.ApplyTemplate();
            _ = current.ApplyTemplate();
            var focusVisual = Aero2ButtonThemeTests.Part<Rectangle>(current, "CalendarButtonFocusVisual");
            var before = focusVisual.Visibility;
            _ = current.Focus();
            Tick();
            var focused = (focusVisual.Visibility, StateOf((FrameworkElement)VisualTreeHelper.GetChild(current, 0), FocusGroup));
            var outsideStates = (StateOf((FrameworkElement)VisualTreeHelper.GetChild(outside, 0), ActiveGroup), StateOf((FrameworkElement)VisualTreeHelper.GetChild(outside, 0), SelectionGroup));
            var currentStates = (StateOf((FrameworkElement)VisualTreeHelper.GetChild(current, 0), ActiveGroup), StateOf((FrameworkElement)VisualTreeHelper.GetChild(current, 0), SelectionGroup));
            window.Close();
            return (before, focused, outsideStates, currentStates);
        });
        await Assert.That(result.before).IsEqualTo(Visibility.Collapsed);
        await Assert.That(result.focused).IsEqualTo((Visibility.Visible, "CalendarButtonFocused"));
        await Assert.That(result.outsideStates).IsEqualTo(("Inactive", "Unselected"));
        await Assert.That(result.currentStates).IsEqualTo(("Active", "Selected"));
    }

    /// <summary>The period that holds the selected date is in the selected state, and the others of the year are not.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectedPeriodGoesToTheSelectedState()
    {
        var calendar = Aero2ButtonThemeTests.Host(new Calendar { DisplayDate = Display, SelectedDate = Display, DisplayMode = CalendarMode.Year });
        var item = Item(calendar);
        var year = Aero2ButtonThemeTests.Part<Grid>(item, YearViewName);
        var november = (CalendarButton)year.Children[Display.Month - 1];
        var october = (CalendarButton)year.Children[Display.Month - PreviousMonthOffset];
        _ = november.ApplyTemplate();
        _ = october.ApplyTemplate();
        await Assert.That(StateOf((FrameworkElement)VisualTreeHelper.GetChild(november, 0), SelectionGroup)).IsEqualTo(SelectedState);
        await Assert.That(StateOf((FrameworkElement)VisualTreeHelper.GetChild(october, 0), SelectionGroup)).IsEqualTo("Unselected");
        await Assert.That(StateOf((FrameworkElement)VisualTreeHelper.GetChild(november, 0), ActiveGroup)).IsEqualTo("Active");
    }

    /// <summary>The item draws the border and the gradient background of the calendar, and the cross of a day draws nothing until its state shows it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemAndDayDrawTheirParts()
    {
        const int DrawingCount = 2;
        var calendar = Aero2ButtonThemeTests.Host(new Calendar { DisplayDate = Display });
        var item = Item(calendar);
        var outer = (Border)VisualTreeHelper.GetChild(VisualTreeHelper.GetChild(item, 0), 0);
        using var own = new DrawingRecorder();
        calendar.RenderDrawing(own);
        using var outline = new DrawingRecorder();
        outer.RenderDrawing(outline);
        var stroke = (GeometryDrawCommand)outline.Commands[0];
        var fill = (GeometryDrawCommand)outline.Commands[1];
        var day = Day(item, new(2026, 11, 19, 0, 0, 0, DateTimeKind.Unspecified));
        var face = Aero2ButtonThemeTests.Part<Rectangle>(day, SelectedBackgroundName);
        using var selected = new DrawingRecorder();
        face.RenderDrawing(selected);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(outline.Commands.Count).IsEqualTo(DrawingCount);
        await Assert.That(fill.Brush).IsSameReferenceAs(calendar.Background);
        await Assert.That(stroke.Brush).IsSameReferenceAs(calendar.BorderBrush);
        await Assert.That(stroke.Pen).IsNull();
        await Assert.That(fill.Pen).IsNull();
        await Assert.That(selected.Commands.Count).IsGreaterThan(0);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(((GeometryDrawCommand)selected.Commands[0]).Brush)).IsEqualTo("#FFBADDE9");
    }

    /// <summary>Gets a day of the month of a date that is neither that date nor the blacked out day, which the tests select.</summary>
    /// <param name="today">The date.</param>
    /// <returns>The day of the month.</returns>
    private static int SelectedDayOf(DateTime today) => today.Day == FirstDay ? FirstDay + 1 : FirstDay;

    /// <summary>Gets a day of the month of a date that is neither that date nor the selected day, which the tests black out.</summary>
    /// <param name="today">The date.</param>
    /// <returns>The day of the month.</returns>
    private static int BlackoutDayOf(DateTime today) => today.Day == SecondDay ? SecondDay + 1 : SecondDay;

    /// <summary>Creates a date of the month of another date.</summary>
    /// <param name="month">A date of the month.</param>
    /// <param name="day">The day of the month.</param>
    /// <returns>The date, of unspecified kind.</returns>
    private static DateTime DateOf(DateTime month, int day) => new(month.Year, month.Month, day, 0, 0, 0, DateTimeKind.Unspecified);

    /// <summary>Gets the item of a calendar, after it has applied its own template.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <returns>The item.</returns>
    private static CalendarItem Item(Calendar calendar)
    {
        _ = calendar.ApplyTemplate();
        var item = (CalendarItem)calendar.Template!.FindName("PART_CalendarItem", calendar)!;
        _ = item.ApplyTemplate();
        calendar.Measure(new(LayoutSize, LayoutSize));
        calendar.Arrange(new(0, 0, LayoutSize, LayoutSize));
        foreach (var child in Aero2ButtonThemeTests.Part<Grid>(item, MonthViewName).Children)
        {
            if (child is Control control)
            {
                _ = control.ApplyTemplate();
            }
        }

        return item;
    }

    /// <summary>Gets the day button of a date.</summary>
    /// <param name="item">The item.</param>
    /// <param name="date">The date.</param>
    /// <returns>The button.</returns>
    private static CalendarDayButton Day(CalendarItem item, DateTime date)
    {
        foreach (var child in Aero2ButtonThemeTests.Part<Grid>(item, MonthViewName).Children)
        {
            if (child is CalendarDayButton button && Equals(button.DataContext, date))
            {
                return button;
            }
        }

        throw new InvalidOperationException("The month view did not show the day.");
    }

    /// <summary>Gets the first day that belongs to another month than the one that is displayed.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The button.</returns>
    private static CalendarDayButton FirstInactive(CalendarItem item)
    {
        foreach (var child in Aero2ButtonThemeTests.Part<Grid>(item, MonthViewName).Children)
        {
            if (child is CalendarDayButton { IsInactive: true } button)
            {
                return button;
            }
        }

        throw new InvalidOperationException("The month view showed no day of another month.");
    }

    /// <summary>Gets the name of the current state of a group of a template root.</summary>
    /// <param name="root">The element that holds the groups.</param>
    /// <param name="group">The name of the group.</param>
    /// <returns>The name of the state, or null.</returns>
    private static string? StateOf(FrameworkElement root, string group)
    {
        foreach (var candidate in VisualStateManager.GetVisualStateGroups(root))
        {
            if (candidate is VisualStateGroup found && found.Name == group)
            {
                return found.CurrentState?.Name;
            }
        }

        return null;
    }

    /// <summary>Lists the current states of a day in the order of its groups.</summary>
    /// <param name="day">The day.</param>
    /// <returns>The names of the states, separated by spaces.</returns>
    private static string StatesOf(CalendarDayButton day)
    {
        var root = (FrameworkElement)VisualTreeHelper.GetChild(day, 0);
        var names = new List<string>();
        foreach (var group in new[] { ActiveGroup, DayGroup, SelectionGroup, BlackoutGroup, FocusGroup, CommonGroup })
        {
            names.Add(StateOf(root, group) ?? "none");
        }

        return string.Join(' ', names);
    }

    /// <summary>Describes a solid brush by its color in bytes, which an animation of the color leaves in the notation of its channels.</summary>
    /// <param name="brush">The brush.</param>
    /// <returns>The color in #AARRGGBB notation, or null.</returns>
    private static string? HexOf(Brush? brush) => brush is SolidColorBrush solid ? Hex(solid.Color) : null;

    /// <summary>Describes a color by its bytes.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The color in #AARRGGBB notation.</returns>
    private static string Hex(Color color) => string.Create(CultureInfo.InvariantCulture, $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}");

    /// <summary>Gets the color of the text foreground of a day.</summary>
    /// <param name="day">The day.</param>
    /// <returns>The color, in #AARRGGBB notation.</returns>
    private static string? TextColorOf(CalendarDayButton day) =>
        HexOf(Aero2ButtonThemeTests.Part<ContentPresenter>(day, NormalText).GetValue(TextElement.ForegroundProperty) as Brush);

    /// <summary>Lets the dispatcher of the thread deliver the clock ticks of the time that has passed.</summary>
    private static void Tick()
    {
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Pump();
        Thread.Sleep(TickMilliseconds);
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Pump();
    }
}
#endif
