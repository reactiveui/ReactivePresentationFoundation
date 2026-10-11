// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF thickness converter's non-string conversion contract.</summary>
public sealed class ThicknessConverterParityTests
{
    /// <summary>The grouped German test value.</summary>
    private const double GroupedValue = 1234.5;

    /// <summary>The culture used by grouped-value tests.</summary>
    private const string GermanCulture = "de-DE";

    /// <summary>The common numeric test value.</summary>
    private const int Two = 2;

    /// <summary>The third edge in the descriptor fixture.</summary>
    private const int Three = 3;

    /// <summary>The fourth edge and constructor argument count.</summary>
    private const int Four = 4;

    /// <summary>A fractional edge that exercises the culture-specific decimal separator.</summary>
    private const double FractionalEdge = 1.5;

    /// <summary>The null value parameter name used by the WPF conversion method.</summary>
    private const string ValueParameter = "value";

    /// <summary>An enum tests the underlying type code and convertible runtime behavior.</summary>
    private enum Example
    {
        /// <summary>The common numeric test value.</summary>
        Two = ThicknessConverterParityTests.Two,
    }

    /// <summary>Grouped numbers and bare length units follow the WPF length parser.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupedNumbersAndBareUnitsAreParsed()
    {
        var converter = new ThicknessConverter();
        var culture = CultureInfo.GetCultureInfo(GermanCulture);
        var grouped = (Thickness)converter.ConvertFrom(null, culture, "1.234,5px;2;3;4")!;
        await Assert.That(grouped).IsEqualTo(new(GroupedValue, Two, Three, Four));
        foreach (var unit in new[] { "px", "in", "cm", "pt" })
        {
            var result = (Thickness)converter.ConvertFrom(null, culture, unit)!;
            await Assert.That(result).IsEqualTo(new(0));
        }
    }

    /// <summary>Capability checks use WPF's exact supported type-code set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceCapabilitiesMatchWpfTypeCodes()
    {
        var converter = new ThicknessConverter();
        Type[] supported =
        [
            typeof(string), typeof(decimal), typeof(float), typeof(double), typeof(short), typeof(int), typeof(long),
            typeof(ushort), typeof(uint), typeof(ulong), typeof(Example),
        ];
        Type[] unsupported =
        [
            typeof(bool), typeof(byte), typeof(sbyte), typeof(char), typeof(DateTime), typeof(object), typeof(int?), typeof(Thickness),
        ];
        foreach (var type in supported)
        {
            await Assert.That(converter.CanConvertFrom(null, type)).IsTrue();
        }

        foreach (var type in unsupported)
        {
            await Assert.That(converter.CanConvertFrom(null, type)).IsFalse();
        }

        await Assert.That(converter.CanConvertFrom(null, null!)).IsFalse();
    }

    /// <summary>Runtime conversion accepts convertible values even when capability reporting excludes their type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NumericInputsProduceUniformThickness()
    {
        var converter = new ThicknessConverter();
        object[] inputs =
        [
            (decimal)Two, (float)Two, (double)Two, (short)Two, Two, (long)Two, (ushort)Two,
            (uint)Two, (ulong)Two, (byte)Two, (sbyte)Two, Example.Two,
        ];
        foreach (var input in inputs)
        {
            var actual = (Thickness)converter.ConvertFrom(null, CultureInfo.InvariantCulture, input)!;
            await Assert.That(actual).IsEqualTo(new(Two));
        }

        var boolean = (Thickness)converter.ConvertFrom(null, CultureInfo.InvariantCulture, true)!;
        await Assert.That(boolean).IsEqualTo(new(1));
        await Assert.That(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, null!)).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, new())).Throws<InvalidCastException>();
    }

    /// <summary>Runtime conversion rejects values without an IConvertible double conversion using the WPF cast exception.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedRuntimeInputsThrowInvalidCast()
    {
        var converter = new ThicknessConverter();
        await Assert.That(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, 'A')).Throws<InvalidCastException>();
        await Assert.That(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, DateTime.MinValue)).Throws<InvalidCastException>();
        await Assert.That(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, new Thickness(1))).Throws<InvalidCastException>();
    }

    /// <summary>Runtime conversion forwards the exact supplied culture to custom convertible values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomConvertibleReceivesSuppliedCulture()
    {
        var converter = new ThicknessConverter();
        var culture = CultureInfo.GetCultureInfo(GermanCulture);
        var input = new CultureProbe();
        var converted = (Thickness)converter.ConvertFrom(null, culture, input)!;
        await Assert.That(converter.CanConvertFrom(null, typeof(CultureProbe))).IsFalse();
        await Assert.That(input.Provider).IsSameReferenceAs(culture);
        await Assert.That(converted).IsEqualTo(new(Two));
    }

    /// <summary>Only string and construction-descriptor destination types are advertised.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DestinationCapabilitiesMatchWpf()
    {
        var converter = new ThicknessConverter();
        await Assert.That(converter.CanConvertTo(null, typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertTo(null, typeof(InstanceDescriptor))).IsTrue();
        await Assert.That(converter.CanConvertTo(null, typeof(object))).IsFalse();
        await Assert.That(converter.CanConvertTo(null, typeof(int))).IsFalse();
        await Assert.That(converter.CanConvertTo(null, null)).IsFalse();
    }

    /// <summary>The descriptor selects WPF's four-double constructor and preserves edge order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DescriptorReconstructsDistinctEdges()
    {
        var converter = new ThicknessConverter();
        var value = new Thickness(1, Two, Three, Four);
        var descriptor = (InstanceDescriptor)converter.ConvertTo(null, CultureInfo.InvariantCulture, value, typeof(InstanceDescriptor))!;
        var constructor = typeof(Thickness).GetConstructor([typeof(double), typeof(double), typeof(double), typeof(double)]);
        await Assert.That(descriptor.MemberInfo).IsEqualTo(constructor);
        await Assert.That(descriptor.Arguments.Count).IsEqualTo(Four);
        await Assert.That(descriptor.IsComplete).IsTrue();
        await Assert.That((Thickness)descriptor.Invoke()!).IsEqualTo(value);
    }

    /// <summary>Value and destination validation follow WPF's observable precedence and diagnostics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DestinationValidationMatchesWpf()
    {
        var converter = new ThicknessConverter();
        var nullValue = await Assert.That(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, null, null!)).Throws<ArgumentNullException>();
        await Assert.That(nullValue!.ParamName).IsEqualTo(ValueParameter);
        var nullDestination = await Assert.That(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, "wrong", null!)).Throws<ArgumentNullException>();
        await Assert.That(nullDestination!.ParamName).IsEqualTo("destinationType");
        var wrongValue = await Assert.That(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, "wrong", typeof(int))).Throws<ArgumentException>();
        await Assert.That(wrongValue!.ParamName).IsEqualTo(ValueParameter);
        await Assert.That(wrongValue.Message).IsEqualTo(new ArgumentException("Parameter is unexpected type 'System.String'. Expected type is 'System.Windows.Thickness'.", ValueParameter).Message);
        var wrongDestination = await Assert.That(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, new Thickness(1), typeof(int))).Throws<ArgumentException>();
        await Assert.That(wrongDestination!.ParamName).IsNull();
        await Assert.That(wrongDestination.Message).IsEqualTo("Cannot convert type 'System.Windows.Thickness' to 'System.Int32'.");
    }

    /// <summary>Numeric destination text uses the supplied culture's decimal and list separators.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NumericDestinationFormatsWithSuppliedCulture()
    {
        var converter = new ThicknessConverter();
        var value = new Thickness(FractionalEdge, Two, Three, Four);
        await Assert.That((string)converter.ConvertTo(null, CultureInfo.InvariantCulture, value, typeof(string))!).IsEqualTo("1.5,2,3,4");
        await Assert.That((string)converter.ConvertTo(null, CultureInfo.GetCultureInfo(GermanCulture), value, typeof(string))!).IsEqualTo("1,5;2;3;4");
        await Assert.That((string)converter.ConvertTo(null, null, value, typeof(string))!)
            .IsEqualTo((string)converter.ConvertTo(null, CultureInfo.CurrentCulture, value, typeof(string))!);
    }

    /// <summary>Thickness.ToString uses invariant WPF length text regardless of the current culture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThicknessToStringIsInvariantAndUsesAutoForNaN()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            await Assert.That(new Thickness(double.NaN, FractionalEdge, Two, Three).ToString()).IsEqualTo("Auto,1.5,2,3");
            await Assert.That(new Thickness(Four).ToString()).IsEqualTo("4,4,4,4");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>The converter reads Auto and formats it with the supplied culture's separators.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutoLengthsRoundTripWithCulture()
    {
        var converter = new ThicknessConverter();
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        var value = (Thickness)converter.ConvertFrom(null, culture, "auto;1,5;2;3")!;
        await Assert.That(double.IsNaN(value.Left)).IsTrue();
        await Assert.That(value.Top).IsEqualTo(FractionalEdge);
        await Assert.That(value.Right).IsEqualTo((double)Two);
        await Assert.That(value.Bottom).IsEqualTo((double)Three);
        await Assert.That((string)converter.ConvertTo(null, culture, value, typeof(string))!).IsEqualTo("Auto;1,5;2;3");
        await Assert.That(value.ToString()).IsEqualTo("Auto,1.5,2,3");
        var uniform = (Thickness)converter.ConvertFrom(null, CultureInfo.InvariantCulture, "AUTO")!;
        await Assert.That(double.IsNaN(uniform.Left) && double.IsNaN(uniform.Top) && double.IsNaN(uniform.Right) && double.IsNaN(uniform.Bottom)).IsTrue();
    }

    /// <summary>A three-component string reports WPF's exact thickness diagnostic.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrongComponentCountReportsWpfDiagnostic()
    {
        var converter = new ThicknessConverter();
        var exception = await Assert.That(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, "1,2,3")).Throws<FormatException>();
        await Assert.That(exception!.Message).IsEqualTo("'1,2,3' value is not valid. It must contain one, two, or four delimited Lengths.");
    }

    /// <summary>As in WPF, white space separates the lengths as well as commas do, alone or mixed with commas.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WhiteSpaceSeparatesLengths()
    {
        var converter = new ThicknessConverter();
        var spaced = (Thickness)converter.ConvertFrom(null, CultureInfo.InvariantCulture, "1 2 3 4")!;
        var mixed = (Thickness)converter.ConvertFrom(null, CultureInfo.InvariantCulture, " 1, 2  3 ,4 ")!;
        var pair = (Thickness)converter.ConvertFrom(null, CultureInfo.InvariantCulture, "1 2")!;

        await Assert.That(spaced).IsEqualTo(new(1, Two, Three, Four));
        await Assert.That(mixed).IsEqualTo(new(1, Two, Three, Four));
        await Assert.That(pair).IsEqualTo(new(1, Two, 1, Two));
    }

    /// <summary>Observes the provider passed to <see cref="IConvertible.ToDouble"/>.</summary>
    private sealed class CultureProbe : IConvertible
    {
        /// <summary>Gets the provider supplied to conversion.</summary>
        internal IFormatProvider? Provider { get; private set; }

        /// <inheritdoc/>
        TypeCode IConvertible.GetTypeCode() => TypeCode.Object;

        /// <inheritdoc/>
        double IConvertible.ToDouble(IFormatProvider? provider)
        {
            Provider = provider;
            return Two;
        }

        /// <inheritdoc/>
        bool IConvertible.ToBoolean(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        byte IConvertible.ToByte(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        char IConvertible.ToChar(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        decimal IConvertible.ToDecimal(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        short IConvertible.ToInt16(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        int IConvertible.ToInt32(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        long IConvertible.ToInt64(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        sbyte IConvertible.ToSByte(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        float IConvertible.ToSingle(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        string IConvertible.ToString(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        ushort IConvertible.ToUInt16(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        uint IConvertible.ToUInt32(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        ulong IConvertible.ToUInt64(IFormatProvider? provider) => throw new NotSupportedException();
    }
}
