// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF corner-radius converter's non-string conversion contract.</summary>
public sealed class CornerRadiusConverterParityTests
{
    /// <summary>The grouped German test value.</summary>
    private const double GroupedValue = 1234.5;

    /// <summary>The uniform numeric value used by the fixtures.</summary>
    private const int Two = 2;

    /// <summary>The third corner value.</summary>
    private const int Three = 3;

    /// <summary>The fourth corner value and number of descriptor arguments.</summary>
    private const int Four = 4;

    /// <summary>The WPF conversion method's value parameter name.</summary>
    private const string ValueParameter = "value";

    /// <summary>An enum tests WPF's type-code capability handling.</summary>
    private enum Example
    {
        /// <summary>The common numeric value.</summary>
        Two = CornerRadiusConverterParityTests.Two,
    }

    /// <summary>German grouping and decimal separators are accepted in radius values as in WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GermanGroupedNumbersAreParsed()
    {
        var converter = new CornerRadiusConverter();
        var result = (CornerRadius)converter.ConvertFrom(null, CultureInfo.GetCultureInfo("de-DE"), "1.234,5;2;3;4")!;
        await Assert.That(result).IsEqualTo(new(GroupedValue, Two, Three, Four));
    }

    /// <summary>Capability checks use WPF's supported type codes and destinations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CapabilitiesMatchWpf()
    {
        var converter = new CornerRadiusConverter();
        Type[] supported = [typeof(string), typeof(decimal), typeof(float), typeof(double), typeof(short), typeof(int), typeof(long), typeof(ushort), typeof(uint), typeof(ulong), typeof(Example)];
        Type[] unsupported = [typeof(bool), typeof(byte), typeof(sbyte), typeof(char), typeof(DateTime), typeof(object), typeof(int?), typeof(CornerRadius)];
        foreach (var type in supported)
        {
            await Assert.That(converter.CanConvertFrom(null, type)).IsTrue();
        }

        foreach (var type in unsupported)
        {
            await Assert.That(converter.CanConvertFrom(null, type)).IsFalse();
        }

        await Assert.That(converter.CanConvertFrom(null, null!)).IsFalse();
        await Assert.That(converter.CanConvertTo(null, typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertTo(null, typeof(InstanceDescriptor))).IsTrue();
        await Assert.That(converter.CanConvertTo(null, typeof(object))).IsFalse();
        await Assert.That(converter.CanConvertTo(null, null)).IsFalse();
    }

    /// <summary>Numeric convertible values produce a uniform radius as in WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NumericInputsProduceUniformRadius()
    {
        var converter = new CornerRadiusConverter();
        foreach (var input in (object[])[(decimal)Two, (float)Two, (double)Two, (short)Two, Two, (long)Two, (ushort)Two, (uint)Two, (ulong)Two, (byte)Two, (sbyte)Two, Example.Two])
        {
            await Assert.That((CornerRadius)converter.ConvertFrom(null, CultureInfo.InvariantCulture, input)!).IsEqualTo(new(Two));
        }

        await Assert.That((CornerRadius)converter.ConvertFrom(null, CultureInfo.InvariantCulture, true)!).IsEqualTo(new(1));
        await Assert.That(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, null!)).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, new())).Throws<InvalidCastException>();
        await Assert.That(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, 'A')).Throws<InvalidCastException>();
    }

    /// <summary>The descriptor uses the four-double constructor and retains corner order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DescriptorReconstructsDistinctCorners()
    {
        var converter = new CornerRadiusConverter();
        var value = new CornerRadius(1, Two, Three, Four);
        var descriptor = (InstanceDescriptor)converter.ConvertTo(null, CultureInfo.InvariantCulture, value, typeof(InstanceDescriptor))!;
        var constructor = typeof(CornerRadius).GetConstructor([typeof(double), typeof(double), typeof(double), typeof(double)]);
        await Assert.That(descriptor.MemberInfo).IsEqualTo(constructor);
        await Assert.That(descriptor.Arguments.Count).IsEqualTo(Four);
        await Assert.That(descriptor.IsComplete).IsTrue();
        await Assert.That((CornerRadius)descriptor.Invoke()!).IsEqualTo(value);
    }

    /// <summary>Value and destination checks preserve WPF's exception precedence and messages.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DestinationValidationMatchesWpf()
    {
        var converter = new CornerRadiusConverter();
        var nullValue = await Assert.That(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, null, null!)).Throws<ArgumentNullException>();
        await Assert.That(nullValue!.ParamName).IsEqualTo(ValueParameter);
        var nullDestination = await Assert.That(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, "wrong", null!)).Throws<ArgumentNullException>();
        await Assert.That(nullDestination!.ParamName).IsEqualTo("destinationType");
        var wrongValue = await Assert.That(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, "wrong", typeof(int))).Throws<ArgumentException>();
        await Assert.That(wrongValue!.ParamName).IsEqualTo(ValueParameter);
        await Assert.That(wrongValue.Message).IsEqualTo(new ArgumentException("Parameter is unexpected type 'System.String'. Expected type is 'System.Windows.CornerRadius'.", ValueParameter).Message);
        var wrongDestination = await Assert.That(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, new CornerRadius(1), typeof(int))).Throws<ArgumentException>();
        await Assert.That(wrongDestination!.ParamName).IsNull();
        await Assert.That(wrongDestination.Message).IsEqualTo("Cannot convert type 'System.Windows.CornerRadius' to 'System.Int32'.");
    }
}
