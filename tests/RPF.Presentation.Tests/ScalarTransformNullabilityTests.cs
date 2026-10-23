// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks nullable-oblivious reference declarations on scalar transforms.</summary>
public sealed class ScalarTransformNullabilityTests
{
    /// <summary>Selects the members declared directly on each transform.</summary>
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>The dependency property count declared by a translation.</summary>
    private const int TranslationFieldCount = 2;

    /// <summary>The dependency property count declared by a rotation.</summary>
    private const int RotationFieldCount = 3;

    /// <summary>The dependency property count declared by a scale or skew.</summary>
    private const int CenteredFieldCount = 4;

    /// <summary>The clone, current-value clone, and instance factory reference returns.</summary>
    private const int ReferenceReturnCount = 3;

    /// <summary>Declared public and protected reference slots preserve WPF's unknown nullable metadata.</summary>
    /// <param name="type">The scalar transform declaration.</param>
    /// <param name="expectedFields">The expected dependency property field count.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(typeof(MatrixTransform), 1)]
    [Arguments(typeof(TranslateTransform), TranslationFieldCount)]
    [Arguments(typeof(ScaleTransform), CenteredFieldCount)]
    [Arguments(typeof(RotateTransform), RotationFieldCount)]
    [Arguments(typeof(SkewTransform), CenteredFieldCount)]
    public async Task DeclaredReferenceMembersAreOblivious(Type type, int expectedFields)
    {
        NullabilityInfoContext context = new();
        var fieldCount = 0;
        foreach (FieldInfo field in type.GetFields(Declared))
        {
            if (Accessible(field) && !field.FieldType.IsValueType)
            {
                fieldCount++;
                NullabilityInfo info = context.Create(field);
                await Assert.That(info.ReadState).IsEqualTo(NullabilityState.Unknown);
                await Assert.That(info.WriteState).IsEqualTo(NullabilityState.Unknown);
            }
        }

        await Assert.That(fieldCount).IsEqualTo(expectedFields);
        var returnCount = 0;
        foreach (MethodInfo method in type.GetMethods(Declared))
        {
            if (!Accessible(method))
            {
                continue;
            }

            if (!method.ReturnType.IsValueType)
            {
                returnCount++;
                await AssertReferenceSlot(context, method.ReturnParameter);
            }

            await AssertParameters(context, method);
        }

        await Assert.That(returnCount).IsEqualTo(ReferenceReturnCount);
        foreach (ConstructorInfo constructor in type.GetConstructors(Declared))
        {
            if (Accessible(constructor))
            {
                await AssertParameters(context, constructor);
            }
        }
    }

    /// <summary>Checks every reference parameter on an accessible member.</summary>
    /// <param name="context">The nullable metadata reader.</param>
    /// <param name="member">The declared method or constructor.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertParameters(NullabilityInfoContext context, MethodBase member)
    {
        foreach (ParameterInfo parameter in member.GetParameters())
        {
            await AssertReferenceSlot(context, parameter);
        }
    }

    /// <summary>Checks a reference parameter or method return slot.</summary>
    /// <param name="context">The nullable metadata reader.</param>
    /// <param name="parameter">The parameter or return metadata.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task AssertReferenceSlot(NullabilityInfoContext context, ParameterInfo parameter)
    {
        Type slotType = parameter.ParameterType.IsByRef ? parameter.ParameterType.GetElementType()! : parameter.ParameterType;
        if (slotType.IsValueType)
        {
            return;
        }

        await Assert.That(context.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Determines whether a declared method belongs to the public or protected API.</summary>
    /// <param name="member">The method or constructor to inspect.</param>
    /// <returns>Whether callers or derived types can access the member.</returns>
    private static bool Accessible(MethodBase member) => member.IsPublic || member.IsFamily || member.IsFamilyOrAssembly;

    /// <summary>Determines whether a field belongs to the public or protected API.</summary>
    /// <param name="field">The declared field.</param>
    /// <returns>Whether callers or derived types can access it.</returns>
    private static bool Accessible(FieldInfo field) => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly;
}
