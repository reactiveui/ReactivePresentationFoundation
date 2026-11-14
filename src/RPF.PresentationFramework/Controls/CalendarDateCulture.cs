// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Controls;

/// <summary>Resolves the Gregorian date format shared by calendars and date pickers.</summary>
internal static class CalendarDateCulture
{
    /// <summary>Gets the element's language culture, retaining the current culture for default language values.</summary>
    /// <param name="element">The date control.</param>
    /// <returns>The culture selected by the effective language value.</returns>
    internal static CultureInfo GetCulture(FrameworkElement element)
    {
        if (DependencyPropertyHelper.GetValueSource(element, FrameworkElement.LanguageProperty).BaseValueSource == BaseValueSource.Default)
        {
            return CultureInfo.CurrentCulture;
        }

        try
        {
            return element.Language.GetSpecificCulture();
        }
        catch (InvalidOperationException)
        {
            return CultureInfo.GetCultureInfo("en-US");
        }
    }

    /// <summary>Gets the Gregorian date format used by WPF date controls.</summary>
    /// <param name="culture">The language culture.</param>
    /// <returns>A compatible date format without modifying the culture.</returns>
    internal static DateTimeFormatInfo GetDateFormat(CultureInfo culture)
    {
        if (culture.Calendar is GregorianCalendar)
        {
            return culture.DateTimeFormat;
        }

        var calendars = culture.OptionalCalendars;
        var gregorian = Array.Find(calendars, static calendar => calendar is GregorianCalendar { CalendarType: GregorianCalendarTypes.Localized }) as GregorianCalendar
            ?? Array.Find(calendars, static calendar => calendar is GregorianCalendar) as GregorianCalendar;

        var format = (DateTimeFormatInfo)(gregorian is null ? CultureInfo.InvariantCulture.DateTimeFormat : culture.DateTimeFormat).Clone();
        format.Calendar = gregorian ?? new GregorianCalendar();
        return format;
    }

    /// <summary>Gets the effective date format for a control.</summary>
    /// <param name="element">The date control.</param>
    /// <returns>The control's Gregorian date format.</returns>
    internal static DateTimeFormatInfo GetDateFormat(FrameworkElement element) => GetDateFormat(GetCulture(element));
}
