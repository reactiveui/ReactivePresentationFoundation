// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks nullable-oblivious reference metadata on text effect resolution APIs.</summary>
public sealed class TextEffectResolverAnnotationTests
{
    /// <summary>The reference slots accepted by the resolver.</summary>
    private const int ResolveParameterCount = 3;

    /// <summary>Resolver parameters, the returned array, and its element retain oblivious metadata.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ResolverReferenceSlotsAreOblivious()
    {
        MethodInfo resolve = typeof(TextEffectResolver).GetMethod(nameof(TextEffectResolver.Resolve))!;
        ParameterInfo[] parameters = resolve.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(ResolveParameterCount);

        NullabilityInfoContext context = new();
        foreach (ParameterInfo parameter in parameters)
        {
            await Assert.That(context.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        }

        NullabilityInfo result = context.Create(resolve.ReturnParameter);
        await Assert.That(result.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(result.ElementType!.ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Target properties preserve WPF's oblivious getter metadata.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TargetPropertiesAreOblivious()
    {
        NullabilityInfoContext context = new();
        PropertyInfo element = typeof(TextEffectTarget).GetProperty(nameof(TextEffectTarget.Element))!;
        PropertyInfo effect = typeof(TextEffectTarget).GetProperty(nameof(TextEffectTarget.TextEffect))!;

        await Assert.That(context.Create(element).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(effect).ReadState).IsEqualTo(NullabilityState.Unknown);
    }
}
