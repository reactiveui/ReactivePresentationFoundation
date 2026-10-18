// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks source-derived tab-stop behavior and genuine public metadata.</summary>
public sealed class TextTabPropertiesTests
{
    /// <summary>All named alignments retain the location and both distinct character values.</summary>
    /// <param name="alignment">The tab alignment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextTabAlignment.Left)]
    [Arguments(TextTabAlignment.Center)]
    [Arguments(TextTabAlignment.Right)]
    [Arguments(TextTabAlignment.Character)]
    public async Task NamedAlignmentsRetainEveryConstructorArgument(TextTabAlignment alignment)
    {
        var value = new TextTabProperties(alignment: alignment, location: 123.75, tabLeader: '.', aligningChar: ',');
        await Assert.That(value.Alignment).IsEqualTo(alignment);
        await Assert.That(value.Location).IsEqualTo(123.75);
        await Assert.That(value.TabLeader).IsEqualTo((int)'.');
        await Assert.That(value.AligningCharacter).IsEqualTo((int)',');
    }

    /// <summary>Undefined alignments and signed integers outside Unicode ranges remain unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndefinedAlignmentsAndSignedCharacterValuesAreAccepted()
    {
        int[] alignments = [int.MinValue, -1, 4, int.MaxValue];
        int[] characters = [int.MinValue, -1, 0, 0xD800, 0x10FFFF, 0x110000, int.MaxValue];
        foreach (var alignment in alignments)
        {
            foreach (var tabLeader in characters)
            {
                foreach (var aligningChar in characters)
                {
                    var value = new TextTabProperties((TextTabAlignment)alignment, -42.5, tabLeader, aligningChar);
                    await Assert.That((int)value.Alignment).IsEqualTo(alignment);
                    await Assert.That(value.Location).IsEqualTo(-42.5);
                    await Assert.That(value.TabLeader).IsEqualTo(tabLeader);
                    await Assert.That(value.AligningCharacter).IsEqualTo(aligningChar);
                }
            }
        }
    }

    /// <summary>Location preserves signed zeros, subnormals, finite extrema, infinities, and NaN payload bits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocationPreservesEveryRepresentativeDoubleBitPattern()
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
        foreach (var bits in patterns)
        {
            var value = new TextTabProperties(TextTabAlignment.Character, BitConverter.UInt64BitsToDouble(bits), 0x2026, '.');
            await Assert.That(BitConverter.DoubleToUInt64Bits(value.Location)).IsEqualTo(bits);
            await Assert.That(value.Alignment).IsEqualTo(TextTabAlignment.Character);
            await Assert.That(value.TabLeader).IsEqualTo(0x2026);
            await Assert.That(value.AligningCharacter).IsEqualTo((int)'.');
        }
    }

    /// <summary>The class remains unsealed with exactly one required constructor and four nonvirtual getters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicContractMatchesPinnedRuntimeMetadata()
    {
        var type = typeof(TextTabProperties);
        const BindingFlags members = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var nullability = new NullabilityInfoContext();
        await Assert.That(type.Attributes).IsEqualTo(TypeAttributes.Public | TypeAttributes.BeforeFieldInit);
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(type.GetGenericArguments().Length).IsEqualTo(0);
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(type.GetConstructors(members).Length).IsEqualTo(1);
        await Assert.That(type.GetMethods(members).Length).IsEqualTo(4);
        await Assert.That(type.GetProperties(members).Length).IsEqualTo(4);
        await Assert.That(type.GetFields(members).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(members).Length).IsEqualTo(0);
        await Assert.That(type.GetNestedTypes(BindingFlags.Public).Length).IsEqualTo(0);
        var constructor = type.GetConstructor([typeof(TextTabAlignment), typeof(double), typeof(int), typeof(int)])!;
        await Assert.That(constructor.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName);
        await Assert.That(constructor.MethodImplementationFlags).IsEqualTo(MethodImplAttributes.IL);
        await Assert.That(constructor.CallingConvention).IsEqualTo(CallingConventions.Standard | CallingConventions.HasThis);
        await Assert.That(constructor.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(constructor.GetParameters().Select(parameter => parameter.Name).SequenceEqual(["alignment", "location", "tabLeader", "aligningChar"])).IsTrue();
        foreach (var parameter in constructor.GetParameters())
        {
            await Assert.That(parameter.Attributes).IsEqualTo(ParameterAttributes.None);
            await Assert.That(parameter.IsOptional).IsFalse();
            await Assert.That(parameter.HasDefaultValue).IsFalse();
            await Assert.That(parameter.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(parameter.GetRequiredCustomModifiers().Length).IsEqualTo(0);
            await Assert.That(parameter.GetOptionalCustomModifiers().Length).IsEqualTo(0);
            await Assert.That(nullability.Create(parameter).ReadState).IsEqualTo(NullabilityState.NotNull);
            await Assert.That(nullability.Create(parameter).WriteState).IsEqualTo(NullabilityState.NotNull);
        }

        (string Name, Type Type)[] properties =
        [
            ("Alignment", typeof(TextTabAlignment)),
            ("Location", typeof(double)),
            ("TabLeader", typeof(int)),
            ("AligningCharacter", typeof(int)),
        ];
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
            await Assert.That(getter.Name).IsEqualTo("get_" + name);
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

    /// <summary>The already implemented enum retains its exact Int32 constants and has no Flags annotation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExistingAlignmentEnumMatchesPinnedRuntimeMetadata()
    {
        var type = typeof(TextTabAlignment);
        const BindingFlags members = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        await Assert.That(type.Attributes).IsEqualTo(TypeAttributes.Public | TypeAttributes.Sealed);
        await Assert.That(type.BaseType).IsEqualTo(typeof(Enum));
        await Assert.That(Enum.GetUnderlyingType(type)).IsEqualTo(typeof(int));
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(Enum.GetNames<TextTabAlignment>().SequenceEqual(["Left", "Center", "Right", "Character"])).IsTrue();
        await Assert.That((int)TextTabAlignment.Left).IsEqualTo(0);
        await Assert.That((int)TextTabAlignment.Center).IsEqualTo(1);
        await Assert.That((int)TextTabAlignment.Right).IsEqualTo(2);
        await Assert.That((int)TextTabAlignment.Character).IsEqualTo(3);
        await Assert.That(type.GetConstructors(members).Length).IsEqualTo(0);
        await Assert.That(type.GetMethods(members).Length).IsEqualTo(0);
        await Assert.That(type.GetProperties(members).Length).IsEqualTo(0);
        await Assert.That(type.GetFields(members).Length).IsEqualTo(5);
        await Assert.That(type.GetEvents(members).Length).IsEqualTo(0);
        await Assert.That(type.GetNestedTypes(BindingFlags.Public).Length).IsEqualTo(0);
        foreach (var name in Enum.GetNames<TextTabAlignment>())
        {
            var field = type.GetField(name, members)!;
            await Assert.That(field.FieldType).IsEqualTo(type);
            await Assert.That(field.Attributes).IsEqualTo(FieldAttributes.Public | FieldAttributes.Static | FieldAttributes.Literal | FieldAttributes.HasDefault);
            await Assert.That(field.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(field.GetRequiredCustomModifiers().Length).IsEqualTo(0);
            await Assert.That(field.GetOptionalCustomModifiers().Length).IsEqualTo(0);
        }

        var backingField = type.GetField("value__", members)!;
        await Assert.That(backingField.FieldType).IsEqualTo(typeof(int));
        await Assert.That(backingField.Attributes).IsEqualTo(FieldAttributes.Public | FieldAttributes.SpecialName | FieldAttributes.RTSpecialName);
        await Assert.That(backingField.GetCustomAttributesData().Count).IsEqualTo(0);
    }
}
