// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the source-derived collapsed-range payload contract.</summary>
public sealed class TextCollapsedRangeTests
{
    /// <summary>Every supplied character index and length is retained without validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorPreservesIndependentSignedIndexAndLength()
    {
        int[] indices = [int.MinValue, -1, 0, 37, int.MaxValue];
        int[] lengths = [int.MinValue, -2, 0, 11, int.MaxValue];
        foreach (var cp in indices)
        {
            foreach (var length in lengths)
            {
                var range = Create(cp, length, 13.25);
                await Assert.That(range.TextSourceCharacterIndex).IsEqualTo(cp);
                await Assert.That(range.Length).IsEqualTo(length);
                await Assert.That(range.Width).IsEqualTo(13.25);
            }
        }
    }

    /// <summary>Width retains exact bits for zeros, subnormals, finite values, infinities and NaNs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WidthPreservesRepresentativeDoubleBits()
    {
        ulong[] patterns =
        [
            0x0000000000000000UL, 0x8000000000000000UL,
            0x0000000000000001UL, 0x8000000000000001UL,
            0x3FF8000000000000UL, 0xC002000000000000UL,
            0x7FEFFFFFFFFFFFFFUL, 0xFFEFFFFFFFFFFFFFUL,
            0x7FF0000000000000UL, 0xFFF0000000000000UL,
            0x7FF8000000000042UL, 0xFFF8000000001234UL,
        ];
        foreach (var bits in patterns)
        {
            var range = Create(-7, 23, BitConverter.UInt64BitsToDouble(bits));
            await Assert.That(BitConverter.DoubleToUInt64Bits(range.Width)).IsEqualTo(bits);
            await Assert.That(range.TextSourceCharacterIndex).IsEqualTo(-7);
            await Assert.That(range.Length).IsEqualTo(23);
        }
    }

    /// <summary>Equal payloads remain distinct objects with inherited identity equality and hashing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualityAndHashingRemainObjectIdentity()
    {
        var first = Create(1, 2, 3);
        var second = Create(1, 2, 3);
        await Assert.That(first.Equals(first)).IsTrue();
        await Assert.That(first.Equals(second)).IsFalse();
        await Assert.That(first.Equals(null)).IsFalse();
        await Assert.That(first!.GetHashCode()).IsEqualTo(RuntimeHelpers.GetHashCode(first));
        await Assert.That(second.GetHashCode()).IsEqualTo(RuntimeHelpers.GetHashCode(second));
    }

    /// <summary>The payload class is sealed and has no public constructor, setters, or custom equality.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclaredApiRetainsTheCanonicalSourceShape()
    {
        var type = typeof(TextCollapsedRange);
        var nullability = new NullabilityInfoContext();
        const BindingFlags members = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        await Assert.That(type.Attributes).IsEqualTo(TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit);
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(type.GetGenericArguments().Length).IsEqualTo(0);
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(type.GetConstructors(members).Length).IsEqualTo(0);
        await Assert.That(type.GetMethods(members).Length).IsEqualTo(3);
        await Assert.That(type.GetProperties(members).Length).IsEqualTo(3);
        await Assert.That(type.GetFields(members).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(members).Length).IsEqualTo(0);
        await Assert.That(type.GetNestedTypes(BindingFlags.Public).Length).IsEqualTo(0);
        var constructor = type.GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, [typeof(int), typeof(int), typeof(double)], null)!;
        await Assert.That(constructor.IsAssembly).IsTrue();
        await Assert.That(constructor.GetParameters().Select(parameter => parameter.Name).SequenceEqual(["cp", "length", "width"])).IsTrue();
        foreach (var parameter in constructor.GetParameters())
        {
            await Assert.That(parameter.Attributes).IsEqualTo(ParameterAttributes.None);
            await Assert.That(parameter.IsOptional).IsFalse();
            await Assert.That(parameter.HasDefaultValue).IsFalse();
            await Assert.That(parameter.GetCustomAttributesData().Count).IsEqualTo(0);
        }

        (string Name, Type Type)[] properties = [("TextSourceCharacterIndex", typeof(int)), ("Length", typeof(int)), ("Width", typeof(double))];
        foreach (var (name, propertyType) in properties)
        {
            var property = type.GetProperty(name, members)!;
            await Assert.That(property.PropertyType).IsEqualTo(propertyType);
            await Assert.That(property.Attributes).IsEqualTo(PropertyAttributes.None);
            await Assert.That(property.SetMethod).IsNull();
            await Assert.That(property.GetAccessors().Length).IsEqualTo(1);
            await Assert.That(property.GetIndexParameters().Length).IsEqualTo(0);
            await Assert.That(property.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(property.GetRequiredCustomModifiers().Length).IsEqualTo(0);
            await Assert.That(property.GetOptionalCustomModifiers().Length).IsEqualTo(0);
            await Assert.That(nullability.Create(property).ReadState).IsEqualTo(NullabilityState.NotNull);
            await Assert.That(nullability.Create(property).WriteState).IsEqualTo(NullabilityState.Unknown);
            var getter = property.GetMethod!;
            await Assert.That(getter.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName);
            await Assert.That(getter.MethodImplementationFlags).IsEqualTo(MethodImplAttributes.IL);
            await Assert.That(getter.CallingConvention).IsEqualTo(CallingConventions.Standard | CallingConventions.HasThis);
            await Assert.That(getter.ReturnType).IsEqualTo(propertyType);
            await Assert.That(getter.GetParameters().Length).IsEqualTo(0);
            await Assert.That(getter.GetGenericArguments().Length).IsEqualTo(0);
            await Assert.That(getter.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(getter.ReturnParameter.Attributes).IsEqualTo(ParameterAttributes.None);
            await Assert.That(getter.ReturnParameter.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(getter.ReturnParameter.GetRequiredCustomModifiers().Length).IsEqualTo(0);
            await Assert.That(getter.ReturnParameter.GetOptionalCustomModifiers().Length).IsEqualTo(0);
            await Assert.That(nullability.Create(getter.ReturnParameter).ReadState).IsEqualTo(NullabilityState.NotNull);
            await Assert.That(nullability.Create(getter.ReturnParameter).WriteState).IsEqualTo(NullabilityState.NotNull);
        }
    }

    /// <summary>Invokes the genuine internal construction seam without adding a public factory.</summary>
    /// <param name="cp">The character index.</param>
    /// <param name="length">The character count.</param>
    /// <param name="width">The width.</param>
    /// <returns>The constructed range.</returns>
    private static TextCollapsedRange Create(int cp, int length, double width) =>
        (TextCollapsedRange)typeof(TextCollapsedRange).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [typeof(int), typeof(int), typeof(double)],
            null)!.Invoke([cp, length, width]);
}
