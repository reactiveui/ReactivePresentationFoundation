// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using RPF.Core.CompiledBindings;

namespace RPF.Core.Tests;

/// <summary>Checks native-safe default scalar conversions and failures.</summary>
public sealed class CompiledBindingConversionTests
{
    /// <summary>The numeric source value.</summary>
    private const decimal Number = 12.5M;

    /// <summary>Checks scalar formatting and parsing honor the explicit binding culture.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NumericConversionUsesExplicitCulture()
    {
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        var formatted = CompiledBindingConversion.TryConvert(Number, typeof(string), culture, out var text);
        var parsed = CompiledBindingConversion.TryConvert(text, typeof(decimal), culture, out var value);
        await Assert.That(formatted).IsTrue();
        await Assert.That(text).IsEqualTo("12,5");
        await Assert.That(parsed).IsTrue();
        await Assert.That(value).IsEqualTo(Number);
    }

    /// <summary>Checks null and empty nullable input remain distinct from nonnullable failures.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullableInputAndInvalidScalarsHaveExplicitAvailability()
    {
        var culture = CultureInfo.InvariantCulture;
        var nullable = CompiledBindingConversion.TryConvert(string.Empty, typeof(int?), culture, out var value);
        var nonnullable = CompiledBindingConversion.TryConvert(null, typeof(int), culture, out _);
        var invalid = CompiledBindingConversion.TryConvert("not a number", typeof(int), culture, out _);
        var overflow = CompiledBindingConversion.TryConvert(ulong.MaxValue, typeof(byte), culture, out _);
        await Assert.That(nullable).IsTrue();
        await Assert.That(value).IsNull();
        await Assert.That(nonnullable).IsFalse();
        await Assert.That(invalid).IsFalse();
        await Assert.That(overflow).IsFalse();
    }

    /// <summary>Checks enum conversion is supported without a type converter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnumAndBooleanConversionsUseKnownScalarRules()
    {
        var culture = CultureInfo.InvariantCulture;
        var parsed = CompiledBindingConversion.TryConvert("friday", typeof(DayOfWeek), culture, out var day);
        var boolean = CompiledBindingConversion.TryConvert("True", typeof(bool), culture, out var flag);
        await Assert.That(parsed).IsTrue();
        await Assert.That(day).IsEqualTo(DayOfWeek.Friday);
        await Assert.That(boolean).IsTrue();
        await Assert.That((bool)flag!).IsTrue();
    }

    /// <summary>Checks URI, duration, and date-only scalars avoid TypeDescriptor discovery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrameworkScalarsParseWithoutReflectionConverters()
    {
        var culture = CultureInfo.InvariantCulture;
        var uri = CompiledBindingConversion.TryConvert("https://example.com/", typeof(Uri), culture, out var address);
        var duration = CompiledBindingConversion.TryConvert("01:00:00", typeof(TimeSpan), culture, out var time);
        var date = CompiledBindingConversion.TryConvert("2026-10-23", typeof(DateOnly), culture, out var day);
        await Assert.That(uri).IsTrue();
        await Assert.That(address is Uri).IsTrue();
        await Assert.That(duration).IsTrue();
        await Assert.That(time).IsEqualTo(TimeSpan.FromHours(1));
        await Assert.That(date).IsTrue();
        await Assert.That(day is DateOnly).IsTrue();
    }

    /// <summary>Checks available null results compare differently from unavailable results.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypedResultEqualityIncludesAvailability()
    {
        CompiledBindingValue<string?> unavailable = default;
        var availableNull = CompiledBindingValue.From<string?>(null);
        await Assert.That(unavailable == availableNull).IsFalse();
        await Assert.That(availableNull != unavailable).IsTrue();
        await Assert.That(availableNull.Equals(new(null))).IsTrue();
        await Assert.That(availableNull.Equals((object)availableNull)).IsTrue();
        await Assert.That(unavailable.GetHashCode()).IsEqualTo(0);
    }
}
