// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;
using Calendar = System.Windows.Controls.Calendar;

namespace RPF.Presentation.Tests;

/// <summary>Verifies date-control language selection against the same native WPF tests.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class CalendarLanguageTests
{
    /// <summary>The current culture used to distinguish language-specific formatting.</summary>
    private const string EnglishLanguage = "en-US";

    /// <summary>The explicitly selected language.</summary>
    private const string FrenchLanguage = "fr-FR";

    /// <summary>The non-Gregorian language used to verify Gregorian date controls.</summary>
    private const string PersianLanguage = "fa-IR";

    /// <summary>Explicit and inherited language values select the date format and parser.</summary>
    /// <param name="inherited">Whether the language comes from a parent.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrenchLanguageFormatsAndParsesDates(bool inherited)
    {
        using var culture = new CultureScope(EnglishLanguage);
        var french = CultureInfo.GetCultureInfo(FrenchLanguage);
        var date = new DateTime(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
        var picker = new DatePicker { SelectedDateFormat = DatePickerFormat.Short };
        var calendar = new Calendar();
        if (inherited)
        {
            var parent = new StackPanel { Language = XmlLanguage.GetLanguage(FrenchLanguage) };
            _ = parent.Children.Add(picker);
            _ = parent.Children.Add(calendar);
            await Assert.That(calendar.FirstDayOfWeek).IsEqualTo(DayOfWeek.Monday);
        }
        else
        {
            picker.Language = XmlLanguage.GetLanguage(FrenchLanguage);
            calendar.Language = XmlLanguage.GetLanguage(FrenchLanguage);
        }

        picker.SelectedDate = date;
        calendar.SelectedDate = date;
        await Assert.That(picker.Text).IsEqualTo(date.ToString("d", french));
        await Assert.That(picker.ToString()).IsEqualTo(date.ToString(french));
        await Assert.That(calendar.ToString()).IsEqualTo(date.ToString(french));
        await Assert.That(picker.FirstDayOfWeek).IsEqualTo(DayOfWeek.Monday);
        await Assert.That(calendar.FirstDayOfWeek).IsEqualTo(DayOfWeek.Monday);
        picker.Text = "15/11/2026";
        await Assert.That(picker.SelectedDate).IsEqualTo(new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Unspecified));
    }

    /// <summary>The default language uses the current culture even though its tag is en-US.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultLanguageUsesCurrentCulture()
    {
        using var culture = new CultureScope(FrenchLanguage);
        var date = new DateTime(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
        var picker = new DatePicker { SelectedDateFormat = DatePickerFormat.Short, SelectedDate = date };
        var calendar = new Calendar { SelectedDate = date };
        await Assert.That(picker.Language.IetfLanguageTag).IsEqualTo("en-us");
        await Assert.That(picker.Text).IsEqualTo(date.ToString("d", CultureInfo.CurrentCulture));
        await Assert.That(calendar.ToString()).IsEqualTo(date.ToString(CultureInfo.CurrentCulture));
    }

    /// <summary>Language changes update default week starts while retaining existing editor text.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangingLanguageUpdatesDefaultWeekStart()
    {
        using var culture = new CultureScope(EnglishLanguage);
        var date = new DateTime(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
        var picker = new DatePicker { SelectedDateFormat = DatePickerFormat.Short, SelectedDate = date };
        var calendar = new Calendar { SelectedDate = date };
        var originalText = picker.Text;
        picker.Language = XmlLanguage.GetLanguage(FrenchLanguage);
        calendar.Language = XmlLanguage.GetLanguage(FrenchLanguage);
        await Assert.That(picker.FirstDayOfWeek).IsEqualTo(DayOfWeek.Monday);
        await Assert.That(calendar.FirstDayOfWeek).IsEqualTo(DayOfWeek.Monday);
        await Assert.That(picker.Text).IsEqualTo(originalText);
        picker.Language = XmlLanguage.GetLanguage(EnglishLanguage);
        calendar.Language = XmlLanguage.GetLanguage(EnglishLanguage);
        await Assert.That(picker.FirstDayOfWeek).IsEqualTo(DayOfWeek.Sunday);
        await Assert.That(calendar.FirstDayOfWeek).IsEqualTo(DayOfWeek.Sunday);
    }

    /// <summary>Local first-day values take precedence over subsequent language changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangingLanguagePreservesExplicitWeekStart()
    {
        using var culture = new CultureScope(EnglishLanguage);
        var picker = new DatePicker { FirstDayOfWeek = DayOfWeek.Wednesday };
        var calendar = new Calendar { FirstDayOfWeek = DayOfWeek.Wednesday };
        picker.Language = XmlLanguage.GetLanguage(FrenchLanguage);
        calendar.Language = XmlLanguage.GetLanguage(FrenchLanguage);
        await Assert.That(picker.FirstDayOfWeek).IsEqualTo(DayOfWeek.Wednesday);
        await Assert.That(calendar.FirstDayOfWeek).IsEqualTo(DayOfWeek.Wednesday);
    }

    /// <summary>Inherited language changes reach existing date controls.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangingInheritedLanguageUpdatesWeekStartAndSubsequentText()
    {
        using var culture = new CultureScope(EnglishLanguage);
        var parent = new StackPanel { Language = XmlLanguage.GetLanguage(EnglishLanguage) };
        var picker = new DatePicker { SelectedDateFormat = DatePickerFormat.Short };
        var calendar = new Calendar();
        _ = parent.Children.Add(picker);
        _ = parent.Children.Add(calendar);
        parent.Language = XmlLanguage.GetLanguage(FrenchLanguage);
        var date = new DateTime(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
        picker.SelectedDate = date;
        await Assert.That(picker.Text).IsEqualTo(date.ToString("d", CultureInfo.GetCultureInfo(FrenchLanguage)));
        await Assert.That(picker.FirstDayOfWeek).IsEqualTo(DayOfWeek.Monday);
        await Assert.That(calendar.FirstDayOfWeek).IsEqualTo(DayOfWeek.Monday);
    }

    /// <summary>Styled first-day values take precedence over language-derived defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangingLanguagePreservesStyledWeekStart()
    {
        using var culture = new CultureScope(EnglishLanguage);
        var pickerStyle = new Style(typeof(DatePicker));
        pickerStyle.Setters.Add(new Setter(DatePicker.FirstDayOfWeekProperty, DayOfWeek.Thursday));
        var calendarStyle = new Style(typeof(Calendar));
        calendarStyle.Setters.Add(new Setter(Calendar.FirstDayOfWeekProperty, DayOfWeek.Thursday));
        var picker = new DatePicker { Style = pickerStyle, Language = XmlLanguage.GetLanguage(FrenchLanguage) };
        var calendar = new Calendar { Style = calendarStyle, Language = XmlLanguage.GetLanguage(FrenchLanguage) };
        await Assert.That(picker.FirstDayOfWeek).IsEqualTo(DayOfWeek.Thursday);
        await Assert.That(calendar.FirstDayOfWeek).IsEqualTo(DayOfWeek.Thursday);
    }

    /// <summary>A language set by a style selects culture independently of the current culture.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StyledLanguageControlsDateFormatting()
    {
        using var culture = new CultureScope(EnglishLanguage);
        var style = new Style(typeof(DatePicker));
        style.Setters.Add(new Setter(FrameworkElement.LanguageProperty, XmlLanguage.GetLanguage(FrenchLanguage)));
        var date = new DateTime(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
        var picker = new DatePicker { Style = style, SelectedDateFormat = DatePickerFormat.Short, SelectedDate = date };
        await Assert.That(picker.Text).IsEqualTo(date.ToString("d", CultureInfo.GetCultureInfo(FrenchLanguage)));
        await Assert.That(picker.FirstDayOfWeek).IsEqualTo(DayOfWeek.Monday);
    }

    /// <summary>Gregorian date controls select an optional Gregorian calendar for Persian language.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PersianLanguageUsesGregorianCalendar()
    {
        using var culture = new CultureScope(EnglishLanguage);
        var persian = (CultureInfo)CultureInfo.GetCultureInfo(PersianLanguage).Clone();
        persian.DateTimeFormat.Calendar = new GregorianCalendar();
        var date = new DateTime(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
        var picker = new DatePicker { Language = XmlLanguage.GetLanguage(PersianLanguage), SelectedDateFormat = DatePickerFormat.Short, SelectedDate = date };
        var calendar = new Calendar { Language = XmlLanguage.GetLanguage(PersianLanguage), SelectedDate = date };
        await Assert.That(picker.Text).IsEqualTo(date.ToString("d", persian));
        await Assert.That(calendar.ToString()).IsEqualTo(date.ToString(persian));
        picker.Text = new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Unspecified).ToString("d", persian);
        await Assert.That(picker.SelectedDate).IsEqualTo(new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Unspecified));
    }

    /// <summary>Unrecognized private language tags use the native en-US fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnrecognizedLanguageUsesEnglishFallback()
    {
        using var culture = new CultureScope(FrenchLanguage);
        var date = new DateTime(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);
        var picker = new DatePicker { Language = XmlLanguage.GetLanguage("x-private"), SelectedDateFormat = DatePickerFormat.Short, SelectedDate = date };
        await Assert.That(picker.Text).IsEqualTo(date.ToString("d", CultureInfo.GetCultureInfo(EnglishLanguage)));
    }

    /// <summary>Restores the test's execution-context culture after each scenario.</summary>
    private sealed class CultureScope : IDisposable
    {
        /// <summary>The culture inherited by this test's execution context.</summary>
        private readonly CultureInfo _previous = CultureInfo.CurrentCulture;

        /// <summary>Initializes a new instance of the <see cref="CultureScope"/> class.</summary>
        /// <param name="name">The culture name.</param>
        internal CultureScope(string name) => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);

        /// <inheritdoc/>
        public void Dispose() => CultureInfo.CurrentCulture = _previous;
    }
}
