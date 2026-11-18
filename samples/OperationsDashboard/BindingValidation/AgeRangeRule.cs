// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;

namespace BindingValidationParitySample;

/// <summary>Validates numeric text against an inclusive age range.</summary>
public sealed class AgeRangeRule : ValidationRule
{
    /// <summary>Gets or sets the inclusive lower boundary.</summary>
    public int Minimum { get; set; } = 21;

    /// <summary>Gets or sets the inclusive upper boundary.</summary>
    public int Maximum { get; set; } = 130;

    /// <inheritdoc/>
    public override ValidationResult Validate(object? value, CultureInfo cultureInfo)
    {
        if (!int.TryParse(value as string, NumberStyles.Integer, cultureInfo, out var age))
        {
            return new(false, "Age must contain only an integer value.");
        }

        return age >= Minimum && age <= Maximum
            ? ValidationResult.ValidResult
            : new(false, $"Age must be between {Minimum} and {Maximum}.");
    }
}
