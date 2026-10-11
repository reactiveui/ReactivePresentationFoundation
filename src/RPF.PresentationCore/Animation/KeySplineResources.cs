// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable
using System.Globalization;

namespace System.Windows.Media.Animation;

/// <summary>Supplies spline diagnostics and the existing localized tokenizer resources.</summary>
internal static class KeySplineResources
{
    /// <summary>Provides the localized spline diagnostic strings.</summary>
    private static readonly System.Resources.ResourceManager _resources = new(typeof(KeySplineResources));

    /// <summary>Provides the existing localized tokenizer diagnostic strings.</summary>
    private static readonly System.Resources.ResourceManager _tokens = new(typeof(MediaCollectionTokens));

    /// <summary>Gets the diagnostic for an invalid spline control coordinate.</summary>
    internal static string Animation_KeySpline_InvalidValue => _resources.GetString(nameof(Animation_KeySpline_InvalidValue), CultureInfo.CurrentUICulture);

    /// <summary>Gets the diagnostic for an unsupported source conversion.</summary>
    internal static string Converter_ConvertFromNotSupported => _resources.GetString(nameof(Converter_ConvertFromNotSupported), CultureInfo.CurrentUICulture);

    /// <summary>Formats a diagnostic using the current culture.</summary>
    /// <param name="format">The localized composite format string.</param>
    /// <param name="args">The values to insert into the diagnostic.</param>
    /// <returns>The formatted localized diagnostic.</returns>
    internal static string Format(string format, params object[] args) => string.Format(CultureInfo.CurrentCulture, format, args);

    /// <summary>Retrieves and formats a localized tokenizer diagnostic.</summary>
    /// <param name="key">The existing tokenizer resource key.</param>
    /// <param name="args">The values to insert into the diagnostic.</param>
    /// <returns>The formatted localized tokenizer diagnostic.</returns>
    internal static string TokenError(string key, params object[] args) => Format(_tokens.GetString(key, CultureInfo.CurrentUICulture), args);
}
