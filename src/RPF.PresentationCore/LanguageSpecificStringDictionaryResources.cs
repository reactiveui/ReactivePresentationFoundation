// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Globalization;
using System.Resources;

namespace System.Windows.Media;

/// <summary>Supplies the canonical localized language-dictionary diagnostics.</summary>
internal static class LanguageSpecificStringDictionaryResources
{
    /// <summary>Loads neutral diagnostics and retained satellite resources.</summary>
    private static readonly ResourceManager _resources = new(typeof(LanguageSpecificStringDictionaryResources));

    /// <summary>Gets the incompatible-type diagnostic.</summary>
    internal static string CannotConvertType => _resources.GetString(nameof(CannotConvertType), CultureInfo.CurrentUICulture)!;

    /// <summary>Gets the multidimensional-array diagnostic.</summary>
    internal static string Collection_CopyTo_ArrayCannotBeMultidimensional =>
        _resources.GetString(nameof(Collection_CopyTo_ArrayCannotBeMultidimensional), CultureInfo.CurrentUICulture)!;

    /// <summary>Gets the destination-index diagnostic.</summary>
    internal static string Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength =>
        _resources.GetString(nameof(Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength), CultureInfo.CurrentUICulture)!;

    /// <summary>Gets the insufficient-capacity diagnostic.</summary>
    internal static string Collection_CopyTo_NumberOfElementsExceedsArrayLength =>
        _resources.GetString(nameof(Collection_CopyTo_NumberOfElementsExceedsArrayLength), CultureInfo.CurrentUICulture)!;

    /// <summary>Gets the inactive-enumerator diagnostic.</summary>
    internal static string Enumerator_VerifyContext => _resources.GetString(nameof(Enumerator_VerifyContext), CultureInfo.CurrentUICulture)!;

    /// <summary>Gets the incompatible-value diagnostic.</summary>
    internal static string UnexpectedParameterType => _resources.GetString(nameof(UnexpectedParameterType), CultureInfo.CurrentUICulture)!;

    /// <summary>Formats a localized diagnostic in the current formatting culture.</summary>
    /// <param name="format">The localized composite format.</param>
    /// <param name="args">The diagnostic arguments.</param>
    /// <returns>The formatted diagnostic.</returns>
    internal static string Format(string format, params object[] args) => string.Format(CultureInfo.CurrentCulture, format, args);
}
