// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Navigation;

#nullable disable annotations
/// <summary>Converts a journal stack into a menu-sized list of entries.</summary>
[Localizability(LocalizationCategory.NeverLocalize)]
public sealed class JournalEntryListConverter : Data.IValueConverter
{
    /// <summary>Converts a journal stack to a limited enumerable.</summary>
    /// <param name="value">The journal stack.</param>
    /// <param name="targetType">The binding target type.</param>
    /// <param name="parameter">The converter parameter.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>The limited entries, or null when the value is not a journal stack.</returns>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        (value as JournalEntryStack)?.GetLimitedJournalEntryStackEnumerable();

    /// <summary>Not supported; the conversion is one way.</summary>
    /// <param name="value">The value.</param>
    /// <param name="targetType">The source type.</param>
    /// <param name="parameter">The converter parameter.</param>
    /// <param name="culture">The culture.</param>
    /// <returns><see cref="Data.Binding.DoNothing"/>.</returns>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Data.Binding.DoNothing;
}
