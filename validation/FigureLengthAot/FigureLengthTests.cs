// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;

namespace RPF.Validation;

/// <summary>Checks FigureLength converter metadata and registered conversion in Native AOT.</summary>
[NotInParallel]
public sealed class FigureLengthTests
{
    /// <summary>The canonical attribute uses the Type overload and names the defining assembly.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ConverterAttributeUsesTypeConstructor()
    {
        var attribute = typeof(FigureLength).GetCustomAttribute<TypeConverterAttribute>();
        await Assert.That(attribute).IsNotNull();
        await Assert.That(attribute!.ConverterTypeName).IsEqualTo(typeof(FigureLengthConverter).AssemblyQualifiedName);
        CustomAttributeData? data = null;
        foreach (var item in typeof(FigureLength).GetCustomAttributesData())
        {
            if (item.AttributeType == typeof(TypeConverterAttribute))
            {
                data = item;
                break;
            }
        }

        await Assert.That(data).IsNotNull();
        await Assert.That(data!.ConstructorArguments[0].ArgumentType).IsEqualTo(typeof(Type));
        await Assert.That(data.ConstructorArguments[0].Value).IsEqualTo(typeof(FigureLengthConverter));
    }

    /// <summary>Registered TypeDescriptor lookup constructs the WPF converter and parses a unit.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredConverterParsesFigureLength()
    {
        const double ExpectedColumns = 2.0;
        RuntimeTypeRegistration<FigureLength>.RegisterConverter();
        var converter = RuntimeTypeRegistry.GetConverter(typeof(FigureLength));
        await Assert.That(converter).IsTypeOf<FigureLengthConverter>();
        var value = (FigureLength)converter.ConvertFromInvariantString("2 Columns")!;
        await Assert.That(value.Value).IsEqualTo(ExpectedColumns);
        await Assert.That(value.FigureUnitType).IsEqualTo(FigureUnitType.Column);
        await Assert.That(converter.ConvertToInvariantString(value)).IsEqualTo("2 Column");
    }

    /// <summary>A dynamically supplied converter continues to override and restore the canonical one.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AddedConverterCanBeRemoved()
    {
        RuntimeTypeRegistration<FigureLength>.RegisterConverter();
        var provider = TypeDescriptor.AddAttributes(typeof(FigureLength), new TypeConverterAttribute(typeof(OverrideConverter)));
        try
        {
            var converter = RuntimeTypeRegistry.GetConverter(typeof(FigureLength));
            await Assert.That(converter).IsTypeOf<OverrideConverter>();
            await Assert.That(((FigureLength)converter.ConvertFromInvariantString("custom")!).IsAuto).IsTrue();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(FigureLength));
            TypeDescriptor.Refresh(typeof(FigureLength));
        }

        await Assert.That(RuntimeTypeRegistry.GetConverter(typeof(FigureLength))).IsTypeOf<FigureLengthConverter>();
    }

    /// <summary>Converts a custom token for the provider precedence test.</summary>
    public sealed class OverrideConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override object ConvertFrom(ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object value) => new FigureLength(0, FigureUnitType.Auto);
    }
}
