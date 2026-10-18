// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks source-derived paragraph width semantics and genuine public metadata.</summary>
public sealed class MinMaxParagraphWidthTests
{
    /// <summary>Internal construction preserves finite, nonfinite, signed-zero, and payload bits without validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InternalConstructorAndGettersPreserveAllWidthBits()
    {
        ulong[] patterns =
        [
            0x0000000000000000UL,
            0x8000000000000000UL,
            0x0000000000000001UL,
            0x8000000000000001UL,
            0x3FF8000000000000UL,
            0xC002000000000000UL,
            0x7FEFFFFFFFFFFFFFUL,
            0xFFEFFFFFFFFFFFFFUL,
            0x7FF0000000000000UL,
            0xFFF0000000000000UL,
            0x7FF8000000000042UL,
            0xFFF8000000001234UL,
        ];
        foreach (var minBits in patterns)
        {
            foreach (var maxBits in patterns)
            {
                var value = Create(BitConverter.UInt64BitsToDouble(minBits), BitConverter.UInt64BitsToDouble(maxBits));
                var copy = value;
                await Assert.That(BitConverter.DoubleToUInt64Bits(value.MinWidth)).IsEqualTo(minBits);
                await Assert.That(BitConverter.DoubleToUInt64Bits(value.MaxWidth)).IsEqualTo(maxBits);
                await Assert.That(BitConverter.DoubleToUInt64Bits(copy.MinWidth)).IsEqualTo(minBits);
                await Assert.That(BitConverter.DoubleToUInt64Bits(copy.MaxWidth)).IsEqualTo(maxBits);
            }
        }
    }

    /// <summary>Default construction exposes positive zeros and the zero-pair hash.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultIsThePositiveZeroPair()
    {
        MinMaxParagraphWidth value = default;
        await Assert.That(BitConverter.DoubleToUInt64Bits(value.MinWidth)).IsEqualTo(0UL);
        await Assert.That(BitConverter.DoubleToUInt64Bits(value.MaxWidth)).IsEqualTo(0UL);
        await Assert.That(value.GetHashCode()).IsEqualTo(0);
        await CheckEquality(value, Create(0, 0), expected: true);
        await Assert.That(value.Equals(null)).IsFalse();
        await Assert.That(value.Equals(0.0)).IsFalse();
        await Assert.That(value.Equals((0.0, 0.0))).IsFalse();
    }

    /// <summary>Both stored components participate in equality, including inverted and negative width pairs.</summary>
    /// <param name="minLeft">The first pair's minimum.</param>
    /// <param name="maxLeft">The first pair's maximum.</param>
    /// <param name="minRight">The second pair's minimum.</param>
    /// <param name="maxRight">The second pair's maximum.</param>
    /// <param name="expected">The expected equality result.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1.5, 2.25, 1.5, 2.25, true)]
    [Arguments(-2.25, -1.5, -2.25, -1.5, true)]
    [Arguments(2.25, 1.5, 2.25, 1.5, true)]
    [Arguments(1.5, 2.25, 1.75, 2.25, false)]
    [Arguments(1.5, 2.25, 1.5, 2.5, false)]
    [Arguments(1.5, 2.25, 1.75, 2.5, false)]
    [Arguments(1.5, 2.25, 2.25, 1.5, false)]
    [Arguments(double.Epsilon, double.MaxValue, double.Epsilon, double.MaxValue, true)]
    public async Task EqualityComparesBothComponents(double minLeft, double maxLeft, double minRight, double maxRight, bool expected) =>
        await CheckEquality(Create(minLeft, maxLeft), Create(minRight, maxRight), expected);

    /// <summary>NaN remains unequal through typed, object, interface, and comparer equality.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NaNDoesNotBecomeEqualThroughEqualsOverloads()
    {
        double[] nanValues =
        [
            double.NaN,
            BitConverter.UInt64BitsToDouble(0x7FF8000000000042UL),
            BitConverter.UInt64BitsToDouble(0xFFF8000000001234UL),
        ];
        foreach (var nan in nanValues)
        {
            var nanMinimum = Create(nan, 2);
            var nanMaximum = Create(1, nan);
            var bothNaN = Create(nan, nan);
            await CheckEquality(nanMinimum, nanMinimum, expected: false);
            await CheckEquality(nanMaximum, nanMaximum, expected: false);
            await CheckEquality(bothNaN, bothNaN, expected: false);
            await CheckEquality(nanMinimum, Create(1, 2), expected: false);
            await CheckEquality(nanMaximum, Create(1, 2), expected: false);
            await Assert.That(nanMinimum.GetHashCode()).IsEqualTo(1072693248);
            await Assert.That(nanMaximum.GetHashCode()).IsEqualTo(1073741824);
            await Assert.That(bothNaN.GetHashCode()).IsEqualTo(0);
        }

        var first = Create(double.NaN, 1);
        var second = Create(double.NaN, 1);
        await Assert.That(new HashSet<MinMaxParagraphWidth> { first, second }.Count).IsEqualTo(2);
    }

    /// <summary>Signed zeros compare equal, while infinities compare by their signed numeric value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SignedZerosAndInfinitiesFollowFloatingPointOperators()
    {
        var negativeZero = BitConverter.UInt64BitsToDouble(0x8000000000000000UL);
        await CheckEquality(Create(negativeZero, 0), Create(0, negativeZero), expected: true);
        await CheckEquality(Create(double.NegativeInfinity, double.PositiveInfinity), Create(double.NegativeInfinity, double.PositiveInfinity), expected: true);
        await CheckEquality(Create(double.NegativeInfinity, 1), Create(double.PositiveInfinity, 1), expected: false);
        await CheckEquality(Create(1, double.NegativeInfinity), Create(1, double.PositiveInfinity), expected: false);
        await Assert.That(Create(negativeZero, negativeZero).GetHashCode()).IsEqualTo(0);
        await Assert.That(Create(double.PositiveInfinity, 0).GetHashCode()).IsEqualTo(2146435072);
        await Assert.That(Create(0, double.NegativeInfinity).GetHashCode()).IsEqualTo(-1048576);
        await Assert.That(Create(double.NegativeInfinity, double.PositiveInfinity).GetHashCode()).IsEqualTo(int.MinValue);
        await Assert.That(Create(double.PositiveInfinity, double.PositiveInfinity).GetHashCode()).IsEqualTo(0);
    }

    /// <summary>Literal vectors preserve XOR collisions and component bit contributions.</summary>
    /// <param name="minWidth">The minimum component.</param>
    /// <param name="maxWidth">The maximum component.</param>
    /// <param name="expected">The independently derived canonical hash.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0, 0.0, 0)]
    [Arguments(1.0, 0.0, 1072693248)]
    [Arguments(0.0, 2.0, 1073741824)]
    [Arguments(1.0, 2.0, 2146435072)]
    [Arguments(2.0, 1.0, 2146435072)]
    [Arguments(1.5, 2.25, 2147090432)]
    [Arguments(-3.0, 4.0, -2145910784)]
    [Arguments(3.0, 3.0, 0)]
    [Arguments(double.Epsilon, 0.0, 1)]
    [Arguments(double.MaxValue, 0.0, -2146435072)]
    public async Task HashMatchesLiteralCanonicalVectors(double minWidth, double maxWidth, int expected) =>
        await Assert.That(Create(minWidth, maxWidth).GetHashCode()).IsEqualTo(expected);

    /// <summary>Equal copies coalesce while distinct pairs with equal XOR hashes remain separate keys.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HashCollectionsDistinguishCanonicalCollisions()
    {
        var first = Create(1, 2);
        var copy = first;
        var collision = Create(2, 1);
        var diagonal = Create(3, 3);
        var set = new HashSet<MinMaxParagraphWidth> { first, copy, collision, default, Create(0, 0), diagonal };
        await Assert.That(set.Count).IsEqualTo(4);
        var dictionary = new Dictionary<MinMaxParagraphWidth, string>
        {
            [first] = "first",
            [collision] = "collision",
            [default] = "zero",
            [diagonal] = "diagonal",
        };
        dictionary[copy] = "updated";
        await Assert.That(dictionary.Count).IsEqualTo(4);
        await Assert.That(dictionary[Create(1, 2)]).IsEqualTo("updated");
        await Assert.That(dictionary[Create(2, 1)]).IsEqualTo("collision");
        await Assert.That(dictionary[Create(0, 0)]).IsEqualTo("zero");
        await Assert.That(dictionary[Create(3, 3)]).IsEqualTo("diagonal");
    }

    /// <summary>The declared surface retains canonical visibility, interfaces, signatures, and unannotated metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicContractMatchesPinnedRuntimeMetadata()
    {
        var type = typeof(MinMaxParagraphWidth);
        const BindingFlags members = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        await Assert.That(type.Attributes).IsEqualTo(TypeAttributes.Public | TypeAttributes.SequentialLayout | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit);
        await Assert.That(type.BaseType).IsEqualTo(typeof(ValueType));
        await Assert.That(type.GetInterfaces().SequenceEqual([typeof(IEquatable<MinMaxParagraphWidth>)])).IsTrue();
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(type.GetConstructors(members).Length).IsEqualTo(0);
        await Assert.That(type.GetMethods(members).Length).IsEqualTo(7);
        await Assert.That(type.GetProperties(members).Length).IsEqualTo(2);
        await Assert.That(type.GetFields(members).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(members).Length).IsEqualTo(0);
        await Assert.That(type.GetNestedTypes(BindingFlags.Public).Length).IsEqualTo(0);
        var constructor = type.GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, binder: null, [typeof(double), typeof(double)], modifiers: null)!;
        await Assert.That(constructor.IsAssembly).IsTrue();
        await Assert.That(constructor.GetParameters().Select(parameter => parameter.Name).SequenceEqual(["minWidth", "maxWidth"])).IsTrue();
        await Assert.That(constructor.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(type.GetProperties(members).Select(property => property.Name).Order().SequenceEqual(["MaxWidth", "MinWidth"])).IsTrue();
        foreach (var property in type.GetProperties(members))
        {
            await Assert.That(property.PropertyType == typeof(double) && property.SetMethod is null && property.GetIndexParameters().Length == 0).IsTrue();
            await Assert.That(property.GetCustomAttributesData().Count).IsEqualTo(0);
        }

        foreach (var method in type.GetMethods(members))
        {
            await Assert.That(method.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(method.ReturnParameter.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(method.ReturnParameter.GetRequiredCustomModifiers().Length).IsEqualTo(0);
            await Assert.That(method.ReturnParameter.GetOptionalCustomModifiers().Length).IsEqualTo(0);
            foreach (var parameter in method.GetParameters())
            {
                await Assert.That(parameter.GetCustomAttributesData().Count).IsEqualTo(0);
                await Assert.That(parameter.IsOptional || parameter.HasDefaultValue || parameter.IsIn || parameter.IsOut).IsFalse();
                await Assert.That(parameter.GetRequiredCustomModifiers().Length).IsEqualTo(0);
                await Assert.That(parameter.GetOptionalCustomModifiers().Length).IsEqualTo(0);
            }
        }

        var typedEquality = type.GetMethod(nameof(MinMaxParagraphWidth.Equals), [type])!;
        await Assert.That(typedEquality.ReturnType).IsEqualTo(typeof(bool));
        await Assert.That(typedEquality.GetParameters()[0].Name).IsEqualTo("value");
        await Assert.That(typedEquality.IsVirtual && typedEquality.IsFinal && !typedEquality.IsStatic).IsTrue();
        var objectEquality = type.GetMethod(nameof(MinMaxParagraphWidth.Equals), [typeof(object)])!;
        await Assert.That(objectEquality.GetParameters()[0].Name).IsEqualTo("obj");
        await Assert.That(objectEquality.IsVirtual && !objectEquality.IsFinal && !objectEquality.IsStatic).IsTrue();
        await Assert.That(new NullabilityInfoContext().Create(objectEquality.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        foreach (var name in new[] { "op_Equality", "op_Inequality" })
        {
            var method = type.GetMethod(name, members)!;
            await Assert.That(method.IsStatic && method.IsSpecialName && method.ReturnType == typeof(bool)).IsTrue();
            await Assert.That(method.GetParameters().Select(parameter => parameter.Name).SequenceEqual(["left", "right"])).IsTrue();
            await Assert.That(method.GetParameters().All(parameter => parameter.ParameterType == type)).IsTrue();
        }
    }

    /// <summary>Exercises the canonical internal constructor without adding a public producer or formatter stub.</summary>
    private static MinMaxParagraphWidth Create(double minWidth, double maxWidth) =>
        (MinMaxParagraphWidth)typeof(MinMaxParagraphWidth)
            .GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, binder: null, [typeof(double), typeof(double)], modifiers: null)!
            .Invoke([minWidth, maxWidth]);

    /// <summary>Checks every canonical equality entry point in both operand directions.</summary>
    private static async Task CheckEquality(MinMaxParagraphWidth left, MinMaxParagraphWidth right, bool expected)
    {
        IEquatable<MinMaxParagraphWidth> equatable = left;
        await Assert.That(left == right).IsEqualTo(expected);
        await Assert.That(right == left).IsEqualTo(expected);
        await Assert.That(left != right).IsEqualTo(!expected);
        await Assert.That(right != left).IsEqualTo(!expected);
        await Assert.That(left.Equals(right)).IsEqualTo(expected);
        await Assert.That(right.Equals(left)).IsEqualTo(expected);
        await Assert.That(equatable.Equals(right)).IsEqualTo(expected);
        await Assert.That(left.Equals((object)right)).IsEqualTo(expected);
        await Assert.That(right.Equals((object)left)).IsEqualTo(expected);
        await Assert.That(EqualityComparer<MinMaxParagraphWidth>.Default.Equals(left, right)).IsEqualTo(expected);
    }
}
