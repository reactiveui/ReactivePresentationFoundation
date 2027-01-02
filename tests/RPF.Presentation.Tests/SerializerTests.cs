// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Input;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks production input serializers using current type converters.</summary>
[NotInParallel]
public sealed class SerializerTests
{
    /// <summary>The mouse-action text used in round-trip checks.</summary>
    private const string RightClickText = "RightClick";

    /// <summary>Production converters round-trip representative input values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultConvertersRoundTrip()
    {
        RegisterTypes();
        var key = new KeyValueSerializer();
        var modifiers = new ModifierKeysValueSerializer();
        var mouse = new MouseActionValueSerializer();
        await Assert.That(key.ConvertFromString("Esc", null!)).IsEqualTo(Key.Escape);
        await Assert.That(key.ConvertToString(Key.Escape, null!)).IsEqualTo("Esc");
        await Assert.That(modifiers.ConvertFromString("Ctrl+Shift", null!)).IsEqualTo(ModifierKeys.Control | ModifierKeys.Shift);
        await Assert.That(modifiers.ConvertToString(ModifierKeys.Control | ModifierKeys.Shift, null!)).IsEqualTo("Ctrl+Shift");
        await Assert.That(mouse.ConvertFromString(RightClickText, null!)).IsEqualTo(MouseAction.RightClick);
        await Assert.That(mouse.ConvertToString(MouseAction.RightClick, null!)).IsEqualTo(RightClickText);
    }

    /// <summary>Late providers are observed in both directions and removal restores the default converter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CurrentProvidersOverrideAndRestoreConverters()
    {
        RegisterTypes();
        await VerifyProvider(typeof(Key), new KeyValueSerializer(), Key.Escape, "Esc");
        await VerifyProvider(typeof(ModifierKeys), new ModifierKeysValueSerializer(), ModifierKeys.Control, "Ctrl");
        await VerifyProvider(typeof(MouseAction), new MouseActionValueSerializer(), MouseAction.RightClick, RightClickText);
    }

    /// <summary>Registers the three enum targets without the framework-wide generator.</summary>
    private static void RegisterTypes()
    {
        RuntimeTypeRegistration<Key>.RegisterConverter();
        RuntimeTypeRegistration<ModifierKeys>.RegisterConverter();
        RuntimeTypeRegistration<MouseAction>.RegisterConverter();
    }

    /// <summary>Checks one serializer with a dynamically installed converter provider.</summary>
    /// <param name="type">The target enum type.</param>
    /// <param name="serializer">The production serializer.</param>
    /// <param name="value">A valid enum value.</param>
    /// <param name="defaultText">The normal serialization.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyProvider(Type type, ValueSerializer serializer, object value, string defaultText)
    {
        const string ProvidedText = "custom output";
        var converter = new ProbeConverter(value, ProvidedText);
        var provider = new ProbeProvider(converter);
        _ = RuntimeTypeRegistry.GetConverter(type);
        TypeDescriptor.AddProvider(provider, type);
        try
        {
            await Assert.That(serializer.ConvertFromString("custom input", null!)).IsEqualTo(value);
            await Assert.That(converter.Culture).IsNull();
            await Assert.That(serializer.ConvertToString(value, null!)).IsEqualTo(ProvidedText);
            await Assert.That(converter.Culture).IsEqualTo(CultureInfo.InvariantCulture);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, type);
        }

        await Assert.That(serializer.ConvertToString(value, null!)).IsEqualTo(defaultText);
    }

    /// <summary>Returns a supplied converter for both TypeDescriptor discovery modes.</summary>
    /// <param name="converter">The supplied converter.</param>
    private sealed class ProbeProvider(TypeConverter converter) : TypeDescriptionProvider
    {
        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptor(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.AllConstructors | DynamicallyAccessedMemberTypes.AllEvents |
                DynamicallyAccessedMemberTypes.AllFields | DynamicallyAccessedMemberTypes.AllMethods | DynamicallyAccessedMemberTypes.AllNestedTypes |
                DynamicallyAccessedMemberTypes.AllProperties | DynamicallyAccessedMemberTypes.Interfaces)] Type objectType,
            object? instance) => GetTypeDescriptorFromRegisteredType(objectType, instance);

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) => new ProbeDescriptor(converter);

        /// <inheritdoc/>
        public override bool IsRegisteredType(Type type) => true;
    }

    /// <summary>Exposes the current converter through both descriptor APIs.</summary>
    /// <param name="converter">The supplied converter.</param>
    private sealed class ProbeDescriptor(TypeConverter converter) : CustomTypeDescriptor
    {
        /// <inheritdoc/>
        [RequiresUnreferencedCode("Matches the TypeDescriptor virtual method contract.")]
        public override TypeConverter GetConverter() => converter;

        /// <inheritdoc/>
        public override TypeConverter GetConverterFromRegisteredType() => converter;
    }

    /// <summary>Records culture and returns predetermined values.</summary>
    /// <param name="result">The result of parsing.</param>
    /// <param name="text">The result of formatting.</param>
    private sealed class ProbeConverter(object result, string text) : TypeConverter
    {
        /// <summary>Gets the last culture passed to the converter.</summary>
        internal CultureInfo? Culture { get; private set; }

        /// <inheritdoc/>
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            Culture = culture;
            return result;
        }

        /// <inheritdoc/>
        public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            Culture = culture;
            return text;
        }
    }
}
