// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Effects;

namespace RPF.Presentation.Tests;

/// <summary>Checks that cloning a shader effect follows the global reflection switch of the runtime type registry.</summary>
[NotInParallel]
public sealed class ShaderEffectRegistrationTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>With reflection allowed, an effect type that was never registered is cloned.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnregisteredEffectIsClonedWhenReflectionIsAllowed()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, true);
        try
        {
            var clone = new UnregisteredEffect().Clone();

            await Assert.That(clone).IsTypeOf<UnregisteredEffect>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection off, an effect type that was never registered cannot be cloned.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnregisteredEffectIsRefusedWhenReflectionIsOff()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            await Assert.That(static () => new UnregisteredOnlyEffect().Clone()).Throws<InvalidOperationException>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection off, a registered effect type is cloned from its preserved constructor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredEffectIsClonedWhenReflectionIsOff()
    {
        ShaderEffectTypeRegistry.Register(typeof(RegisteredEffect));
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var clone = new RegisteredEffect().Clone();

            await Assert.That(clone).IsTypeOf<RegisteredEffect>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>An effect that no test registers and that is cloned with reflection on.</summary>
    private sealed class UnregisteredEffect : ShaderEffect
    {
    }

    /// <summary>An effect that no test registers and that is cloned with reflection off.</summary>
    private sealed class UnregisteredOnlyEffect : ShaderEffect
    {
    }

    /// <summary>An effect that a test registers.</summary>
    private sealed class RegisteredEffect : ShaderEffect
    {
    }
}
