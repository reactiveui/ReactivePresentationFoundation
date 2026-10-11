// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows.Data;

#nullable disable annotations

/// <summary>Converts multiple source values to a target value and back.</summary>
public interface IMultiValueConverter
{
    /// <summary>Combines source values into a target value.</summary>
    /// <param name="values">Source values.</param>
    /// <param name="targetType">Target type.</param>
    /// <param name="parameter">Converter parameter.</param>
    /// <param name="culture">Conversion culture.</param>
    /// <returns>The converted value.</returns>
    object Convert(object[] values, Type targetType, object parameter, Globalization.CultureInfo culture);

    /// <summary>Splits a target value into source values.</summary>
    /// <param name="value">Target value.</param>
    /// <param name="targetTypes">Source types.</param>
    /// <param name="parameter">Converter parameter.</param>
    /// <param name="culture">Conversion culture.</param>
    /// <returns>The converted source values.</returns>
    object[] ConvertBack(object value, Type[] targetTypes, object parameter, Globalization.CultureInfo culture);
}

#nullable restore annotations
