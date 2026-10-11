// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF's nullable-oblivious declared brush contract.</summary>
public sealed class BrushTopLevelNullabilityTests
{
    /// <summary>The declared member visibility inspected by the contract check.</summary>
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>Accessible reference-typed declarations preserve WPF's unknown nullability state.</summary>
    /// <param name="type">The brush contract to inspect.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(typeof(Brush))]
    [Arguments(typeof(SolidColorBrush))]
    [Arguments(typeof(GradientBrush))]
    [Arguments(typeof(LinearGradientBrush))]
    [Arguments(typeof(RadialGradientBrush))]
    public async Task DeclaredReferenceAnnotationsMatchWpf(Type type)
    {
        NullabilityInfoContext context = new();
        await AssertFieldReferences(context, type);
        await AssertPropertyReferences(context, type);
        foreach (var method in type.GetMethods(Declared))
        {
            if (!Accessible(method))
            {
                continue;
            }

            await AssertMethodReferences(context, method);
        }

        await AssertConstructorReferences(context, type);
        if (type != typeof(Brush))
        {
            return;
        }

        await AssertMethodReferences(context, type.GetInterfaceMap(typeof(IFormattable)).TargetMethods[0]);
    }

    /// <summary>Checks reference-typed accessible field annotations.</summary>
    /// <param name="context">The nullability metadata reader.</param>
    /// <param name="type">The brush contract.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertFieldReferences(NullabilityInfoContext context, Type type)
    {
        foreach (var field in type.GetFields(Declared))
        {
            if ((field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly) && !field.FieldType.IsValueType)
            {
                await Assert.That(context.Create(field).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }
    }

    /// <summary>Checks reference-typed accessible property annotations.</summary>
    /// <param name="context">The nullability metadata reader.</param>
    /// <param name="type">The brush contract.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPropertyReferences(NullabilityInfoContext context, Type type)
    {
        foreach (var property in type.GetProperties(Declared))
        {
            if (property.GetMethod is not { } getter || !Accessible(getter) || property.PropertyType.IsValueType)
            {
                continue;
            }

            await Assert.That(context.Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
            await Assert.That(context.Create(property).WriteState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>Checks all reference parameters of accessible declared constructors.</summary>
    /// <param name="context">The nullability metadata reader.</param>
    /// <param name="type">The brush contract.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertConstructorReferences(NullabilityInfoContext context, Type type)
    {
        foreach (var constructor in type.GetConstructors(Declared))
        {
            if (!Accessible(constructor))
            {
                continue;
            }

            foreach (var parameter in constructor.GetParameters())
            {
                await AssertReferenceParameter(context, parameter);
            }
        }
    }

    /// <summary>Checks a method's reference return and parameter annotations.</summary>
    /// <param name="context">The nullability metadata reader.</param>
    /// <param name="method">The selected method.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertMethodReferences(NullabilityInfoContext context, MethodInfo method)
    {
        await AssertReferenceParameter(context, method.ReturnParameter);
        foreach (var parameter in method.GetParameters())
        {
            await AssertReferenceParameter(context, parameter);
        }
    }

    /// <summary>Checks reference slots while excluding value-typed metadata.</summary>
    /// <param name="context">The nullability metadata reader.</param>
    /// <param name="parameter">A parameter or return slot.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task AssertReferenceParameter(NullabilityInfoContext context, ParameterInfo parameter)
    {
        if (parameter.ParameterType.IsValueType)
        {
            return;
        }

        await Assert.That(context.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Determines whether a method is part of the public or protected API.</summary>
    /// <param name="method">The member to inspect.</param>
    /// <returns>Whether the member is publicly or derivationally accessible.</returns>
    private static bool Accessible(MethodBase method) => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;
}
