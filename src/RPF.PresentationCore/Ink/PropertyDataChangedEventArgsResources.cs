// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Globalization;

namespace System.Windows.Ink;

/// <summary>Supplies localized ink property-change diagnostics.</summary>
internal static class PropertyDataChangedEventArgsResources
{
    /// <summary>Provides the localized diagnostic strings.</summary>
    private static readonly System.Resources.ResourceManager _resources = new(typeof(PropertyDataChangedEventArgsResources));

    /// <summary>Gets the diagnostic used when both changed values are null.</summary>
    internal static string CannotBothBeNull => _resources.GetString(nameof(CannotBothBeNull), CultureInfo.CurrentUICulture)!;

    /// <summary>Formats a diagnostic using the current culture.</summary>
    /// <param name="format">The localized composite format string.</param>
    /// <param name="arg0">The first value to insert into the diagnostic.</param>
    /// <param name="arg1">The second value to insert into the diagnostic.</param>
    /// <returns>The formatted localized diagnostic.</returns>
    internal static string Format(string format, object arg0, object arg1) =>
        string.Format(CultureInfo.CurrentCulture, format, arg0, arg1);
}
