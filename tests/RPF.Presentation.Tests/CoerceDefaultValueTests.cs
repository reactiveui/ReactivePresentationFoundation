// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies a coerce callback receives the default value as its base each time a property without a value is coerced, as in WPF.</summary>
public sealed class CoerceDefaultValueTests
{
    /// <summary>The default of the property.</summary>
    private const int DefaultAmount = 5;

    /// <summary>A limit below the default.</summary>
    private const int LowLimit = 3;

    /// <summary>A limit above the default.</summary>
    private const int HighLimit = 10;

    /// <summary>Verifies raising the limit again returns the default, and the callback saw the default as its base.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoercingAgainStartsFromTheDefault()
    {
        var owner = new Limited { Limit = LowLimit };
        owner.CoerceValue(Limited.AmountProperty);
        var limited = owner.Amount;
        owner.Limit = HighLimit;
        owner.CoerceValue(Limited.AmountProperty);

        await Assert.That(limited).IsEqualTo(LowLimit);
        await Assert.That(owner.LastBase).IsEqualTo(DefaultAmount);
        await Assert.That(owner.Amount).IsEqualTo(DefaultAmount);
    }

    /// <summary>An object whose amount is limited by a coerce callback.</summary>
    private sealed class Limited : DependencyObject
    {
        /// <summary>Identifies the amount.</summary>
        internal static readonly DependencyProperty AmountProperty = DependencyProperty.Register(
            nameof(Amount),
            typeof(int),
            typeof(Limited),
            new(
                DefaultAmount,
                null,
                static (d, baseValue) =>
                {
                    var owner = (Limited)d;
                    owner.LastBase = (int)baseValue!;
                    return Math.Min((int)baseValue!, owner.Limit);
                }));

        /// <summary>Gets or sets the limit of the amount.</summary>
        internal int Limit { get; set; } = HighLimit;

        /// <summary>Gets the base value the callback was last given.</summary>
        internal int LastBase { get; private set; }

        /// <summary>Gets the amount.</summary>
        internal int Amount => (int)GetValue(AmountProperty);
    }
}
