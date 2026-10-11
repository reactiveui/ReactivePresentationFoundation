// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;
using Calendar = System.Windows.Controls.Calendar;

namespace RPF.Presentation.Tests;

/// <summary>Checks generated cells at the Gregorian date limits against genuine WPF.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#else
[TUnit.Core.Executors.TestExecutor<CalendarPresentationTestExecutor>]
[NotInParallel]
#endif
public sealed class CalendarExtremeDateTests
{
    /// <summary>The generated period grid.</summary>
    private const string YearViewPart = "PART_YearView";

    /// <summary>The generated day grid.</summary>
    private const string MonthViewPart = "PART_MonthView";

    /// <summary>The final period tile position.</summary>
    private const int LastPeriodIndex = 11;

    /// <summary>The deterministic layout size.</summary>
    private const int LayoutSize = 300;

    /// <summary>The first available month of the lower bounded year.</summary>
    private const int FirstAvailableMonth = 4;

    /// <summary>The first available bounded year.</summary>
    private const int FirstAvailableYear = 2024;

    /// <summary>The last available bounded year.</summary>
    private const int LastAvailableYear = 2027;

    /// <summary>The Saturday cell after the seven weekday titles.</summary>
    private const int HiddenDayPosition = 12;

    /// <summary>The number of weekday headings.</summary>
    private const int DaysPerWeek = 7;

    /// <summary>The weekday offset for a Monday week start.</summary>
    private const int MondayOffset = DaysPerWeek - 1;

    /// <summary>A month offset that excludes today's date from the previous six-week page.</summary>
    private const int EarlierMonths = -2;

    /// <summary>Invalid decade cells keep their labels and state while becoming transparent, and recover on navigation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidDecadeCellsPreserveContentAndRestoreOpacity()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified), DisplayMode = CalendarMode.Decade };
        var item = Prepare(calendar);
        var grid = Part<Grid>(item, YearViewPart);
        foreach (var extreme in new[] { DateTime.MinValue, DateTime.MaxValue })
        {
            calendar.DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
            var invalidIndices = extreme == DateTime.MinValue ? new[] { 0, 1 } : new[] { LastPeriodIndex };
            var labels = new object?[invalidIndices.Length];
            var inactive = new bool[invalidIndices.Length];
            for (var index = 0; index < invalidIndices.Length; index++)
            {
                var button = (CalendarButton)grid.Children[invalidIndices[index]];
                labels[index] = button.Content;
                inactive[index] = button.IsInactive;
            }

            calendar.DisplayDate = extreme;
            for (var index = 0; index < invalidIndices.Length; index++)
            {
                var button = (CalendarButton)grid.Children[invalidIndices[index]];
                await Assert.That(button.DataContext).IsNull();
                await Assert.That(button.Content).IsEqualTo(labels[index]);
                await Assert.That(button.Visibility).IsEqualTo(Visibility.Visible);
                await Assert.That(button.Opacity).IsEqualTo(0D);
                await Assert.That(button.IsEnabled).IsFalse();
                await Assert.That(button.IsInactive).IsEqualTo(inactive[index]);
            }

            calendar.DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
            for (var index = 0; index < invalidIndices.Length; index++)
            {
                var button = (CalendarButton)grid.Children[invalidIndices[index]];
                await Assert.That(button.Content).IsEqualTo(labels[index]);
                await Assert.That(button.DataContext).IsNotNull();
                await Assert.That(button.Opacity).IsEqualTo(1D);
                await Assert.That(button.IsEnabled).IsTrue();
            }
        }
    }

    /// <summary>Overflow day cells use an empty string and recover their dates and labels when the month changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OverflowDaysUseEmptyContentAndRecoverOnNavigation()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified), FirstDayOfWeek = DayOfWeek.Monday };
        var grid = Part<Grid>(Prepare(calendar), MonthViewPart);
        foreach (var extreme in new[] { DateTime.MinValue, DateTime.MaxValue })
        {
            calendar.DisplayDate = extreme;
            var invalidCount = 0;
            foreach (var child in grid.Children)
            {
                if (child is CalendarDayButton { DataContext: null } button)
                {
                    invalidCount++;
                    await Assert.That(button.Content).IsEqualTo(string.Empty);
                    await Assert.That(button.Visibility).IsEqualTo(Visibility.Hidden);
                    await Assert.That(button.IsEnabled).IsFalse();
                }
            }

            await Assert.That(invalidCount > 0).IsTrue();
            calendar.DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
            foreach (var child in grid.Children)
            {
                if (child is CalendarDayButton button)
                {
                    await Assert.That(button.DataContext).IsNotNull();
                    await Assert.That(button.Content is string { Length: > 0 }).IsTrue();
                    await Assert.That(button.Visibility).IsEqualTo(Visibility.Visible);
                    await Assert.That(button.IsEnabled).IsTrue();
                }
            }
        }
    }

    /// <summary>Unrepresentable decade slots preserve their initially empty content when entering the mode directly.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnteringDecadeAtMinimumKeepsUninitializedTileContent()
    {
        var calendar = new Calendar { DisplayDate = DateTime.MinValue, FirstDayOfWeek = DayOfWeek.Monday };
        var item = Prepare(calendar);
        var grid = Part<Grid>(item, YearViewPart);
        var first = (CalendarButton)grid.Children[0];
        var second = (CalendarButton)grid.Children[1];
        await Assert.That(first.Content).IsNull();
        await Assert.That(second.Content).IsNull();
        calendar.DisplayMode = CalendarMode.Decade;
        await Assert.That(first.Content).IsNull();
        await Assert.That(second.Content).IsNull();
        await Assert.That(first.Opacity).IsEqualTo(0D);
        await Assert.That(second.Opacity).IsEqualTo(0D);
    }

    /// <summary>Display bounds make unavailable month and year tiles transparent and clearing them restores opacity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisplayBoundsHidePeriodTilesAndClearingRestoresThem()
    {
        var calendar = new Calendar { DisplayDate = new(2024, 4, 3, 0, 0, 0, DateTimeKind.Unspecified), DisplayMode = CalendarMode.Year };
        var grid = Part<Grid>(Prepare(calendar), YearViewPart);
        foreach (var mode in new[] { CalendarMode.Year, CalendarMode.Decade })
        {
            calendar.DisplayMode = mode;
            calendar.DisplayDate = new(2024, 4, 3, 0, 0, 0, DateTimeKind.Unspecified);
            calendar.DisplayDateStart = new(2024, 4, 3, 0, 0, 0, DateTimeKind.Unspecified);
            calendar.DisplayDateEnd = new(2027, 8, 5, 0, 0, 0, DateTimeKind.Unspecified);
            foreach (var child in grid.Children)
            {
                var button = (CalendarButton)child;
                var date = (DateTime)button.DataContext;
                var available = mode == CalendarMode.Year ? date.Month >= FirstAvailableMonth : date.Year >= FirstAvailableYear && date.Year <= LastAvailableYear;
                await Assert.That(button.IsEnabled).IsEqualTo(available);
                await Assert.That(button.Opacity).IsEqualTo(available ? 1D : 0D);
                await Assert.That(button.Visibility).IsEqualTo(Visibility.Visible);
            }

            calendar.DisplayDateStart = null;
            calendar.DisplayDateEnd = null;
            foreach (var child in grid.Children)
            {
                var button = (CalendarButton)child;
                await Assert.That(button.IsEnabled).IsTrue();
                await Assert.That(button.Opacity).IsEqualTo(1D);
            }
        }
    }

    /// <summary>Calendar-generated valid and overflow day labels preserve an application's binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DayContentRefreshPreservesBindingAtDateBoundary()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified), FirstDayOfWeek = DayOfWeek.Monday };
        var grid = Part<Grid>(Prepare(calendar), MonthViewPart);
        var button = (CalendarDayButton)grid.Children[7];
        _ = BindingOperations.SetBinding(button, ContentControl.ContentProperty, new Binding { Source = "bound label" });
        calendar.DisplayDate = DateTime.MinValue;
        await Assert.That(button.Content).IsEqualTo(string.Empty);
        await Assert.That(BindingOperations.IsDataBound(button, ContentControl.ContentProperty)).IsTrue();
        calendar.DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
        await Assert.That(button.Content).IsEqualTo("26");
        await Assert.That(BindingOperations.IsDataBound(button, ContentControl.ContentProperty)).IsTrue();
    }

    /// <summary>Period highlighting follows the displayed date independently of the selected date, and label refresh preserves bindings.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PeriodHighlightFollowsDisplayDateAndPreservesContentBinding()
    {
        var calendar = new Calendar
        {
            DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified),
            SelectedDate = new(2025, 3, 1, 0, 0, 0, DateTimeKind.Unspecified),
            DisplayMode = CalendarMode.Year,
        };
        var grid = Part<Grid>(Prepare(calendar), YearViewPart);
        calendar.DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
        await Assert.That(((CalendarButton)grid.Children[10]).HasSelectedDays).IsTrue();
        await Assert.That(((CalendarButton)grid.Children[2]).HasSelectedDays).IsFalse();
        var button = (CalendarButton)grid.Children[0];
        _ = BindingOperations.SetBinding(button, ContentControl.ContentProperty, new Binding { Source = "bound label" });
        calendar.DisplayDate = new(2027, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
        await Assert.That(BindingOperations.IsDataBound(button, ContentControl.ContentProperty)).IsTrue();
        calendar.DisplayMode = CalendarMode.Decade;
        await Assert.That(((CalendarButton)grid.Children[8]).HasSelectedDays).IsTrue();
        await Assert.That(((CalendarButton)grid.Children[6]).HasSelectedDays).IsFalse();
        await Assert.That(BindingOperations.IsDataBound(button, ContentControl.ContentProperty)).IsTrue();
    }

    /// <summary>Owner styles reach inactive grids without populating their date labels and local styles retain precedence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerStylesUpdateInactiveCellsWhileLocalStylesRetainPrecedence()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified) };
        var item = Prepare(calendar);
        var period = (CalendarButton)Part<Grid>(item, YearViewPart).Children[0];
        var day = (CalendarDayButton)Part<Grid>(item, MonthViewPart).Children[7];
        var periodStyle = new Style(typeof(CalendarButton));
        var dayStyle = new Style(typeof(CalendarDayButton));
        calendar.CalendarButtonStyle = periodStyle;
        await Assert.That(period.Style).IsSameReferenceAs(periodStyle);
        await Assert.That(period.Content).IsNull();
        calendar.DisplayMode = CalendarMode.Year;
        calendar.CalendarDayButtonStyle = dayStyle;
        await Assert.That(day.Style).IsSameReferenceAs(dayStyle);
        var localStyle = new Style(typeof(CalendarButton));
        period.Style = localStyle;
        calendar.CalendarButtonStyle = new(typeof(CalendarButton));
        await Assert.That(period.Style).IsSameReferenceAs(localStyle);
    }

    /// <summary>Retired cell style bindings keep their original source while replacement cells bind to the owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetiredAndReplacementCellsKeepOwnerStyleBindings()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified) };
        var retired = Prepare(calendar);
        var retiredPeriod = (CalendarButton)Part<Grid>(retired, YearViewPart).Children[0];
        var retiredDay = (CalendarDayButton)Part<Grid>(retired, MonthViewPart).Children[7];
        calendar.Template = new(typeof(Calendar)) { VisualTree = new(typeof(Border)) };
        _ = calendar.ApplyTemplate();
        var periodStyle = new Style(typeof(CalendarButton));
        var dayStyle = new Style(typeof(CalendarDayButton));
        calendar.CalendarButtonStyle = periodStyle;
        calendar.CalendarDayButtonStyle = dayStyle;
        await Assert.That(retiredPeriod.Style).IsSameReferenceAs(periodStyle);
        await Assert.That(retiredDay.Style).IsSameReferenceAs(dayStyle);
        calendar.ClearValue(Control.TemplateProperty);
        var replacement = Prepare(calendar);
        var replacementPeriod = (CalendarButton)Part<Grid>(replacement, YearViewPart).Children[0];
        var replacementDay = (CalendarDayButton)Part<Grid>(replacement, MonthViewPart).Children[7];
        await Assert.That(replacementPeriod.Style).IsSameReferenceAs(periodStyle);
        await Assert.That(replacementDay.Style).IsSameReferenceAs(dayStyle);
        var localStyle = new Style(typeof(CalendarButton));
        retiredPeriod.Style = localStyle;
        var updated = new Style(typeof(CalendarButton));
        calendar.CalendarButtonStyle = updated;
        await Assert.That(retiredPeriod.Style).IsSameReferenceAs(localStyle);
        await Assert.That(replacementPeriod.Style).IsSameReferenceAs(updated);
    }

    /// <summary>Representable days outside display bounds retain the recycled day state while their labels and dates refresh.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HiddenOutOfRangeDaysRetainRecycledState()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified), FirstDayOfWeek = DayOfWeek.Monday };
        calendar.BlackoutDates.Add(new(new(2026, 10, 31, 0, 0, 0, DateTimeKind.Unspecified)));
        var grid = Part<Grid>(Prepare(calendar), MonthViewPart);
        var button = (CalendarDayButton)grid.Children[HiddenDayPosition];
        await Assert.That(button.IsInactive).IsTrue();
        await Assert.That(button.IsBlackedOut).IsTrue();
        Visibility? observedVisibility = null;
        bool? observedEnabled = null;
        button.DataContextChanged += (_, _) =>
        {
            observedVisibility = button.Visibility;
            observedEnabled = button.IsEnabled;
        };
        Visibility? visibilityWhenDisabled = null;
        button.IsEnabledChanged += (_, args) =>
        {
            if (args.NewValue is not false)
            {
                return;
            }

            visibilityWhenDisabled = button.Visibility;
        };
        calendar.DisplayDateStart = new(2026, 12, 10, 0, 0, 0, DateTimeKind.Unspecified);
        await Assert.That(visibilityWhenDisabled).IsEqualTo(Visibility.Visible);
        await Assert.That(observedVisibility).IsEqualTo(Visibility.Hidden);
        await Assert.That(observedEnabled).IsFalse();
        await Assert.That(button.DataContext).IsEqualTo(new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Unspecified));
        await Assert.That(button.Content).IsEqualTo("5");
        await Assert.That(button.Visibility).IsEqualTo(Visibility.Hidden);
        await Assert.That(button.IsInactive).IsTrue();
        await Assert.That(button.IsBlackedOut).IsTrue();
        calendar.DisplayDateStart = null;
        calendar.DisplayDate = new(2026, 12, 14, 0, 0, 0, DateTimeKind.Unspecified);
        await Assert.That(button.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(button.IsInactive).IsFalse();
        await Assert.That(button.IsBlackedOut).IsFalse();
    }

    /// <summary>Data context observers see the refreshed availability before an overflow cell loses or regains its date.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OverflowDataContextObserversSeeUpdatedAvailability()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified), FirstDayOfWeek = DayOfWeek.Monday };
        var grid = Part<Grid>(Prepare(calendar), MonthViewPart);
        var button = (CalendarDayButton)grid.Children[7];
        Visibility? observedVisibility = null;
        bool? observedEnabled = null;
        button.DataContextChanged += (_, _) =>
        {
            observedVisibility = button.Visibility;
            observedEnabled = button.IsEnabled;
        };
        calendar.DisplayDate = DateTime.MinValue;
        await Assert.That(button.DataContext).IsNull();
        await Assert.That(observedVisibility).IsEqualTo(Visibility.Hidden);
        await Assert.That(observedEnabled).IsFalse();
        calendar.DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
        await Assert.That(button.DataContext).IsNotNull();
        await Assert.That(observedVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(observedEnabled).IsTrue();
    }

    /// <summary>Disabling the owning calendar does not make available period tiles transparent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisabledCalendarKeepsAvailablePeriodTilesOpaque()
    {
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified), DisplayMode = CalendarMode.Year, IsEnabled = false };
        var grid = Part<Grid>(Prepare(calendar), YearViewPart);
        foreach (var mode in new[] { CalendarMode.Year, CalendarMode.Decade })
        {
            calendar.DisplayMode = mode;
            calendar.DisplayDate = new(2027, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
            foreach (var child in grid.Children)
            {
                var button = (CalendarButton)child;
                await Assert.That(button.IsEnabled).IsFalse();
                await Assert.That(button.Opacity).IsEqualTo(1D);
            }
        }
    }

    /// <summary>Period selection observers see the previous availability before the refreshed year enables the tile.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PeriodSelectionNotificationPrecedesAvailabilityUpdate()
    {
        var calendar = new Calendar
        {
            DisplayMode = CalendarMode.Year,
            DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified),
            DisplayDateStart = new(2026, 3, 1, 0, 0, 0, DateTimeKind.Unspecified),
        };
        var button = (CalendarButton)Part<Grid>(Prepare(calendar), YearViewPart).Children[0];
        bool? enabledWhenSelected = null;
        double? opacityWhenSelected = null;
        var descriptor = DependencyPropertyDescriptor.FromProperty(CalendarButton.HasSelectedDaysProperty, typeof(CalendarButton))!;
        EventHandler handler = (_, _) =>
        {
            enabledWhenSelected = button.IsEnabled;
            opacityWhenSelected = button.Opacity;
        };
        descriptor.AddValueChanged(button, handler);
        try
        {
            calendar.DisplayDate = new(2027, 1, 14, 0, 0, 0, DateTimeKind.Unspecified);
            await Assert.That(enabledWhenSelected).IsFalse();
            await Assert.That(opacityWhenSelected).IsEqualTo(0D);
            await Assert.That(button.IsEnabled).IsTrue();
        }
        finally
        {
            descriptor.RemoveValueChanged(button, handler);
        }
    }

    /// <summary>Day selection observers see today's state already refreshed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DaySelectionNotificationFollowsTodayUpdate()
    {
        var today = DateTime.Today;
        var calendar = new Calendar { SelectedDate = today, DisplayDate = today.AddMonths(EarlierMonths), FirstDayOfWeek = DayOfWeek.Monday };
        var grid = Part<Grid>(Prepare(calendar), MonthViewPart);
        var first = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var preceding = ((int)first.DayOfWeek + MondayOffset) % DaysPerWeek;
        preceding = preceding == 0 ? DaysPerWeek : preceding;
        var button = (CalendarDayButton)grid.Children[DaysPerWeek + preceding + today.Day - 1];
        bool? todayWhenSelected = null;
        var descriptor = DependencyPropertyDescriptor.FromProperty(CalendarDayButton.IsSelectedProperty, typeof(CalendarDayButton))!;
        EventHandler handler = (_, _) => todayWhenSelected = button.IsToday;
        descriptor.AddValueChanged(button, handler);
        try
        {
            calendar.DisplayDate = today;
            await Assert.That(todayWhenSelected).IsTrue();
        }
        finally
        {
            descriptor.RemoveValueChanged(button, handler);
        }
    }

    /// <summary>Year mode clears the inactive flag of recycled decade tiles.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task YearModeClearsInactiveStateOfRecycledDecadeTiles()
    {
        var calendar = new Calendar { DisplayMode = CalendarMode.Decade, DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified) };
        var grid = Part<Grid>(Prepare(calendar), YearViewPart);
        var first = (CalendarButton)grid.Children[0];
        var last = (CalendarButton)grid.Children[LastPeriodIndex];
        await Assert.That(first.IsInactive).IsTrue();
        await Assert.That(last.IsInactive).IsTrue();
        calendar.DisplayMode = CalendarMode.Year;
        await Assert.That(first.IsInactive).IsFalse();
        await Assert.That(last.IsInactive).IsFalse();
        calendar.DisplayDate = new(2027, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
        await Assert.That(first.IsInactive).IsFalse();
        await Assert.That(last.IsInactive).IsFalse();
    }

    /// <summary>Initializes a detached calendar with its theme.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <returns>The generated item.</returns>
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

    /// <summary>Finds a generated named part.</summary>
    /// <typeparam name="T">The part type.</typeparam>
    /// <param name="item">The item.</param>
    /// <param name="name">The part name.</param>
    /// <returns>The named part.</returns>
    private static T Part<T>(CalendarItem item, string name)
        where T : class => (T)item.Template!.FindName(name, item)!;
}
