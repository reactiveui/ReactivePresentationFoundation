// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF;

namespace RPF.Presentation.Tests;

/// <summary>Checks generated metadata for directly constructed named binding targets.</summary>
[NotInParallel]
public sealed class BindingGeneratedNamedTargetTests
{
    /// <summary>The target's CLR metadata is registered during registered-only startup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectNamedTargetIsRegisteredAtStartup()
    {
        if (RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            Skip.Test("Run with RPF.ReflectionFallbackEnabled disabled at startup.");
            return;
        }

        using var expression = new DirectNamedBindingTarget().SetBinding(nameof(DirectNamedBindingTarget.Label), new Binding { Source = "bound" });
        var property = RuntimeTypeRegistry.GetPublicProperty(typeof(DirectNamedBindingTarget), nameof(DirectNamedBindingTarget.Label));
        await Assert.That(property).IsNotNull();
        await Assert.That(((DirectNamedBindingTarget)expression.Target).Label).IsEqualTo("bound");
    }

    /// <summary>A local target's constructed type is registered during registered-only startup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalNamedTargetIsRegisteredAtStartup()
    {
        if (RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            Skip.Test("Run with RPF.ReflectionFallbackEnabled disabled at startup.");
            return;
        }

        FrameworkElement target = new LocalNamedBindingTarget();
        using var expression = target.SetBinding(nameof(LocalNamedBindingTarget.Label), new Binding { Source = "local" });
        var property = RuntimeTypeRegistry.GetPublicProperty(target.GetType(), nameof(LocalNamedBindingTarget.Label));
        await Assert.That(property).IsNotNull();
        await Assert.That(((LocalNamedBindingTarget)expression.Target).Label).IsEqualTo("local");
    }
}
