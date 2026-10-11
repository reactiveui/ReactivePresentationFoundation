// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;
using Calendar = System.Windows.Controls.Calendar;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the portable calendar theme against genuine WPF's public presentation.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#else
[TUnit.Core.Executors.TestExecutor<CalendarPresentationTestExecutor>]
[NotInParallel]
#endif
public sealed class CalendarPresentationTests
{
    /// <summary>The name of the group of the blackout states of a day.</summary>
    private const string BlackoutGroup = "BlackoutDayStates";

    /// <summary>The name of the state of a day that is not blacked out.</summary>
    private const string NormalDayState = "NormalDay";

    /// <summary>The name of the state of a day that is blacked out.</summary>
    private const string BlackoutDayState = "BlackoutDay";

    /// <summary>The canonical header name.</summary>
    private const string HeaderPart = "PART_HeaderButton";

    /// <summary>The canonical next-page name.</summary>
    private const string NextPart = "PART_NextButton";

    /// <summary>The name of the grid of the year view.</summary>
    private const string YearViewPart = "PART_YearView";

    /// <summary>The test's replacement root name.</summary>
    private const string CustomPart = "CustomRoot";

    /// <summary>The complete month grid size.</summary>
    private const int MonthCells = 49;

    /// <summary>The number of generated day buttons.</summary>
    private const int DayCount = 42;

    /// <summary>The final generated day index.</summary>
    private const int LastDay = DayCount - 1;

    /// <summary>The calendar's month count.</summary>
    private const int MonthsPerYear = 12;

    /// <summary>The year selected in the decade test.</summary>
    private const int TargetYear = 2028;

    /// <summary>The month selected in the year test.</summary>
    private const int June = 6;

    /// <summary>The deterministic layout constraint.</summary>
    private const int LayoutSize = 300;

    /// <summary>The default template is deferred until initialization and supplies a real six-week grid.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultTemplateCreatesWeekdayTitlesAndFortyTwoDays()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified), FirstDayOfWeek = DayOfWeek.Monday };
        await Assert.That(calendar.Template).IsNull();
        var item = Prepare(calendar);
        var month = Part<Grid>(item, "PART_MonthView");
        var days = Children<CalendarDayButton>(month);
        await Assert.That(month.Children.Count).IsEqualTo(MonthCells);
        await Assert.That(days.Count).IsEqualTo(DayCount);
        await Assert.That(days[0].DataContext).IsEqualTo(new DateTime(2026, 10, 26, 0, 0, 0, DateTimeKind.Unspecified));
        await Assert.That(days[LastDay].DataContext).IsEqualTo(new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Unspecified));
        await Assert.That(days[0].IsInactive).IsTrue();
        await Assert.That(Part<Button>(item, HeaderPart).Content).IsEqualTo(calendar.DisplayDate.ToString("Y", CultureInfo.CurrentCulture));
        await Assert.That(calendar.DesiredSize.Width > 0 && calendar.DesiredSize.Height > 0).IsTrue();
        var root = (FrameworkElement)calendar.Template!.FindName("PART_Root", calendar)!;
        await Assert.That(root.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Center);
        calendar.Arrange(new(0, 0, LayoutSize, LayoutSize));
        await Assert.That(item.ActualWidth < calendar.ActualWidth).IsTrue();
    }

    /// <summary>Navigation updates the same visible day buttons without selecting a day.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NextAndPreviousNavigateWithoutChangingSelection()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified), SelectedDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified) };
        var item = Prepare(calendar);
        Click(Part<Button>(item, NextPart));
        await Assert.That(calendar.DisplayDate).IsEqualTo(new(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified));
        await Assert.That(calendar.SelectedDate).IsEqualTo(new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified));
        Click(Part<Button>(item, "PART_PreviousButton"));
        await Assert.That(calendar.DisplayDate).IsEqualTo(new(2026, 11, 1, 0, 0, 0, DateTimeKind.Unspecified));
    }

    /// <summary>A day click updates the public selection and the generated selected state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClickingDayPublishesSelectionAndSelectingInactiveDayNavigates()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified), FirstDayOfWeek = DayOfWeek.Monday };
        var item = Prepare(calendar);
        var day = Day(item, new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified));
        Click(day);
        await Assert.That(calendar.SelectedDate).IsEqualTo(new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified));
        await Assert.That(day.IsSelected).IsTrue();
        Click(Day(item, new(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified)));
        await Assert.That(calendar.SelectedDate).IsEqualTo(new(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified));
        await Assert.That(calendar.DisplayDate.Month).IsEqualTo(MonthsPerYear);
    }

    /// <summary>Pointer presses select before mouse release can close a hosting date picker.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PointerPressSelectsDayBeforeMouseRelease()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified) };
        var item = Prepare(calendar);
        var day = Day(item, new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified));
        var press = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent };
        day.RaiseEvent(press);
        press.RoutedEvent = UIElement.MouseLeftButtonDownEvent;
        day.RaiseEvent(press);
        await Assert.That(calendar.SelectedDate).IsEqualTo(new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified));
        day.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
        await Assert.That(calendar.SelectedDates.Count).IsEqualTo(1);
    }

    /// <summary>Blackout states refresh when ranges are added, edited and removed, and cannot be selected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlackoutCollectionAndRangeEditsRefreshExistingDays()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified) };
        var item = Prepare(calendar);
        var range = new CalendarDateRange(new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified));
        var day = Day(item, new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified));
        calendar.BlackoutDates.Add(range);
        await Assert.That(day.IsBlackedOut).IsTrue();
        Click(day);
        await Assert.That(calendar.SelectedDate).IsNull();
        range.End = new(2026, 11, 18, 0, 0, 0, DateTimeKind.Unspecified);
        await Assert.That(Day(item, new(2026, 11, 18, 0, 0, 0, DateTimeKind.Unspecified)).IsBlackedOut).IsTrue();
        calendar.BlackoutDates.Clear();
        await Assert.That(day.IsBlackedOut).IsFalse();
        Click(day);
        await Assert.That(calendar.SelectedDate).IsEqualTo(new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified));
    }

    /// <summary>Visible range bounds hide unavailable days and disable page navigation at both edges.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisplayBoundsHideDaysAndDisableOutOfRangeNavigation()
    {
        var calendar = new Calendar
        {
            DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified),
            DisplayDateStart = new(2026, 11, 5, 0, 0, 0, DateTimeKind.Unspecified),
            DisplayDateEnd = new(2026, 11, 25, 0, 0, 0, DateTimeKind.Unspecified)
        };
        var item = Prepare(calendar);
        await Assert.That(Day(item, new(2026, 11, 4, 0, 0, 0, DateTimeKind.Unspecified)).Visibility).IsEqualTo(Visibility.Hidden);
        await Assert.That(Day(item, new(2026, 11, 4, 0, 0, 0, DateTimeKind.Unspecified)).IsEnabled).IsFalse();
        await Assert.That(Day(item, new(2026, 11, 5, 0, 0, 0, DateTimeKind.Unspecified)).Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(Part<Button>(item, "PART_PreviousButton").IsEnabled).IsFalse();
        await Assert.That(Part<Button>(item, NextPart).IsEnabled).IsFalse();
    }

    /// <summary>The header drills into year and decade displays and a tile returns to a finer view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderAndPeriodButtonsSwitchBetweenMonthYearAndDecade()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified) };
        var item = Prepare(calendar);
        Click(Part<Button>(item, HeaderPart));
        var year = Part<Grid>(item, YearViewPart);
        await Assert.That(calendar.DisplayMode).IsEqualTo(CalendarMode.Year);
        await Assert.That(Children<CalendarButton>(year).Count).IsEqualTo(MonthsPerYear);
        Click(Part<Button>(item, HeaderPart));
        await Assert.That(calendar.DisplayMode).IsEqualTo(CalendarMode.Decade);
        await Assert.That(Part<Button>(item, HeaderPart).IsEnabled).IsFalse();
        var tile = Children<CalendarButton>(year).Find(static button => button.DataContext is DateTime date && date.Year == TargetYear);
        Click(tile!);
        await Assert.That(calendar.DisplayMode).IsEqualTo(CalendarMode.Year);
        await Assert.That(calendar.DisplayDate.Year).IsEqualTo(TargetYear);
        await Assert.That(calendar.DisplayDate).IsEqualTo(new(2028, 11, 14, 0, 0, 0, DateTimeKind.Unspecified));
        Click(Children<CalendarButton>(year).Find(static button => button.DataContext is DateTime date && date.Month == June)!);
        await Assert.That(calendar.DisplayMode).IsEqualTo(CalendarMode.Month);
        await Assert.That(calendar.DisplayDate.Month).IsEqualTo(June);
        await Assert.That(calendar.DisplayDate).IsEqualTo(new(2028, 6, 14, 0, 0, 0, DateTimeKind.Unspecified));
    }

    /// <summary>Application day styles override the portable state colors and update existing buttons.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DayAndPeriodStylesPropagateAndCustomColorsWin()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified) };
        var item = Prepare(calendar);
        var style = new Style(typeof(CalendarDayButton));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Red));
        calendar.CalendarDayButtonStyle = style;
        var day = Day(item, new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified));
        Click(day);
        await Assert.That(day.Style).IsSameReferenceAs(style);
        await Assert.That(day.Background).IsSameReferenceAs(Brushes.Red);
        var periodStyle = new Style(typeof(CalendarButton));
        calendar.CalendarButtonStyle = periodStyle;
        calendar.DisplayMode = CalendarMode.Year;
        await Assert.That(Children<CalendarButton>(Part<Grid>(item, YearViewPart)).TrueForAll(button => ReferenceEquals(button.Style, periodStyle))).IsTrue();
    }

    /// <summary>Local day values retain precedence over both default state colors and custom styles.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LocalDayValuesSurviveSelectionAndStyleChanges()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified) };
        var item = Prepare(calendar);
        var day = Day(item, new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified));
        day.Background = Brushes.Green;
        Click(day);
        await Assert.That(day.Background).IsSameReferenceAs(Brushes.Green);
        var style = new Style(typeof(CalendarDayButton));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Red));
        calendar.CalendarDayButtonStyle = style;
        await Assert.That(day.Background).IsSameReferenceAs(Brushes.Green);
        day.ClearValue(Control.BackgroundProperty);
        await Assert.That(day.Background).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>Selection and blackout visuals preserve public brush properties, including application style setters.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DayBrushPropertiesRemainStableAcrossSelectionAndBlackoutVisualStates()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified) };
        var item = Prepare(calendar);
        var day = Day(item, new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified));
        var background = day.Background;
        var foreground = day.Foreground;
        Click(day);
        await Assert.That(ReferenceEquals(day.Background, background)).IsTrue();
        await Assert.That(ReferenceEquals(day.Foreground, foreground)).IsTrue();
        calendar.SelectedDate = null;
        calendar.BlackoutDates.Add(new(new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified)));
        await Assert.That(ReferenceEquals(day.Background, background)).IsTrue();
        await Assert.That(ReferenceEquals(day.Foreground, foreground)).IsTrue();
        calendar.BlackoutDates.Clear();
        var style = new Style(typeof(CalendarDayButton));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Red));
        style.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.Green));
        calendar.CalendarDayButtonStyle = style;
        Click(day);
        await Assert.That(day.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(day.Foreground).IsSameReferenceAs(Brushes.Green);
        calendar.CalendarDayButtonStyle = null;
        await Assert.That(ReferenceEquals(day.Background, background)).IsTrue();
        await Assert.That(ReferenceEquals(day.Foreground, foreground)).IsTrue();
    }

#if !NATIVE_WPF
    /// <summary>The style bindings of the day and period buttons name the dependency property of the calendar, not its CLR name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ButtonStyleBindingsNameTheDependencyPropertyOfTheCalendar()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified) };
        var item = Prepare(calendar);
        var day = Day(item, new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified));
        var dayBinding = BindingOperations.GetBinding(day, FrameworkElement.StyleProperty)!;
        await Assert.That(dayBinding.Path.PathParameters.Count).IsEqualTo(1);
        await Assert.That(dayBinding.Path.PathParameters[0]).IsSameReferenceAs(Calendar.CalendarDayButtonStyleProperty);
        await Assert.That(dayBinding.Source).IsSameReferenceAs(calendar);
        calendar.DisplayMode = CalendarMode.Year;
        var period = Children<CalendarButton>(Part<Grid>(item, YearViewPart))[0];
        var periodBinding = BindingOperations.GetBinding(period, FrameworkElement.StyleProperty)!;
        await Assert.That(periodBinding.Path.PathParameters.Count).IsEqualTo(1);
        await Assert.That(periodBinding.Path.PathParameters[0]).IsSameReferenceAs(Calendar.CalendarButtonStyleProperty);
        await Assert.That(periodBinding.Source).IsSameReferenceAs(calendar);
    }

    /// <summary>The first layout already distinguishes selected, ordinary and blacked-out dates through the visual states of the day template.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FirstPresentationUsesDayStatesWithoutLocalBrushValues()
    {
        var calendar = new Calendar
        {
            DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified),
            SelectedDate = new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified)
        };
        calendar.BlackoutDates.Add(new(new(2026, 11, 18, 0, 0, 0, DateTimeKind.Unspecified)));
        var item = Prepare(calendar);
        var selected = Day(item, new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified));
        await Assert.That(StateOf(selected, "SelectionStates")).IsEqualTo("Selected");
        await Assert.That(selected.ReadLocalValue(Control.BackgroundProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        var ordinary = Day(item, new(2026, 11, 19, 0, 0, 0, DateTimeKind.Unspecified));
        await Assert.That(StateOf(ordinary, "SelectionStates")).IsEqualTo("Unselected");
        await Assert.That(StateOf(ordinary, BlackoutGroup)).IsEqualTo(NormalDayState);
        var unavailable = Day(item, new(2026, 11, 18, 0, 0, 0, DateTimeKind.Unspecified));
        await Assert.That(StateOf(unavailable, BlackoutGroup)).IsEqualTo(BlackoutDayState);
    }

    /// <summary>The blackout state of a day follows range edits in both directions and returns to normal when the collection is cleared.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlackoutMarkerVisibilityTracksRangeEditsAndClearing()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified) };
        var item = Prepare(calendar);
        var first = Day(item, new(2026, 11, 18, 0, 0, 0, DateTimeKind.Unspecified));
        var second = Day(item, new(2026, 11, 19, 0, 0, 0, DateTimeKind.Unspecified));
        calendar.Arrange(new(0, 0, LayoutSize, LayoutSize));
        await Assert.That(StateOf(first, BlackoutGroup)).IsEqualTo(NormalDayState);
        await Assert.That(StateOf(second, BlackoutGroup)).IsEqualTo(NormalDayState);
        var range = new CalendarDateRange(new(2026, 11, 18, 0, 0, 0, DateTimeKind.Unspecified));
        calendar.BlackoutDates.Add(range);
        calendar.Measure(new(LayoutSize, LayoutSize));
        calendar.Arrange(new(0, 0, LayoutSize, LayoutSize));
        await Assert.That(StateOf(first, BlackoutGroup)).IsEqualTo(BlackoutDayState);
        range.End = new(2026, 11, 19, 0, 0, 0, DateTimeKind.Unspecified);
        await Assert.That(StateOf(second, BlackoutGroup)).IsEqualTo(BlackoutDayState);
        range.Start = new(2026, 11, 19, 0, 0, 0, DateTimeKind.Unspecified);
        await Assert.That(StateOf(first, BlackoutGroup)).IsEqualTo(NormalDayState);
        calendar.BlackoutDates.Clear();
        await Assert.That(StateOf(second, BlackoutGroup)).IsEqualTo(NormalDayState);
    }
#endif

    /// <summary>The default Calendar template binds its item style while preserving application templates.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CalendarItemStyleFlowsThroughDefaultTemplate()
    {
        var itemStyle = new Style(typeof(CalendarItem));
        itemStyle.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Red));
        var calendar = new Calendar { CalendarItemStyle = itemStyle };
        var item = Prepare(calendar);
        await Assert.That(item.Style).IsSameReferenceAs(itemStyle);
        var replacement = new Style(typeof(CalendarItem));
        calendar.CalendarItemStyle = replacement;
        await Assert.That(item.Style).IsSameReferenceAs(replacement);
    }

    /// <summary>Ordinary clicks replace previously selected ranges even when the clicked date is already first.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OrdinaryDayClickReplacesExistingMultipleSelection()
    {
        var calendar = new Calendar
        {
            DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified),
            SelectionMode = CalendarSelectionMode.MultipleRange
        };
        calendar.SelectedDates.AddRange(new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified), new(2026, 11, 18, 0, 0, 0, DateTimeKind.Unspecified));
        var item = Prepare(calendar);
        Click(Day(item, new(2026, 11, 17, 0, 0, 0, DateTimeKind.Unspecified)));
        await Assert.That(calendar.SelectedDates.Count).IsEqualTo(1);
        await Assert.That(Day(item, new(2026, 11, 18, 0, 0, 0, DateTimeKind.Unspecified)).IsSelected).IsFalse();
    }

    /// <summary>Today remains a date state when its visual highlight is disabled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TodayStateAndSelectionNoneRemainIndependent()
    {
        var today = TimeProvider.System.GetLocalNow().Date;
        var calendar = new Calendar { DisplayDate = today, IsTodayHighlighted = false, SelectionMode = CalendarSelectionMode.None };
        var item = Prepare(calendar);
        var day = Day(item, today);
        await Assert.That(day.IsToday).IsTrue();
        Click(day);
        await Assert.That(calendar.SelectedDate).IsNull();
    }

    /// <summary>A custom template wins at the local value layer and clearing it restores the deferred theme.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LocalTemplateOverridesThemeAndClearRestoresCalendarParts()
    {
        var custom = new ControlTemplate(typeof(Calendar)) { VisualTree = new(typeof(Border), CustomPart) };
        var calendar = new Calendar { Template = custom };
        calendar.BeginInit();
        calendar.EndInit();
        _ = calendar.ApplyTemplate();
        await Assert.That(calendar.Template).IsSameReferenceAs(custom);
        await Assert.That(custom.FindName(CustomPart, calendar)).IsNotNull();
        calendar.ClearValue(Control.TemplateProperty);
        calendar.Measure(new(LayoutSize, LayoutSize));
        _ = calendar.ApplyTemplate();
        await Assert.That(calendar.Template!.FindName("PART_CalendarItem", calendar)).IsNotNull();
    }

    /// <summary>Retired template parts cannot mutate the replacement calendar.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetemplatingDetachesOldPartInteraction()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified) };
        var item = Prepare(calendar);
        var oldNext = Part<Button>(item, NextPart);
        calendar.Template = new(typeof(Calendar)) { VisualTree = new(typeof(Border), CustomPart) };
        _ = calendar.ApplyTemplate();
        Click(oldNext);
        await Assert.That(calendar.DisplayDate).IsEqualTo(new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified));
        calendar.ClearValue(Control.TemplateProperty);
        var replacement = Prepare(calendar);
        Click(Part<Button>(replacement, NextPart));
        await Assert.That(calendar.DisplayDate).IsEqualTo(new(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified));
    }

    /// <summary>Initializes the theme using the same layout boundary as a real host.</summary>
    /// <param name="calendar">The calendar to initialize.</param>
    /// <returns>The named calendar item.</returns>
    private static CalendarItem Prepare(Calendar calendar)
    {
        calendar.BeginInit();
        calendar.EndInit();
        calendar.Measure(new(LayoutSize, LayoutSize));
        _ = calendar.ApplyTemplate();
        var item = (CalendarItem)calendar.Template!.FindName("PART_CalendarItem", calendar)!;
        _ = item.ApplyTemplate();
        calendar.Measure(new(LayoutSize, LayoutSize));
        return item;
    }

    /// <summary>Gets one canonical named template part.</summary>
    /// <typeparam name="T">The part's type.</typeparam>
    /// <param name="item">The owning item.</param>
    /// <param name="name">The canonical name.</param>
    /// <returns>The named part.</returns>
    private static T Part<T>(CalendarItem item, string name)
        where T : class => (T)item.Template!.FindName(name, item)!;

    /// <summary>Gets an existing generated day without rebuilding the template.</summary>
    /// <param name="item">The owning item.</param>
    /// <param name="date">The date represented by the button.</param>
    /// <returns>The generated day.</returns>
    private static CalendarDayButton Day(CalendarItem item, DateTime date)
    {
        foreach (var button in Children<CalendarDayButton>(Part<Grid>(item, "PART_MonthView")))
        {
            if (Equals(button.DataContext, date))
            {
                return button;
            }
        }

        throw new InvalidOperationException("The calendar did not display the expected day.");
    }

#if !NATIVE_WPF
    /// <summary>Gets the name of the current state that a day has in a state group of its template.</summary>
    /// <param name="day">The generated day.</param>
    /// <param name="group">The name of the group.</param>
    /// <returns>The name of the state, or null when the group has none yet.</returns>
    private static string? StateOf(CalendarDayButton day, string group)
    {
        foreach (var candidate in VisualStateManager.GetVisualStateGroups((FrameworkElement)VisualTreeHelper.GetChild(day, 0)))
        {
            if (candidate is VisualStateGroup { } found && found.Name == group)
            {
                return found.CurrentState?.Name;
            }
        }

        return null;
    }
#endif

    /// <summary>Collects typed children without invoking reflection-based LINQ iterators.</summary>
    /// <typeparam name="T">The expected child type.</typeparam>
    /// <param name="grid">The owning grid.</param>
    /// <returns>The matching children.</returns>
    private static List<T> Children<T>(Grid grid)
    {
        var result = new List<T>();
        foreach (var child in grid.Children)
        {
            if (child is T matching)
            {
                result.Add(matching);
            }
        }

        return result;
    }

    /// <summary>Invokes the routed button interaction consumed by genuine WPF.</summary>
    /// <param name="button">The button to invoke.</param>
    private static void Click(Button button) => button.RaiseEvent(new(Button.ClickEvent, button));
}
