// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Identifies a validation error caused by an implicit or application converter failure.</summary>
internal sealed class ConversionValidationRule : ValidationRule
{
    /// <summary>The shared conversion-failure rule.</summary>
    internal static readonly ConversionValidationRule Instance = new();

    /// <summary>Initializes a new instance of the <see cref="ConversionValidationRule"/> class.</summary>
    private ConversionValidationRule()
        : base(ValidationStep.ConvertedProposedValue, false)
    {
    }

    /// <inheritdoc/>
    public override ValidationResult Validate(object? value, Globalization.CultureInfo cultureInfo) => ValidationResult.ValidResult;
}
