// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Provides per-test construction converters without shared mutable state.</summary>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The text passed through initialization conversion.</summary>
    private const string InitializationText = "initialization";

    /// <summary>Writes initialization nodes through the conversion-triggering EndMember.</summary>
    /// <param name="writer">The writer under test.</param>
    /// <param name="type">The type with the selected converter.</param>
    /// <param name="value">The initialization input.</param>
    private static void WriteInitialization(XamlObjectWriter writer, XamlType type, object? value)
    {
        writer.WriteStartObject(type);
        writer.WriteStartMember(XamlLanguage.Initialization);
        writer.WriteValue(value);
        writer.WriteEndMember();
    }

    /// <summary>A reflected type with an ordinary writable member.</summary>
    public sealed class InitializationValue
    {
        /// <summary>Gets or sets an ordinary property used to test converted-instance restrictions.</summary>
        public object? Payload { get; set; }
    }

    /// <summary>Collects converter capability and conversion observations.</summary>
    private sealed class InitializationConversion
    {
        /// <summary>Gets or sets whether the converter accepts the supplied source type.</summary>
        public bool Accept { get; set; } = true;

        /// <summary>Gets or sets the converter's return value.</summary>
        public object? Result { get; set; } = new InitializationValue();

        /// <summary>Gets or sets the callback invoked while looking up the converter descriptor.</summary>
        public Action? Lookup { get; set; }

        /// <summary>Gets or sets the callback invoked inside conversion.</summary>
        public Action? Reenter { get; set; }

        /// <summary>Gets or sets the number of capability checks.</summary>
        public int CapabilityCalls { get; set; }

        /// <summary>Gets or sets the number of conversions.</summary>
        public int ConvertCalls { get; set; }

        /// <summary>Gets or sets the context passed to the capability check.</summary>
        public ITypeDescriptorContext? CapabilityContext { get; set; }

        /// <summary>Gets or sets the context passed to actual conversion.</summary>
        public ITypeDescriptorContext? ConvertContext { get; set; }

        /// <summary>Gets or sets the culture passed to conversion.</summary>
        public CultureInfo? Culture { get; set; }

        /// <summary>Gets or sets the original value passed to conversion.</summary>
        public object? Input { get; set; }
    }

    /// <summary>Observes the two converter dispatch stages independently.</summary>
    /// <param name="state">The observations owned by this test.</param>
    private sealed class InitializationConverter(InitializationConversion state) : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        {
            state.CapabilityCalls++;
            state.CapabilityContext = context;
            return state.Accept;
        }

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            state.ConvertCalls++;
            state.ConvertContext = context;
            state.Culture = culture;
            state.Input = value;
            state.Reenter?.Invoke();
            return state.Result;
        }
    }

    /// <summary>Returns the specific converter composed for a single test.</summary>
    /// <param name="target">The reflected construction type.</param>
    /// <param name="state">The test-local converter observations.</param>
    private sealed class InitializationDescriptor(XamlType target, InitializationConversion state)
        : XamlValueConverter<TypeConverter>(typeof(InitializationConverter), target)
    {
        /// <inheritdoc/>
        protected override TypeConverter CreateInstance() => new InitializationConverter(state);
    }

    /// <summary>Overrides only converter lookup on an otherwise ordinary reflected type.</summary>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="state">The test-local converter observations.</param>
    private sealed class InitializationType(XamlSchemaContext schema, InitializationConversion state)
        : XamlType(typeof(InitializationValue), schema)
    {
        /// <inheritdoc/>
        protected override XamlValueConverter<TypeConverter> LookupTypeConverter()
        {
            var lookup = state.Lookup;
            state.Lookup = null;
            lookup?.Invoke();
            return new InitializationDescriptor(this, state);
        }
    }
}
