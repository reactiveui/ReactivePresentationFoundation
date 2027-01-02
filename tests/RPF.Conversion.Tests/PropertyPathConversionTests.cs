// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Xaml;

namespace RPF.Validation;

/// <summary>Checks property-path indexer conversion through registered TypeDescriptor providers.</summary>
[NotInParallel]
public sealed class PropertyPathConversionTests
{
    /// <summary>The result of the default converter for the test token.</summary>
    private const string BaseToken = "base:token";

    /// <summary>The result of the override converter for the test token.</summary>
    private const string OverrideToken = "override:token";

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
            await Assert.That(result.Text).IsEqualTo(OverrideToken);
            await Assert.That(PropertyPathValueConversion.ConvertToString(result, typeof(Value))).IsEqualTo("override:override:token");
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(Value));
            TypeDescriptor.Refresh(typeof(Value));
        }

        var restored = (Value)PropertyPathValueConversion.ConvertFromString(typeof(Value), Token, new Context())!;
        await Assert.That(restored.Text).IsEqualTo(BaseToken);
    }

    /// <summary>Dictionary-key lookup observes the current provider rather than caching a converter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task XamlKeyConverterObservesProviderChanges()
    {
        const int ExpectedRegisteredCalls = 3;
        RuntimeTypeRegistration<Value>.RegisterConverter();
        var bridge = new RegisteredSchema();
        var first = (Value)XamlRegisteredConverter.GetConverter(typeof(Value), bridge).ConvertFrom(null, CultureInfo.InvariantCulture, Token)!;
        await Assert.That(first.Text).IsEqualTo(BaseToken);
        var provider = TypeDescriptor.AddAttributes(typeof(Value), new TypeConverterAttribute(typeof(OverrideConverter)));
        try
        {
            var next = (Value)XamlRegisteredConverter.GetConverter(typeof(Value), bridge).ConvertFrom(null, CultureInfo.InvariantCulture, Token)!;
            await Assert.That(next.Text).IsEqualTo(OverrideToken);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(Value));
            TypeDescriptor.Refresh(typeof(Value));
        }

        var restored = (Value)XamlRegisteredConverter.GetConverter(typeof(Value), bridge).ConvertFrom(null, CultureInfo.InvariantCulture, Token)!;
        await Assert.That(restored.Text).IsEqualTo(BaseToken);
        await Assert.That(bridge.Calls).IsEqualTo(RuntimeTypeRegistry.ReflectionFallbackEnabled ? 0 : ExpectedRegisteredCalls);
    }

    /// <summary>Standalone registered schema lookup supports explicitly registered primitive keys.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task XamlKeyConverterSupportsRegisteredStandaloneTypes()
    {
        const int Expected = 42;
        RuntimeTypeRegistration<int>.RegisterConverter();
        var value = XamlRegisteredConverter.GetConverter(typeof(int), null).ConvertFrom(null, CultureInfo.InvariantCulture, "42");
        await Assert.That(value).IsEqualTo((object)Expected);
    }

    /// <summary>Registered schema lookups report a missing application converter registration.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task XamlKeyConverterReportsMissingSchemaRegistration()
    {
        if (RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            await Assert.That(XamlRegisteredConverter.GetConverter(typeof(Unregistered), new MissingSchema())).IsNotNull();
        }
        else
        {
            await Assert.That(static () => XamlRegisteredConverter.GetConverter(typeof(Unregistered), new MissingSchema()))
                .Throws<RuntimeTypeRegistrationException>();
        }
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
            await Assert.That(converted.Text).IsEqualTo(OverrideToken);
            await Assert.That(PropertyPathValueConversion.ConvertGroupIndex(typeof(double), "1.5")).IsEqualTo((object)Expected);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            TypeDescriptor.RemoveProvider(provider, typeof(Value));
            TypeDescriptor.Refresh(typeof(Value));
        }

        var restored = (Value)PropertyPathValueConversion.ConvertGroupIndex(typeof(Value), Token)!;
        await Assert.That(restored.Text).IsEqualTo(BaseToken);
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

    /// <summary>Represents the WPF schema's converter bridge.</summary>
    private sealed class RegisteredSchema : IXamlRegisteredConverter
    {
        /// <summary>Gets the number of schema lookups.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        public TypeConverter GetRegisteredConverter()
        {
            Calls++;
            return RuntimeTypeRegistry.GetConverter(typeof(Value));
        }
    }

    /// <summary>Requests an intentionally unregistered schema type.</summary>
    private sealed class MissingSchema : IXamlRegisteredConverter
    {
        /// <inheritdoc/>
        public TypeConverter GetRegisteredConverter() => RuntimeTypeRegistry.GetConverter(typeof(Unregistered));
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
