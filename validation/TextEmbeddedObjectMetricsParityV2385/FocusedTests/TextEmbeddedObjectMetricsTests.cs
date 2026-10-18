// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the complete embedded-object metrics value container.</summary>
public sealed class TextEmbeddedObjectMetricsTests
{
    /// <summary>Preserves all combinations of representative IEEE 754 bit patterns without validation or normalization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorPreservesEveryCoordinateBitPatternCombination()
    {
        ulong[] patterns =
        [
            0x0000_0000_0000_0000UL,
            0x8000_0000_0000_0000UL,
            0x0000_0000_0000_0001UL,
            0x8000_0000_0000_0001UL,
            0x000F_FFFF_FFFF_FFFFUL,
            0x800F_FFFF_FFFF_FFFFUL,
            0x0010_0000_0000_0000UL,
            0x8010_0000_0000_0000UL,
            0x3FF0_0000_0000_0000UL,
            0xBFF0_0000_0000_0000UL,
            0x3FF4_0000_0000_0000UL,
            0xBFF4_0000_0000_0000UL,
            0x7FEF_FFFF_FFFF_FFFFUL,
            0xFFEF_FFFF_FFFF_FFFFUL,
            0x7FF0_0000_0000_0000UL,
            0xFFF0_0000_0000_0000UL,
            0x7FF8_0000_0000_0000UL,
            0xFFF8_0000_0000_0000UL,
            0x7FF8_0000_0000_1234UL,
            0xFFF8_0000_0000_1234UL,
            0x7FF0_0000_0000_0001UL,
            0xFFF0_0000_0000_0001UL,
            0x7FF7_FFFF_FFFF_FFFFUL,
            0xFFF7_FFFF_FFFF_FFFFUL
        ];
        foreach (var widthPattern in patterns)
        {
            var widthBits = unchecked((long)widthPattern);
            foreach (var heightPattern in patterns)
            {
                var heightBits = unchecked((long)heightPattern);
                foreach (var baselinePattern in patterns)
                {
                    var baselineBits = unchecked((long)baselinePattern);
                    var metrics = new TextEmbeddedObjectMetrics(
                        BitConverter.Int64BitsToDouble(widthBits),
                        BitConverter.Int64BitsToDouble(heightBits),
                        BitConverter.Int64BitsToDouble(baselineBits));
                    await Assert.That(BitConverter.DoubleToInt64Bits(metrics.Width)).IsEqualTo(widthBits);
                    await Assert.That(BitConverter.DoubleToInt64Bits(metrics.Height)).IsEqualTo(heightBits);
                    await Assert.That(BitConverter.DoubleToInt64Bits(metrics.Baseline)).IsEqualTo(baselineBits);
                }
            }
        }
    }

    /// <summary>Retains object identity rather than introducing coordinate-based equality.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualCoordinatesRetainReferenceEquality()
    {
        var first = new TextEmbeddedObjectMetrics(1, 1, 1);
        var second = new TextEmbeddedObjectMetrics(1, 1, 1);
        await Assert.That(first.Equals(first)).IsTrue();
        await Assert.That(first.Equals(second)).IsFalse();
        await Assert.That(first.Equals(null)).IsFalse();
        await Assert.That(object.ReferenceEquals(first, second)).IsFalse();
    }

    /// <summary>Allows ordinary derivation while preserving independently supplied coordinates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedMetricsPreserveIndependentCoordinates()
    {
        const double Width = 7.25;
        const double Height = -3.5;
        const double Baseline = 12.75;
        TextEmbeddedObjectMetrics metrics = new DerivedMetrics(Width, Height, Baseline);
        var other = new TextEmbeddedObjectMetrics(1, 1, 1);
        await Assert.That(metrics.Width).IsEqualTo(Width);
        await Assert.That(metrics.Height).IsEqualTo(Height);
        await Assert.That(metrics.Baseline).IsEqualTo(Baseline);
        await Assert.That(other.Width).IsEqualTo(1);
    }

    /// <summary>Keeps the genuine unsealed constructor and explicit getter-only public surface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicSurfaceMatchesCanonicalMetricsContainer()
    {
        const BindingFlags DeclaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var type = typeof(TextEmbeddedObjectMetrics);
        await Assert.That(type.Attributes).IsEqualTo(TypeAttributes.Public | TypeAttributes.BeforeFieldInit);
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(type.GetFields(DeclaredPublic).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(DeclaredPublic).Length).IsEqualTo(0);
        await Assert.That(type.GetNestedTypes(BindingFlags.Public).Length).IsEqualTo(0);
        var constructors = type.GetConstructors(DeclaredPublic);
        await Assert.That(constructors.Length).IsEqualTo(1);
        var constructor = constructors[0];
        await Assert.That(constructor.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName);
        await Assert.That(constructor.GetCustomAttributesData().Count).IsEqualTo(0);
        var parameters = constructor.GetParameters();
        await Assert.That(string.Join(",", parameters.Select(parameter => parameter.Name))).IsEqualTo("width,height,baseline");
        foreach (var parameter in parameters)
        {
            await Assert.That(parameter.ParameterType).IsEqualTo(typeof(double));
            await Assert.That(parameter.Attributes).IsEqualTo(ParameterAttributes.None);
            await Assert.That(parameter.HasDefaultValue).IsFalse();
            await Assert.That(parameter.GetCustomAttributesData().Count).IsEqualTo(0);
        }

        var properties = type.GetProperties(DeclaredPublic);
        await Assert.That(string.Join(",", properties.Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal))).IsEqualTo("Baseline,Height,Width");
        await Assert.That(type.GetMethods(DeclaredPublic).Length).IsEqualTo(properties.Length);
        foreach (var property in properties)
        {
            await Assert.That(property.PropertyType).IsEqualTo(typeof(double));
            await Assert.That(property.Attributes).IsEqualTo(PropertyAttributes.None);
            await Assert.That(property.CanWrite).IsFalse();
            await Assert.That(property.GetIndexParameters().Length).IsEqualTo(0);
            await Assert.That(property.GetCustomAttributesData().Count).IsEqualTo(0);
            var getter = property.GetMethod!;
            await Assert.That(getter.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName);
            await Assert.That(getter.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false)).IsFalse();
            await Assert.That(getter.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(getter.GetParameters().Length).IsEqualTo(0);
        }
    }

    /// <summary>Exercises the public constructor through an ordinary derived type.</summary>
    /// <param name="width">The object width.</param>
    /// <param name="height">The object height.</param>
    /// <param name="baseline">The object baseline.</param>
    private sealed class DerivedMetrics(double width, double height, double baseline)
        : TextEmbeddedObjectMetrics(width, height, baseline);
}
