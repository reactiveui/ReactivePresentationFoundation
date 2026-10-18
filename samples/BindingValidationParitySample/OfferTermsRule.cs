// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;

namespace BindingValidationParitySample;

/// <summary>Validates a relationship between two converted values in one binding group.</summary>
public sealed class OfferTermsRule : ValidationRule
{
    /// <summary>The price threshold that activates the minimum availability rule.</summary>
    private const int LongOfferPriceThreshold = 100;

    /// <summary>The minimum availability for an offer above the threshold.</summary>
    private const int LongOfferMinimumDays = 7;

    /// <summary>Initializes a new instance of the <see cref="OfferTermsRule"/> class.</summary>
    public OfferTermsRule()
        : base(ValidationStep.ConvertedProposedValue, false)
    {
    }

    /// <summary>Gets or sets the model whose proposed values are inspected.</summary>
    public OfferTermsModel? Item { get; set; }

    /// <inheritdoc/>
    public override ValidationResult Validate(object? value, CultureInfo cultureInfo) => ValidationResult.ValidResult;

    /// <inheritdoc/>
    public override ValidationResult Validate(object? value, CultureInfo cultureInfo, BindingGroup owner)
    {
        if (Item is null ||
            !owner.TryGetValue(Item, nameof(OfferTermsModel.Price), out var priceValue) ||
            !owner.TryGetValue(Item, nameof(OfferTermsModel.DaysAvailable), out var daysValue) ||
            priceValue is not int price ||
            daysValue is not int days)
        {
            return new(false, "Both offer values must be valid integers.");
        }

        return price > LongOfferPriceThreshold && days < LongOfferMinimumDays
            ? new(false, "Offers above 100 must remain available for at least seven days.")
            : ValidationResult.ValidResult;
    }
}
