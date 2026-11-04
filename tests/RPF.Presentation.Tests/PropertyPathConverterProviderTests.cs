// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks live TypeDescriptor providers through the public property-path converter.</summary>
[NotInParallel]
public sealed class PropertyPathConverterProviderTests
{
    /// <summary>Typed indexer parsing and parameter formatting observe providers installed after first use.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TypedIndexerUsesCurrentConverter()
    {
        const string TypedPath = "[(Value)sample]";
        var converter = new PropertyPathConverter();
        var context = new Resolver();
        var first = (PropertyPath)converter.ConvertFrom(context, CultureInfo.InvariantCulture, TypedPath)!;
        await Assert.That(((Value)first.PathParameters[0]).Text).IsEqualTo("base:sample");
        var provider = TypeDescriptor.AddAttributes(typeof(Value), new TypeConverterAttribute(typeof(OverrideConverter)));
        try
        {
            var path = (PropertyPath)converter.ConvertFrom(context, CultureInfo.InvariantCulture, TypedPath)!;
            var value = (Value)path.PathParameters[0];
            await Assert.That(value.Text).IsEqualTo("override:sample");
            var parameterized = new PropertyPath("[(0)]", value);
            await Assert.That(converter.ConvertToString(parameterized)).IsEqualTo("[(Value)override:override:sample]");
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(Value));
            TypeDescriptor.Refresh(typeof(Value));
        }

        var restored = (PropertyPath)converter.ConvertFrom(context, CultureInfo.InvariantCulture, TypedPath)!;
        await Assert.That(((Value)restored.PathParameters[0]).Text).IsEqualTo("base:sample");
    }

    /// <summary>Value accepted by the typed indexer.</summary>
    [TypeConverter(typeof(ValueConverter))]
    public sealed class Value
    {
        /// <summary>Gets or sets the converted text.</summary>
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>Converts the test value to and from text.</summary>
    public class ValueConverter : TypeConverter
    {
        /// <summary>Gets the converter's distinguishing prefix.</summary>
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

    /// <summary>Distinguishes a dynamically installed converter.</summary>
    public sealed class OverrideConverter : ValueConverter
    {
        /// <inheritdoc/>
        protected override string Prefix => "override:";
    }

    /// <summary>Resolves the test value type.</summary>
    private sealed class Resolver : ITypeDescriptorContext, IXamlTypeResolver
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlTypeResolver) ? this : null;

        /// <inheritdoc/>
        public Type Resolve(string qualifiedTypeName) => qualifiedTypeName == "Value" ? typeof(Value) : null!;

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }
    }
}
