// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks nullable-oblivious metadata on the canonical path conversion API.</summary>
public sealed class PathConversionNullabilityTests
{
    /// <summary>Both the geometry parameter and returned path retain WPF's oblivious contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParameterAndReturnMetadataRemainOblivious()
    {
        MethodInfo method = typeof(PathGeometry).GetMethod(nameof(PathGeometry.CreateFromGeometry), [typeof(Geometry)])!;
        NullabilityInfoContext context = new();
        await Assert.That(context.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(method.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(method.GetParameters()[0].Name).IsEqualTo("geometry");
        await Assert.That(PathGeometry.CreateFromGeometry(null!)).IsNull();
    }

    /// <summary>Constructors and core figure operations preserve WPF's oblivious reference metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CorePathApiReferenceMetadataRemainsOblivious()
    {
        NullabilityInfoContext context = new();
        ConstructorInfo[] constructors =
        [
            typeof(PathGeometry).GetConstructor([typeof(IEnumerable<PathFigure>)])!,
            typeof(PathGeometry).GetConstructor([typeof(IEnumerable<PathFigure>), typeof(FillRule), typeof(Transform)])!,
        ];

        foreach (ConstructorInfo constructor in constructors)
        {
            foreach (ParameterInfo parameter in constructor.GetParameters())
            {
                if (!parameter.ParameterType.IsValueType)
                {
                    await Assert.That(context.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
                }
            }
        }

        PropertyInfo figures = typeof(PathGeometry).GetProperty(nameof(PathGeometry.Figures))!;
        await Assert.That(context.Create(figures).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(figures).WriteState).IsEqualTo(NullabilityState.Unknown);

        MethodInfo addGeometry = typeof(PathGeometry).GetMethod(nameof(PathGeometry.AddGeometry))!;
        await Assert.That(context.Create(addGeometry.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
    }
}
