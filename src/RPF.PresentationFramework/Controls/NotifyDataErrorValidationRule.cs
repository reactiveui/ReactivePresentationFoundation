// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Identifies validation errors supplied through <see cref="ComponentModel.INotifyDataErrorInfo"/>.</summary>
public sealed class NotifyDataErrorValidationRule : ValidationRule
{
    /// <summary>Stores the shared binding-engine rule.</summary>
    internal static readonly NotifyDataErrorValidationRule Instance = new();

    /// <summary>Initializes a new instance of the <see cref="NotifyDataErrorValidationRule"/> class.</summary>
    public NotifyDataErrorValidationRule()
        : base(ValidationStep.UpdatedValue, true)
    {
    }

    /// <inheritdoc/>
    public override ValidationResult Validate(object value, Globalization.CultureInfo cultureInfo) => ValidationResult.ValidResult;
}
