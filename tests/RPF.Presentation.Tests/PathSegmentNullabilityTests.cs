// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks the nullable-oblivious declarations of the path segment family.</summary>
public sealed class PathSegmentNullabilityTests
{
    /// <summary>Selects declared public and protected members for inspection.</summary>
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>Reference fields, properties, returns and parameters retain unknown annotations.</summary>
    /// <param name="type">The segment type to inspect.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(typeof(PathSegment))]
    [Arguments(typeof(ArcSegment))]
    [Arguments(typeof(BezierSegment))]
    [Arguments(typeof(QuadraticBezierSegment))]
    [Arguments(typeof(LineSegment))]
    [Arguments(typeof(PolyLineSegment))]
    [Arguments(typeof(PolyBezierSegment))]
    [Arguments(typeof(PolyQuadraticBezierSegment))]
    public async Task ReferenceMembersAreOblivious(Type type)
    {
        NullabilityInfoContext context = new();
        foreach (FieldInfo field in type.GetFields(Declared))
        {
            if (field.IsPublic && !field.FieldType.IsValueType)
            {
                await Assert.That(context.Create(field).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }

        await CheckProperties(type, context);
        await CheckMethods(type, context);
        foreach (ConstructorInfo constructor in type.GetConstructors(Declared))
        {
            if (constructor.IsPublic || constructor.IsFamily || constructor.IsFamilyOrAssembly)
            {
                await CheckParameters(constructor, context);
            }
        }
    }

    /// <summary>Nullable-enabled application code can clear each poly-segment point collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PolySegmentPointsAcceptNull()
    {
        PolyLineSegment line = new() { Points = null };
        PolyBezierSegment bezier = new() { Points = null };
        PolyQuadraticBezierSegment quadratic = new() { Points = null };
        await Assert.That(line.Points).IsNull();
        await Assert.That(bezier.Points).IsNull();
        await Assert.That(quadratic.Points).IsNull();
    }

    /// <summary>Checks declared public reference properties and their writable annotations.</summary>
    /// <param name="type">The declaring type.</param>
    /// <param name="context">The metadata reader.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckProperties(Type type, NullabilityInfoContext context)
    {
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

    /// <summary>Checks accessible method returns and parameters, including accessors.</summary>
    /// <param name="type">The declaring type.</param>
    /// <param name="context">The metadata reader.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckMethods(Type type, NullabilityInfoContext context)
    {
        foreach (MethodInfo method in type.GetMethods(Declared))
        {
            if (method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly)
            {
                if (!method.ReturnType.IsValueType)
                {
                    await Assert.That(context.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
                }

                await CheckParameters(method, context);
            }
        }
    }

    /// <summary>Checks top-level reference parameters on one accessible member.</summary>
    /// <param name="method">The method or constructor.</param>
    /// <param name="context">The metadata reader.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckParameters(MethodBase method, NullabilityInfoContext context)
    {
        foreach (ParameterInfo parameter in method.GetParameters())
        {
            if (!parameter.ParameterType.IsValueType)
            {
                await Assert.That(context.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }
    }
}
