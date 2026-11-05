// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Data;
using NullableRegistration.ExternalTypes;

namespace RPF.Validation;

/// <summary>Checks generated registrations and the production binding converter.</summary>
public sealed class NullableRegistrationTests
{
    /// <summary>Underlying external types are registered for nullable properties.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NullablePropertyTypesAreRegistered()
    {
        await Assert.That(RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        await Assert.That(RPF.RuntimeTypeRegistry.TryGetRegisteredParsingType(typeof(ParsedValue), out _)).IsTrue();
        await Assert.That(RPF.RuntimeTypeRegistry.TryGetRegisteredParsingType(typeof(ConvertedValue), out _)).IsTrue();
    }

    /// <summary>Parse and TypeConverter paths accept nullable targets in both directions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NullableTargetsConvertThroughUnderlyingTypes()
    {
        const int ParsedForward = 42;
        const int ParsedBack = 43;
        const int ConvertedForward = 44;
        const int ConvertedBack = 45;
        var culture = CultureInfo.InvariantCulture;
        await Assert.That(DefaultValueConverter.Convert("42", typeof(ParsedValue?), culture)).IsEqualTo(new ParsedValue(ParsedForward));
        await Assert.That(DefaultValueConverter.ConvertBack("43", typeof(ParsedValue?), culture)).IsEqualTo(new ParsedValue(ParsedBack));
        await Assert.That(DefaultValueConverter.Convert("44", typeof(ConvertedValue?), culture)).IsEqualTo(new ConvertedValue(ConvertedForward));
        await Assert.That(DefaultValueConverter.ConvertBack("45", typeof(ConvertedValue?), culture)).IsEqualTo(new ConvertedValue(ConvertedBack));
    }

    /// <summary>Null is preserved and invalid input produces the unavailable sentinel.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NullableTargetsPreserveNullAndRejectInvalidInput()
    {
        var culture = CultureInfo.InvariantCulture;
        await Assert.That(DefaultValueConverter.Convert(null, typeof(ParsedValue?), culture)).IsNull();
        await Assert.That(DefaultValueConverter.ConvertBack(null, typeof(ConvertedValue?), culture)).IsNull();
        await Assert.That(DefaultValueConverter.Convert("invalid", typeof(ParsedValue?), culture)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(DefaultValueConverter.ConvertBack("invalid", typeof(ConvertedValue?), culture)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }
}
