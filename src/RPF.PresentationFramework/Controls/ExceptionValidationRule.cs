// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Requests conversion of source-update exceptions into validation errors.</summary>
public sealed class ExceptionValidationRule : ValidationRule
{
    /// <summary>The shared rule used by the binding exception-validation flag.</summary>
    internal static readonly ExceptionValidationRule Instance = new();

    /// <inheritdoc/>
    public override ValidationResult Validate(object value, Globalization.CultureInfo cultureInfo) => ValidationResult.ValidResult;
}
