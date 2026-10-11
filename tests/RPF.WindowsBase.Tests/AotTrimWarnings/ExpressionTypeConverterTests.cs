// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that Expression names its converter by type, so trimming cannot lose the mapping.</summary>
public sealed class ExpressionTypeConverterTests
{
    /// <summary>The TypeConverter attribute on Expression resolves to ExpressionConverter by type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypeConverterAttributeNamesExpressionConverterByType()
    {
        var attribute = (TypeConverterAttribute)TypeDescriptor.GetAttributes(typeof(Expression))[typeof(TypeConverterAttribute)]!;

        await Assert.That(attribute.ConverterTypeName).IsEqualTo(typeof(ExpressionConverter).AssemblyQualifiedName);
    }

    /// <summary>TypeDescriptor returns an ExpressionConverter for the Expression type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypeDescriptorResolvesExpressionConverter()
    {
        await Assert.That(TypeDescriptor.GetConverter(typeof(Expression))).IsTypeOf<ExpressionConverter>();
    }

    /// <summary>The converter reports that it cannot convert in either direction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExpressionConverterRefusesBothDirections()
    {
        var converter = new ExpressionConverter();

        await Assert.That(converter.CanConvertFrom(typeof(string))).IsFalse();
        await Assert.That(converter.CanConvertTo(typeof(string))).IsFalse();
    }

    /// <summary>Converting in either direction throws NotSupportedException.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExpressionConverterThrowsNotSupportedForConversions()
    {
        await Assert.That(static () => new ExpressionConverter().ConvertFrom(null, CultureInfo.InvariantCulture, "value"))
            .ThrowsExactly<NotSupportedException>();
        await Assert.That(static () => new ExpressionConverter().ConvertTo(null, CultureInfo.InvariantCulture, "value", typeof(string)))
            .ThrowsExactly<NotSupportedException>();
    }
}
