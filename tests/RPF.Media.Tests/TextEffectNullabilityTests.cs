// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Media.Tests;

/// <summary>Checks that TextEffect retains WPF's nullable-oblivious reference contract.</summary>
public sealed class TextEffectNullabilityTests
{
    /// <summary>The constructor's reference parameter count.</summary>
    private const int ReferenceParameterCount = 3;

    /// <summary>All public reference slots on TextEffect are nullable-oblivious in the WPF reference.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReferenceSlotsHaveUnknownNullability()
    {
        NullabilityInfoContext context = new();
        var type = typeof(TextEffect);
        foreach (var name in new[]
        {
            nameof(TextEffect.ClipProperty),
            nameof(TextEffect.ForegroundProperty),
            nameof(TextEffect.PositionCountProperty),
            nameof(TextEffect.PositionStartProperty),
            nameof(TextEffect.TransformProperty),
        })
        {
            var field = type.GetField(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
            await Assert.That(context.Create(field).ReadState).IsEqualTo(NullabilityState.Unknown);
        }

        foreach (var name in new[] { nameof(TextEffect.Transform), nameof(TextEffect.Foreground), nameof(TextEffect.Clip) })
        {
            var property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
            var nullability = context.Create(property);
            await Assert.That(nullability.ReadState).IsEqualTo(NullabilityState.Unknown);
            await Assert.That(nullability.WriteState).IsEqualTo(NullabilityState.Unknown);
        }

        var constructor = type.GetConstructor([typeof(Transform), typeof(Brush), typeof(Geometry), typeof(int), typeof(int)])!;
        var constructorParameters = constructor.GetParameters();
        for (var index = 0; index < ReferenceParameterCount; index++)
        {
            await Assert.That(context.Create(constructorParameters[index]).ReadState).IsEqualTo(NullabilityState.Unknown);
        }

        foreach (var methodName in new[] { nameof(TextEffect.Clone), nameof(TextEffect.CloneCurrentValue) })
        {
            var method = type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
            await Assert.That(context.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        }

        var factory = type.GetMethod("CreateInstanceCore", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        await Assert.That(context.Create(factory.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
    }
}
