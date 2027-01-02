// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows;

namespace RPF.NullableBoolConverterAot.Tests;

/// <summary>Checks the WPF-compatible nullable Boolean converter with a custom type provider.</summary>
[NotInParallel]
public sealed class NullableBoolConverterTests
{
    /// <summary>Checks standard conversion and the current Boolean type provider.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConverterUsesBooleanProviderAndRetainsStandardValues()
    {
        var converter = new NullableBoolConverter();
        var constructor = typeof(NullableBoolConverter).GetConstructor(Type.EmptyTypes)!;
        await Assert.That(constructor.GetCustomAttributesData()).IsEmpty();
        await Assert.That(converter.ConvertFromInvariantString("true") is true).IsTrue();
        await Assert.That(converter.ConvertFromInvariantString(string.Empty)).IsNull();
        const int expectedCount = 3;
        var values = new object?[expectedCount];
        converter.GetStandardValues()!.CopyTo(values, 0);
        await Assert.That(values.Length).IsEqualTo(expectedCount);
        await Assert.That(values[0] is true).IsTrue();
        await Assert.That(values[1] is false).IsTrue();
        await Assert.That(values[2]).IsNull();

        var provider = new BooleanProvider(TypeDescriptor.GetProvider(typeof(bool)));
        TypeDescriptor.AddProvider(provider, typeof(bool));
        try
        {
            var overridden = new NullableBoolConverter();
            await Assert.That(overridden.ConvertFrom(null, CultureInfo.InvariantCulture, "custom") is true).IsTrue();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(bool));
        }

        await Assert.That(new NullableBoolConverter().ConvertFromInvariantString("false") is false).IsTrue();
    }

    /// <summary>Provides a custom Boolean converter without changing the parent descriptor.</summary>
    /// <param name="parent">The current Boolean provider.</param>
    private sealed class BooleanProvider(TypeDescriptionProvider parent) : TypeDescriptionProvider(parent)
    {
        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptor(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.AllConstructors | DynamicallyAccessedMemberTypes.AllMethods |
                DynamicallyAccessedMemberTypes.AllFields | DynamicallyAccessedMemberTypes.AllProperties | DynamicallyAccessedMemberTypes.AllEvents |
                DynamicallyAccessedMemberTypes.AllNestedTypes | DynamicallyAccessedMemberTypes.Interfaces)] Type objectType, object? instance) =>
            new BooleanDescriptor(base.GetTypeDescriptor(objectType, instance)!);
    }

    /// <summary>Supplies the test converter.</summary>
    /// <param name="parent">The current Boolean descriptor.</param>
    private sealed class BooleanDescriptor(ICustomTypeDescriptor parent) : CustomTypeDescriptor(parent)
    {
        /// <inheritdoc/>
        [RequiresUnreferencedCode("The parent descriptor may discover converters through reflection.")]
        public override TypeConverter GetConverter() => new TestBooleanConverter();
    }

    /// <summary>Recognizes a value unavailable to the normal Boolean converter.</summary>
    private sealed class TestBooleanConverter : BooleanConverter
    {
        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
            Equals(value, "custom") ? true : base.ConvertFrom(context, culture, value);
    }
}
