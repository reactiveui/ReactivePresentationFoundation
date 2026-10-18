// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Globalization;
using System.Resources;

namespace System.Windows.Media;

#nullable disable

/// <summary>Supplies the canonical localized device-font metric diagnostics.</summary>
internal static class CharacterMetricsResources
{
    /// <summary>Loads the neutral diagnostics and their retained satellite resources.</summary>
    private static readonly ResourceManager _resources = new(typeof(CharacterMetricsResources));

    /// <summary>Gets the diagnostic for an unparseable numeric field.</summary>
    internal static string CannotConvertStringToType => _resources.GetString(nameof(CannotConvertStringToType), CultureInfo.CurrentUICulture);

    /// <summary>Gets the diagnostic for an omitted required field.</summary>
    internal static string CharacterMetrics_MissingRequiredField => _resources.GetString(nameof(CharacterMetrics_MissingRequiredField), CultureInfo.CurrentUICulture);

    /// <summary>Gets the diagnostic for a negative horizontal advance.</summary>
    internal static string CharacterMetrics_NegativeHorizontalAdvance => _resources.GetString(nameof(CharacterMetrics_NegativeHorizontalAdvance), CultureInfo.CurrentUICulture);

    /// <summary>Gets the diagnostic for a negative vertical advance.</summary>
    internal static string CharacterMetrics_NegativeVerticalAdvance => _resources.GetString(nameof(CharacterMetrics_NegativeVerticalAdvance), CultureInfo.CurrentUICulture);

    /// <summary>Gets the diagnostic for excess fields.</summary>
    internal static string CharacterMetrics_TooManyFields => _resources.GetString(nameof(CharacterMetrics_TooManyFields), CultureInfo.CurrentUICulture);

    /// <summary>Gets the diagnostic for a negative required value.</summary>
    internal static string PropertyCannotBeNegative => _resources.GetString(nameof(PropertyCannotBeNegative), CultureInfo.CurrentUICulture);

    /// <summary>Gets the diagnostic for a value that is not a number.</summary>
    internal static string PropertyValueCannotBeNaN => _resources.GetString(nameof(PropertyValueCannotBeNaN), CultureInfo.CurrentUICulture);

    /// <summary>Formats a diagnostic using the caller's current formatting culture.</summary>
    /// <param name="format">The localized composite format.</param>
    /// <param name="args">The diagnostic arguments.</param>
    /// <returns>The formatted diagnostic.</returns>
    internal static string Format(string format, params object[] args) => string.Format(CultureInfo.CurrentCulture, format, args);
}
