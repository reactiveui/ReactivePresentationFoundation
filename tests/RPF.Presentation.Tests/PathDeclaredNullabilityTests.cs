// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks the nullable-oblivious declared path geometry API surface.</summary>
public sealed class PathDeclaredNullabilityTests
{
    /// <summary>Selects members declared directly on each path type.</summary>
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>Path figure and geometry reference members preserve unknown metadata.</summary>
    /// <param name="type">The declared path type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(typeof(PathFigure))]
    [Arguments(typeof(PathGeometry))]
    public async Task DeclaredReferenceMembersAreOblivious(Type type)
    {
        NullabilityInfoContext context = new();
        await CheckFieldsAndProperties(type, context);

        foreach (ConstructorInfo constructor in type.GetConstructors(Declared))
        {
            if (Accessible(constructor))
            {
                await CheckParameters(constructor, context);
            }
        }

        foreach (MethodInfo method in type.GetMethods(Declared))
        {
            if (Accessible(method))
            {
                if (!method.ReturnType.IsValueType)
                {
                    await Assert.That(context.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
                }

                await CheckParameters(method, context);
            }
        }
    }

    /// <summary>IFormattable keeps WPF's canonical format parameter names and unknown metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FigureFormattingInterfaceIsOblivious()
    {
        MethodInfo method = typeof(PathFigure).GetInterfaceMap(typeof(IFormattable)).TargetMethods[0];
        ParameterInfo[] parameters = method.GetParameters();
        NullabilityInfoContext context = new();

        await Assert.That(method.Name).IsEqualTo("System.IFormattable.ToString");
        await Assert.That(parameters[0].Name).IsEqualTo("format");
        await Assert.That(parameters[1].Name).IsEqualTo("provider");
        await Assert.That(context.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        foreach (ParameterInfo parameter in parameters)
        {
            await Assert.That(context.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>Checks declared reference fields and properties.</summary>
    /// <param name="type">The declaring type.</param>
    /// <param name="context">The metadata reader.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckFieldsAndProperties(Type type, NullabilityInfoContext context)
    {
        foreach (FieldInfo field in type.GetFields(Declared))
        {
            if (field.IsPublic && !field.FieldType.IsValueType)
            {
                await Assert.That(context.Create(field).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }

        foreach (PropertyInfo property in type.GetProperties(Declared))
        {
            if (property.GetMethod?.IsPublic == true && !property.PropertyType.IsValueType)
            {
                NullabilityInfo info = context.Create(property);
                await Assert.That(info.ReadState).IsEqualTo(NullabilityState.Unknown);
                await Assert.That(info.WriteState).IsEqualTo(NullabilityState.Unknown);
            }
        }
    }

    /// <summary>Identifies public and protected members in the declared API.</summary>
    /// <param name="method">The method or constructor.</param>
    /// <returns>Whether callers or derived types can access the member.</returns>
    private static bool Accessible(MethodBase method) => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;

    /// <summary>Checks reference parameters declared on an accessible member.</summary>
    /// <param name="member">The method or constructor.</param>
    /// <param name="context">The metadata reader.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckParameters(MethodBase member, NullabilityInfoContext context)
    {
        foreach (ParameterInfo parameter in member.GetParameters())
        {
            Type parameterType = parameter.ParameterType.IsByRef ? parameter.ParameterType.GetElementType()! : parameter.ParameterType;
            if (!parameterType.IsValueType)
            {
                await Assert.That(context.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }
    }
}
