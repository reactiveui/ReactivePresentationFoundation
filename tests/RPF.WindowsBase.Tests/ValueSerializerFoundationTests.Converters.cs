// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises declared converter qualification and real context forwarding.</summary>
public sealed partial class ValueSerializerFoundationTests
{
    /// <summary>The requested parse and format callback pair.</summary>
    private const int ConversionPair = 2;

    /// <summary>Only declared converters with both string directions are adapted.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task DeclaredConverterRequiresBothDirectionsWithoutConverting()
    {
        BothConverter.ConversionCalls = 0;
        var serializer = ValueSerializer.GetSerializerFor(typeof(ConvertedValue));
        await Assert.That(serializer is not null).IsTrue().Because("An explicitly declared two-direction converter qualifies.");
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(FromOnlyValue)) is null).IsTrue().Because("A parse-only converter is insufficient.");
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(ToOnlyValue)) is null).IsTrue().Because("A format-only converter is insufficient.");
        await Assert.That(BothConverter.ConversionCalls == 0).IsTrue().Because("Discovery never performs conversion to discover a capability.");
        foreach (var type in new[] { typeof(int), typeof(bool), typeof(double), typeof(Uri), typeof(DayOfWeek) })
        {
            await Assert.That(ValueSerializer.GetSerializerFor(type) is null).IsTrue().Because("An intrinsic converter without declared metadata is outside the approved factory policy.");
        }
    }

    /// <summary>Property converter declarations are terminal and precede the type converter.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task PropertyConverterOverridesTypeConverter()
    {
        var both = TypeDescriptor.CreateProperty(typeof(ConverterHost), nameof(ConverterHost.Value), typeof(ConvertedValue), new TypeConverterAttribute(typeof(BothConverter)));
        var from = TypeDescriptor.CreateProperty(typeof(ConverterHost), nameof(ConverterHost.Value), typeof(ConvertedValue), new TypeConverterAttribute(typeof(FromOnlyConverter)));
        var to = TypeDescriptor.CreateProperty(typeof(ConverterHost), nameof(ConverterHost.Value), typeof(ConvertedValue), new TypeConverterAttribute(typeof(ToOnlyConverter)));
        await Assert.That(ValueSerializer.GetSerializerFor(both) is not null).IsTrue().Because("The property converter can qualify.");
        await Assert.That(ValueSerializer.GetSerializerFor(from) is null && ValueSerializer.GetSerializerFor(to) is null).IsTrue()
            .Because("Asymmetric property metadata does not fall through to the type converter.");
    }

    /// <summary>Conversion forwards the actual context and invariant culture without retaining global state.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ConverterUsesActualContextAndInvariantSerializationCulture()
    {
        var serializer = ValueSerializer.GetSerializerFor(typeof(ConvertedValue)) ?? throw new InvalidOperationException("Missing declared converter adapter.");
        var context = new CallbackContext();
        BothConverter.ConversionCalls = 0;
        BothConverter.LastContext = null;
        BothConverter.LastCulture = null;
        try
        {
            var value = serializer.ConvertFromString("37", context);
            await Assert.That(value is ConvertedValue { Units: SampleUnits }).IsTrue().Because("The actual converter parses the value.");
            await Assert.That(ReferenceEquals(BothConverter.LastContext, context)).IsTrue().Because("Parsing receives the original context.");
            await Assert.That(ReferenceEquals(BothConverter.LastCulture, CultureInfo.InvariantCulture)).IsTrue().Because("Parsing uses invariant culture.");
            await Assert.That(serializer.ConvertToString(value, context) == "37").IsTrue().Because("The actual converter formats the value.");
            await Assert.That(ReferenceEquals(BothConverter.LastContext, context)).IsTrue().Because("Formatting receives the original context.");
            await Assert.That(ReferenceEquals(BothConverter.LastCulture, CultureInfo.InvariantCulture)).IsTrue().Because("Formatting uses invariant culture.");
            await Assert.That(BothConverter.ConversionCalls == ConversionPair).IsTrue().Because("Each requested conversion runs once.");
        }
        finally
        {
            BothConverter.LastContext = null;
            BothConverter.LastCulture = null;
        }
    }

    /// <summary>Supplies an actual CLR property for converter metadata.</summary>
    public sealed class ConverterHost
    {
        /// <summary>Gets or sets the value.</summary>
        public ConvertedValue Value { get; set; } = new(SampleUnits);
    }

    /// <summary>Converts real values and exposes only bounded test observations.</summary>
    public class BothConverter : TypeConverter
    {
        /// <summary>The actual number of callbacks, read without an analyzer's closed-world callback assumption.</summary>
        private static int _conversionCalls;

        /// <summary>The actual context forwarded through the converter callback.</summary>
        private static ITypeDescriptorContext? _lastContext;

        /// <summary>Gets or sets the number of conversion callbacks.</summary>
        public static int ConversionCalls { get => Volatile.Read(ref _conversionCalls); set => Volatile.Write(ref _conversionCalls, value); }

        /// <summary>Gets or sets the last explicitly forwarded context.</summary>
        public static ITypeDescriptorContext? LastContext { get => Volatile.Read(ref _lastContext); set => Volatile.Write(ref _lastContext, value); }

        /// <summary>Gets or sets the actual conversion culture.</summary>
        public static CultureInfo? LastCulture { get; set; }

        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc/>
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(string);

        /// <inheritdoc/>
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            ConversionCalls++;
            LastContext = context;
            LastCulture = culture;
            return new ConvertedValue(int.Parse((string)value, culture));
        }

        /// <inheritdoc/>
        public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            ConversionCalls++;
            LastContext = context;
            LastCulture = culture;
            return value is ConvertedValue converted ? converted.Units.ToString(culture) : throw new InvalidOperationException("Wrong converter value.");
        }
    }

    /// <summary>Supports only parsing.</summary>
    public sealed class FromOnlyConverter : BothConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => false;
    }

    /// <summary>Supports only formatting.</summary>
    public sealed class ToOnlyConverter : BothConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => false;
    }

    /// <summary>Supplies a type with a real bidirectional converter.</summary>
    /// <param name="Units">The real value.</param>
    [TypeConverter(typeof(BothConverter))]
    public sealed record ConvertedValue(int Units);

    /// <summary>Supplies a parse-only converter declaration.</summary>
    /// <param name="Units">The real value.</param>
    [TypeConverter(typeof(FromOnlyConverter))]
    public sealed record FromOnlyValue(int Units);

    /// <summary>Supplies a format-only converter declaration.</summary>
    /// <param name="Units">The real value.</param>
    [TypeConverter(typeof(ToOnlyConverter))]
    public sealed record ToOnlyValue(int Units);
}
