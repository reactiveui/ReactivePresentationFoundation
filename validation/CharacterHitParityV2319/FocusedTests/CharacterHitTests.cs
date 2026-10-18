// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks pinned WPF character-hit behavior and genuine public metadata.</summary>
public sealed class CharacterHitTests
{
    /// <summary>The constructor retains all signed component values without normalization or validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorRetainsSignedComponentMatrix()
    {
        int[] components = [int.MinValue, -1, 0, 1, int.MaxValue];
        foreach (var firstCharacterIndex in components)
        {
            foreach (var trailingLength in components)
            {
                var value = new CharacterHit(firstCharacterIndex, trailingLength);
                await Assert.That(value.FirstCharacterIndex).IsEqualTo(firstCharacterIndex);
                await Assert.That(value.TrailingLength).IsEqualTo(trailingLength);
            }
        }
    }

    /// <summary>A zero-initialized hit has the same value as the explicit zero pair.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultIsTheZeroPair()
    {
        CharacterHit value = default;
        await Assert.That(value.FirstCharacterIndex).IsEqualTo(0);
        await Assert.That(value.TrailingLength).IsEqualTo(0);
        await Assert.That(value.Equals(new CharacterHit(0, 0))).IsTrue();
        await Assert.That(value.GetHashCode()).IsEqualTo(0);
    }

    /// <summary>Every equality entry point compares both stored components, including each inequality branch.</summary>
    /// <param name="leftIndex">The first index.</param>
    /// <param name="leftLength">The first length.</param>
    /// <param name="rightIndex">The second index.</param>
    /// <param name="rightLength">The second length.</param>
    /// <param name="expected">The expected equality.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 0, 0, 0, true)]
    [Arguments(-7, -3, -7, -3, true)]
    [Arguments(int.MinValue, int.MaxValue, int.MinValue, int.MaxValue, true)]
    [Arguments(3, 2, 4, 2, false)]
    [Arguments(3, 2, 3, 1, false)]
    [Arguments(3, 2, 4, 1, false)]
    [Arguments(3, 2, 5, 0, false)]
    [Arguments(int.MinValue, int.MinValue, int.MaxValue, int.MaxValue, false)]
    public async Task EqualityUsesBothComponents(int leftIndex, int leftLength, int rightIndex, int rightLength, bool expected)
    {
        var left = new CharacterHit(leftIndex, leftLength);
        var right = new CharacterHit(rightIndex, rightLength);
        IEquatable<CharacterHit> equatable = left;
        await Assert.That(left == right).IsEqualTo(expected);
        await Assert.That(right == left).IsEqualTo(expected);
        await Assert.That(left != right).IsEqualTo(!expected);
        await Assert.That(right != left).IsEqualTo(!expected);
        await Assert.That(left.Equals(right)).IsEqualTo(expected);
        await Assert.That(right.Equals(left)).IsEqualTo(expected);
        await Assert.That(equatable.Equals(right)).IsEqualTo(expected);
        await Assert.That(left.Equals((object)right)).IsEqualTo(expected);
        await Assert.That(right.Equals((object)left)).IsEqualTo(expected);
        await Assert.That(EqualityComparer<CharacterHit>.Default.Equals(left, right)).IsEqualTo(expected);
    }

    /// <summary>Object equality rejects null and non-hit objects even when they carry the same components.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ObjectEqualityRejectsNullAndOtherTypes()
    {
        var value = new CharacterHit(3, 2);
        await Assert.That(value.Equals(null)).IsFalse();
        await Assert.That(value.Equals((object)3)).IsFalse();
        await Assert.That(value.Equals((object)(3, 2))).IsFalse();
        await Assert.That(value.Equals(new object())).IsFalse();
    }

    /// <summary>Hash values preserve canonical XOR including signed endpoints and expected collisions.</summary>
    /// <param name="firstCharacterIndex">The stored index.</param>
    /// <param name="trailingLength">The stored length.</param>
    /// <param name="expected">The expected hash.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 0, 0)]
    [Arguments(3, 2, 1)]
    [Arguments(2, 3, 1)]
    [Arguments(-1, 0, -1)]
    [Arguments(0, int.MinValue, int.MinValue)]
    [Arguments(int.MaxValue, 0, int.MaxValue)]
    [Arguments(int.MinValue, int.MaxValue, -1)]
    [Arguments(int.MinValue, int.MinValue, 0)]
    [Arguments(int.MaxValue, int.MaxValue, 0)]
    public async Task HashMatchesPinnedValues(int firstCharacterIndex, int trailingLength, int expected) =>
        await Assert.That(new CharacterHit(firstCharacterIndex, trailingLength).GetHashCode()).IsEqualTo(expected);

    /// <summary>Equal copies coalesce while unequal XOR collisions remain distinct collection keys.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HashCollectionsDistinguishCollisionsAndCoalesceCopies()
    {
        var first = new CharacterHit(3, 2);
        var equalCopy = first;
        var collision = new CharacterHit(2, 3);
        var diagonal = new CharacterHit(int.MinValue, int.MinValue);
        var set = new HashSet<CharacterHit> { first, equalCopy, collision, default, new(0, 0), diagonal };
        await Assert.That(set.Count).IsEqualTo(4);
        await Assert.That(set.Contains(new CharacterHit(3, 2))).IsTrue();
        await Assert.That(set.Contains(new CharacterHit(3, 3))).IsFalse();
        var dictionary = new Dictionary<CharacterHit, string>
        {
            [first] = "first",
            [collision] = "collision",
            [default] = "zero",
            [diagonal] = "diagonal",
        };
        dictionary[equalCopy] = "updated";
        await Assert.That(dictionary.Count).IsEqualTo(4);
        await Assert.That(dictionary[new CharacterHit(3, 2)]).IsEqualTo("updated");
        await Assert.That(dictionary[collision]).IsEqualTo("collision");
        await Assert.That(dictionary[new CharacterHit(0, 0)]).IsEqualTo("zero");
        await Assert.That(dictionary[diagonal]).IsEqualTo("diagonal");
    }

    /// <summary>The public surface retains the nonreadonly WPF value type, signatures, and unannotated object parameter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicContractMatchesPinnedRuntimeMetadata()
    {
        var type = typeof(CharacterHit);
        const BindingFlags members = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        await Assert.That(type.Attributes).IsEqualTo(TypeAttributes.Public | TypeAttributes.SequentialLayout | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit);
        await Assert.That(type.BaseType).IsEqualTo(typeof(ValueType));
        await Assert.That(type.GetInterfaces().SequenceEqual([typeof(IEquatable<CharacterHit>)])).IsTrue();
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(type.GetConstructors(members).Length).IsEqualTo(1);
        await Assert.That(type.GetMethods(members).Length).IsEqualTo(7);
        await Assert.That(type.GetProperties(members).Length).IsEqualTo(2);
        await Assert.That(type.GetFields(members).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(members).Length).IsEqualTo(0);
        await Assert.That(type.GetNestedTypes(BindingFlags.Public).Length).IsEqualTo(0);
        var constructor = type.GetConstructor([typeof(int), typeof(int)])!;
        await Assert.That(constructor.GetParameters().Select(parameter => parameter.Name).SequenceEqual(["firstCharacterIndex", "trailingLength"])).IsTrue();
        await Assert.That(constructor.GetCustomAttributesData().Count).IsEqualTo(0);
        foreach (var property in type.GetProperties(members))
        {
            await Assert.That(property.PropertyType == typeof(int) && property.SetMethod is null && property.GetIndexParameters().Length == 0).IsTrue();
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

        var typedEquality = type.GetMethod(nameof(CharacterHit.Equals), [type])!;
        await Assert.That(typedEquality.ReturnType).IsEqualTo(typeof(bool));
        await Assert.That(typedEquality.GetParameters()[0].Name).IsEqualTo("obj");
        await Assert.That(typedEquality.IsVirtual && typedEquality.IsFinal && !typedEquality.IsStatic).IsTrue();
        var objectEquality = type.GetMethod(nameof(CharacterHit.Equals), [typeof(object)])!;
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
}
