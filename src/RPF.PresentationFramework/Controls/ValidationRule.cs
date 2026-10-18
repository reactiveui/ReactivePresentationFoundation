// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Defines application validation for a proposed binding value.</summary>
public abstract class ValidationRule
{
    /// <summary>Initializes a new instance of the <see cref="ValidationRule"/> class.</summary>
    protected ValidationRule()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ValidationRule"/> class.</summary>
    /// <param name="validationStep">The transfer step at which the rule runs.</param>
    /// <param name="validatesOnTargetUpdated">Whether the rule also runs when the source updates the target.</param>
    protected ValidationRule(ValidationStep validationStep, bool validatesOnTargetUpdated)
    {
        ValidationStep = validationStep;
        ValidatesOnTargetUpdated = validatesOnTargetUpdated;
    }

    /// <summary>Gets or sets the transfer step at which this rule runs.</summary>
    public ValidationStep ValidationStep { get; set; }

    /// <summary>Gets or sets whether the rule also runs when the source updates the target.</summary>
    public bool ValidatesOnTargetUpdated { get; set; }

    /// <summary>Validates a proposed value.</summary>
    /// <param name="value">The value being transferred.</param>
    /// <param name="cultureInfo">The binding conversion culture.</param>
    /// <returns>The validation result.</returns>
    public abstract ValidationResult Validate(object? value, Globalization.CultureInfo cultureInfo);

    /// <summary>Validates a proposed value with access to its binding expression.</summary>
    /// <param name="value">The value being transferred.</param>
    /// <param name="cultureInfo">The binding conversion culture.</param>
    /// <param name="owner">The binding expression performing the transfer.</param>
    /// <returns>The validation result.</returns>
    public virtual ValidationResult Validate(object? value, Globalization.CultureInfo cultureInfo, Data.BindingExpressionBase owner) =>
        Validate(ValidationStep is ValidationStep.UpdatedValue or ValidationStep.CommittedValue ? owner : value, cultureInfo);

    /// <summary>Validates a proposed value with access to its binding group.</summary>
    /// <param name="value">The value being transferred.</param>
    /// <param name="cultureInfo">The binding conversion culture.</param>
    /// <param name="owner">The binding group performing the transaction.</param>
    /// <returns>The validation result.</returns>
    public virtual ValidationResult Validate(object? value, Globalization.CultureInfo cultureInfo, Data.BindingGroup owner) =>
        Validate(ValidationStep is ValidationStep.UpdatedValue or ValidationStep.CommittedValue ? owner : value, cultureInfo);
}
