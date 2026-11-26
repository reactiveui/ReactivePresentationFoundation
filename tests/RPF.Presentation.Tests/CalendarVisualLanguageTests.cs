// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;
using Calendar = System.Windows.Controls.Calendar;

namespace RPF.Presentation.Tests;

/// <summary>Exercises language selection in the calendar's generated labels.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#else
[TUnit.Core.Executors.TestExecutor<CalendarPresentationTestExecutor>]
[NotInParallel]
#endif
public sealed class CalendarVisualLanguageTests
{
    /// <summary>The French language tag.</summary>
    private const string FrenchLanguage = "fr-FR";

    /// <summary>The English language tag.</summary>
    private const string EnglishLanguage = "en-US";

    /// <summary>The layout constraint.</summary>
    private const int LayoutSize = 300;

    /// <summary>The header part name.</summary>
    private const string HeaderPart = "PART_HeaderButton";

    /// <summary>The month view part name.</summary>
    private const string MonthViewPart = "PART_MonthView";

    /// <summary>The year view part name.</summary>
    private const string YearViewPart = "PART_YearView";

    /// <summary>An item-specific language formats its weekday labels independently of the owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CalendarItemLanguageFormatsWeekdayTitles()
    {
        var calendar = new Calendar
        {
            Language = XmlLanguage.GetLanguage(EnglishLanguage),
            DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified),
            FirstDayOfWeek = DayOfWeek.Monday,
        };
        var parent = new StackPanel();
        _ = parent.Children.Add(calendar);
        var item = Prepare(calendar);
        item.Language = XmlLanguage.GetLanguage(FrenchLanguage);
        var grid = Part<Grid>(item, MonthViewPart);
        await Assert.That(((FrameworkElement)grid.Children[0]).DataContext).IsEqualTo(CultureInfo.GetCultureInfo(EnglishLanguage).DateTimeFormat.ShortestDayNames[1]);
        calendar.DisplayDate = calendar.DisplayDate.AddMonths(1);
        await Assert.That(item.Language.GetSpecificCulture().Name).IsEqualTo(FrenchLanguage);
        await Assert.That(((FrameworkElement)grid.Children[0]).DataContext).IsEqualTo(CultureInfo.GetCultureInfo(FrenchLanguage).DateTimeFormat.ShortestDayNames[1]);
    }

    /// <summary>The calendar item's own language formats its month header and year-view month tiles.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CalendarItemLanguageFormatsHeaderAndMonthTiles()
    {
        var parent = new StackPanel();
        var calendar = new Calendar
        {
            Language = XmlLanguage.GetLanguage(EnglishLanguage),
            DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified),
            FirstDayOfWeek = DayOfWeek.Monday,
        };
        _ = parent.Children.Add(calendar);
        var item = Prepare(calendar);
        item.Language = XmlLanguage.GetLanguage(FrenchLanguage);
        await Assert.That(Part<Button>(item, HeaderPart).Content).IsEqualTo(calendar.DisplayDate.ToString("Y", CultureInfo.GetCultureInfo(EnglishLanguage)));
        calendar.DisplayDate = calendar.DisplayDate.AddMonths(1);
        var format = CultureInfo.GetCultureInfo(FrenchLanguage).DateTimeFormat;
        await Assert.That(Part<Button>(item, HeaderPart).Content).IsEqualTo(calendar.DisplayDate.ToString("Y", format));
        calendar.DisplayMode = CalendarMode.Year;
        await Assert.That(((CalendarButton)Part<Grid>(item, YearViewPart).Children[0]).Content).IsEqualTo(format.AbbreviatedMonthNames[0]);
    }

    /// <summary>A right-to-left calendar item reverses the decade header endpoints.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RightToLeftCalendarItemReversesDecadeHeader()
    {
        const int decadeStart = 2020;
        const int decadeEnd = 2029;
        var parent = new StackPanel();
        var calendar = new Calendar
        {
            Language = XmlLanguage.GetLanguage(EnglishLanguage),
            DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified),
            FirstDayOfWeek = DayOfWeek.Monday,
        };
        _ = parent.Children.Add(calendar);
        var item = Prepare(calendar);
        item.Language = XmlLanguage.GetLanguage(FrenchLanguage);
        item.FlowDirection = FlowDirection.RightToLeft;
        calendar.DisplayMode = CalendarMode.Decade;
        var format = CultureInfo.GetCultureInfo(FrenchLanguage).DateTimeFormat;
        await Assert.That(Part<Button>(item, HeaderPart).Content).IsEqualTo($"{decadeEnd.ToString(format)}-{decadeStart.ToString(format)}");
    }

    /// <summary>Inherited language formats the month header, weekday titles, and month tiles.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InheritedLanguageFormatsGeneratedLabels()
    {
        var parent = new StackPanel { Language = XmlLanguage.GetLanguage(FrenchLanguage) };
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified), FirstDayOfWeek = DayOfWeek.Monday };
        _ = parent.Children.Add(calendar);
        var item = Prepare(calendar);
        var format = CultureInfo.GetCultureInfo(FrenchLanguage).DateTimeFormat;
        await Assert.That(Part<Button>(item, HeaderPart).Content).IsEqualTo(calendar.DisplayDate.ToString("Y", format));
        var grid = Part<Grid>(item, MonthViewPart);
        await Assert.That(((FrameworkElement)grid.Children[0]).DataContext ?? (grid.Children[0] as TextBlock)?.Text).IsEqualTo(format.ShortestDayNames[1]);
        calendar.DisplayMode = CalendarMode.Year;
        await Assert.That(((CalendarButton)Part<Grid>(item, YearViewPart).Children[0]).Content).IsEqualTo(format.AbbreviatedMonthNames[0]);
    }

    /// <summary>Explicit week starts defer language label refresh until the displayed date changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitWeekStartDefersLanguageRefreshUntilDateChanges()
    {
        var parent = new StackPanel { Language = XmlLanguage.GetLanguage(EnglishLanguage) };
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified), FirstDayOfWeek = DayOfWeek.Wednesday };
        _ = parent.Children.Add(calendar);
        var item = Prepare(calendar);
        parent.Language = XmlLanguage.GetLanguage(FrenchLanguage);
        await Assert.That(Part<Button>(item, HeaderPart).Content).IsEqualTo(calendar.DisplayDate.ToString("Y", CultureInfo.GetCultureInfo(EnglishLanguage)));
        calendar.DisplayDate = calendar.DisplayDate.AddMonths(1);
        var format = CultureInfo.GetCultureInfo(FrenchLanguage).DateTimeFormat;
        await Assert.That(Part<Button>(item, HeaderPart).Content).IsEqualTo(calendar.DisplayDate.ToString("Y", format));
        var grid = Part<Grid>(item, MonthViewPart);
        await Assert.That(((FrameworkElement)grid.Children[0]).DataContext ?? (grid.Children[0] as TextBlock)?.Text).IsEqualTo(format.ShortestDayNames[3]);
        await Assert.That(calendar.FirstDayOfWeek).IsEqualTo(DayOfWeek.Wednesday);
        calendar.DisplayMode = CalendarMode.Year;
        parent.Language = XmlLanguage.GetLanguage("de-DE");
        calendar.DisplayDate = calendar.DisplayDate.AddYears(1);
        await Assert.That(((CalendarButton)Part<Grid>(item, YearViewPart).Children[2]).Content).IsEqualTo(CultureInfo.GetCultureInfo("de-DE").DateTimeFormat.AbbreviatedMonthNames[2]);
    }

    /// <summary>A language-derived week start refreshes the existing header when language changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultWeekStartRefreshesLabelsOnInheritedLanguageChange()
    {
        var parent = new StackPanel { Language = XmlLanguage.GetLanguage(EnglishLanguage) };
        var calendar = new Calendar { DisplayDate = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified) };
        _ = parent.Children.Add(calendar);
        var item = Prepare(calendar);
        parent.Language = XmlLanguage.GetLanguage(FrenchLanguage);
        await Assert.That(Part<Button>(item, HeaderPart).Content).IsEqualTo(calendar.DisplayDate.ToString("Y", CultureInfo.GetCultureInfo(FrenchLanguage)));
        await Assert.That(calendar.FirstDayOfWeek).IsEqualTo(DayOfWeek.Monday);
    }

    /// <summary>Initializes the detached calendar's theme.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <returns>The generated calendar item.</returns>
    private static CalendarItem Prepare(Calendar calendar)
    {
        calendar.Measure(new(LayoutSize, LayoutSize));
        _ = calendar.ApplyTemplate();
        var item = (CalendarItem)calendar.Template!.FindName("PART_CalendarItem", calendar)!;
        _ = item.ApplyTemplate();
        calendar.Measure(new(LayoutSize, LayoutSize));
        return item;
    }

    /// <summary>Gets a named template part.</summary>
    /// <typeparam name="T">The part type.</typeparam>
    /// <param name="item">The calendar item.</param>
    /// <param name="name">The part name.</param>
    /// <returns>The named part.</returns>
    private static T Part<T>(CalendarItem item, string name)
        where T : class => (T)item.Template!.FindName(name, item)!;
}
