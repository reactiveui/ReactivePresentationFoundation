// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Globalization;
using System.Resources;

namespace System.Windows.Media;

#nullable disable

/// <summary>Supplies the canonical localized family-typeface diagnostics.</summary>
internal static class FamilyTypefaceResources
{
    /// <summary>Loads neutral diagnostics and their retained satellite resources.</summary>
    private static readonly ResourceManager _resources = new(typeof(FamilyTypefaceResources));

    /// <summary>Gets the diagnostic for an undefined metric.</summary>
    internal static string PropertyValueCannotBeNaN =>
        _resources.GetString(nameof(PropertyValueCannotBeNaN), CultureInfo.CurrentUICulture);

    /// <summary>Gets the diagnostic for a nonpositive thickness or height.</summary>
    internal static string PropertyMustBeGreaterThanZero =>
        _resources.GetString(nameof(PropertyMustBeGreaterThanZero), CultureInfo.CurrentUICulture);

    /// <summary>Formats a localized diagnostic using the current formatting culture.</summary>
    /// <param name="format">The localized composite format.</param>
    /// <param name="args">The diagnostic arguments.</param>
    /// <returns>The formatted diagnostic.</returns>
    internal static string Format(string format, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, format, args);
}
