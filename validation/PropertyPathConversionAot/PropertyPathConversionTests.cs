// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;

namespace RPF.Validation;

/// <summary>Checks property-path indexer conversion through registered TypeDescriptor providers.</summary>
[NotInParallel]
public sealed class PropertyPathConversionTests
{
    /// <summary>The indexer argument used in provider tests.</summary>
    private const string Token = "token";

    /// <summary>Parsing is invariant, formatting uses current culture, and failures follow context rules.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BuiltInConversionPreservesCulturesAndFailureRules()
    {
        const double Expected = 1.5;
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            await Assert.That(PropertyPathValueConversion.ConvertFromString(typeof(double), "1.5", null)).IsEqualTo((object)Expected);
            await Assert.That(PropertyPathValueConversion.ConvertToString(Expected, typeof(double))).IsEqualTo("1,5");
            await Assert.That(PropertyPathValueConversion.ConvertFromString(typeof(double), "bad", null)).IsNull();
            await Assert.That(static () => PropertyPathValueConversion.ConvertFromString(typeof(double), "bad", new Context())).Throws<ArgumentException>();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>Converter providers added after registration and removed later remain observable.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DynamicProviderOverridesAndRestoresConverter()
    {
        RuntimeTypeRegistration<Value>.RegisterConverter();
        var provider = TypeDescriptor.AddAttributes(typeof(Value), new TypeConverterAttribute(typeof(OverrideConverter)));
        try
        {
            var result = (Value)PropertyPathValueConversion.ConvertFromString(typeof(Value), Token, new Context())!;
            await Assert.That(result.Text).IsEqualTo("override:token");
            await Assert.That(PropertyPathValueConversion.ConvertToString(result, typeof(Value))).IsEqualTo("override:override:token");
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(Value));
            TypeDescriptor.Refresh(typeof(Value));
        }

        var restored = (Value)PropertyPathValueConversion.ConvertFromString(typeof(Value), Token, new Context())!;
        await Assert.That(restored.Text).IsEqualTo("base:token");
    }

    /// <summary>Grouping index conversion sees providers installed after type registration.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GroupIndexUsesCurrentProviderAndInvariantCulture()
    {
        const double Expected = 1.5;
        RuntimeTypeRegistration<Value>.RegisterConverter();
        var provider = TypeDescriptor.AddAttributes(typeof(Value), new TypeConverterAttribute(typeof(OverrideConverter)));
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var converted = (Value)PropertyPathValueConversion.ConvertGroupIndex(typeof(Value), Token)!;
            await Assert.That(converted.Text).IsEqualTo("override:token");
            await Assert.That(PropertyPathValueConversion.ConvertGroupIndex(typeof(double), "1.5")).IsEqualTo((object)Expected);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            TypeDescriptor.RemoveProvider(provider, typeof(Value));
            TypeDescriptor.Refresh(typeof(Value));
        }

        var restored = (Value)PropertyPathValueConversion.ConvertGroupIndex(typeof(Value), Token)!;
        await Assert.That(restored.Text).IsEqualTo("base:token");
        await Assert.That(static () => PropertyPathValueConversion.ConvertGroupIndex(typeof(int), "invalid")).Throws<ArgumentException>();
    }

    /// <summary>An unregistered type reports the setup error even during context-free early binding.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MissingRegistrationIsNotSwallowed()
    {
        var value = new Unregistered(0);
        if (RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            await Assert.That(PropertyPathValueConversion.ConvertFromString(value.GetType(), "value", null)).IsNull();
        }
        else
        {
            var error = await Assert.That(static () => PropertyPathValueConversion.ConvertFromString(typeof(Unregistered), "value", null))
                .Throws<RuntimeTypeRegistrationException>();
            await Assert.That(error!.Message).Contains("RuntimeTypeRegistration<T>.RegisterConverter()");
        }
    }

    /// <summary>A custom indexer value with its default converter.</summary>
    [TypeConverter(typeof(ValueConverter))]
    public sealed class Value
    {
        /// <summary>Gets or sets the represented value.</summary>
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>Parses and formats the custom value.</summary>
    public class ValueConverter : TypeConverter
    {
        /// <summary>Gets the converter's identifying prefix.</summary>
        protected virtual string Prefix => "base:";

        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc/>
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(string);

        /// <inheritdoc/>
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => new Value { Text = Prefix + (string)value };

        /// <inheritdoc/>
        public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) => Prefix + ((Value)value!).Text;
    }

    /// <summary>Distinguishes a dynamically added converter from the attributed default.</summary>
    public sealed class OverrideConverter : ValueConverter
    {
        /// <inheritdoc/>
        protected override string Prefix => "override:";
    }

    /// <summary>Represents a non-null type-resolution context.</summary>
    private sealed class Context : ITypeDescriptorContext
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => null;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;
    }

    /// <summary>A conversion target intentionally omitted from the registry.</summary>
    /// <param name="Number">A value held by the type.</param>
    private sealed record Unregistered(int Number);
}
