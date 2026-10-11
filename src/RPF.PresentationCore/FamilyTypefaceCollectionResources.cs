// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Globalization;
using System.Resources;

namespace System.Windows.Media;

#nullable disable

/// <summary>Supplies the canonical localized family-typeface collection diagnostics.</summary>
internal static class FamilyTypefaceCollectionResources
{
    /// <summary>Loads neutral diagnostics and their retained satellite resources.</summary>
    private static readonly ResourceManager _resources = new(typeof(FamilyTypefaceCollectionResources));

    /// <summary>Gets the diagnostic for equal style, weight and stretch during insertion.</summary>
    internal static string CompositeFont_DuplicateTypeface => _resources.GetString(nameof(CompositeFont_DuplicateTypeface), CultureInfo.CurrentUICulture);

    /// <summary>Gets the diagnostic for an incompatible value or array element type.</summary>
    internal static string CannotConvertType => _resources.GetString(nameof(CannotConvertType), CultureInfo.CurrentUICulture);

    /// <summary>Gets the diagnostic for a multidimensional destination array.</summary>
    internal static string Collection_CopyTo_ArrayCannotBeMultidimensional => _resources.GetString(nameof(Collection_CopyTo_ArrayCannotBeMultidimensional), CultureInfo.CurrentUICulture);

    /// <summary>Gets the diagnostic for an index outside the destination array.</summary>
    internal static string Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength => _resources.GetString(nameof(Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength), CultureInfo.CurrentUICulture);

    /// <summary>Gets the diagnostic for insufficient destination space.</summary>
    internal static string Collection_CopyTo_NumberOfElementsExceedsArrayLength => _resources.GetString(nameof(Collection_CopyTo_NumberOfElementsExceedsArrayLength), CultureInfo.CurrentUICulture);

    /// <summary>Gets the diagnostic for a nongeneric enumerator without a current face.</summary>
    internal static string Enumerator_VerifyContext => _resources.GetString(nameof(Enumerator_VerifyContext), CultureInfo.CurrentUICulture);

    /// <summary>Formats a localized diagnostic using the current formatting culture.</summary>
    /// <param name="format">The localized composite format.</param>
    /// <param name="args">The diagnostic arguments.</param>
    /// <returns>The formatted diagnostic.</returns>
    internal static string Format(string format, params object[] args) => string.Format(CultureInfo.CurrentCulture, format, args);
}
