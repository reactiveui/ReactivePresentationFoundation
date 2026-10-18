// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Globalization;
using System.Resources;

namespace System.Windows.Media;

#nullable disable

/// <summary>Supplies the canonical localized composite-font map diagnostics.</summary>
internal static class FontFamilyMapResources
{
    /// <summary>Loads the neutral and thirteen canonical satellite resources.</summary>
    private static readonly ResourceManager _resources = new(typeof(FontFamilyMapResources));

    /// <summary>Gets the diagnostic for invalid Unicode range syntax.</summary>
    internal static string CompositeFontInvalidUnicodeRange => _resources.GetString(nameof(CompositeFontInvalidUnicodeRange), CultureInfo.CurrentUICulture);

    /// <summary>Gets the diagnostic for a NaN property value.</summary>
    internal static string PropertyValueCannotBeNaN => _resources.GetString(nameof(PropertyValueCannotBeNaN), CultureInfo.CurrentUICulture);

    /// <summary>Gets the diagnostic for a nonpositive property value.</summary>
    internal static string PropertyMustBeGreaterThanZero => _resources.GetString(nameof(PropertyMustBeGreaterThanZero), CultureInfo.CurrentUICulture);

    /// <summary>Formats a diagnostic with the current formatting culture.</summary>
    /// <param name="format">The localized format string.</param>
    /// <param name="args">The diagnostic arguments.</param>
    /// <returns>The formatted diagnostic.</returns>
    internal static string Format(
        string format,
        params object[] args) => string.Format(CultureInfo.CurrentCulture, format, args);
}
