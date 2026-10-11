// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Media.Effects;
using RPF;

namespace ShaderRegistryNative;

/// <summary>Checks the exact production registry source in a native executable.</summary>
public sealed class ShaderEffectTypeRegistryTests
{
    /// <summary>Checks private constructor metadata and exact-type lookup in native code.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PreservedPrivateConstructorCanBeInvoked()
    {
        await Assert.That(RuntimeFeature.IsDynamicCodeSupported).IsFalse();
        await Assert.That(ShaderEffectTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        ShaderEffectTypeRegistry.Register(typeof(PrivateEffect));
        await Assert.That(PrivateEffect.Create().Clone()).IsTypeOf<PrivateEffect>();
        await Assert.That(static () => new MissingEffect().Clone()).Throws<InvalidOperationException>();
    }

    /// <summary>Checks constructor errors remain compatible with Activator.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InvalidRegistrationsAndConstructorFailuresArePreserved()
    {
        ShaderEffectTypeRegistry.Register(typeof(ThrowingEffect));
        await Assert.That(static () => ShaderEffectTypeRegistry.Register(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ShaderEffectTypeRegistry.Register(typeof(string))).Throws<ArgumentException>();
        await Assert.That(static () => ShaderEffectTypeRegistry.Register(typeof(ShaderEffect))).Throws<ArgumentException>();
        await Assert.That(static () => new ThrowingEffect(true).Clone()).Throws<TargetInvocationException>();
    }

    /// <summary>An effect with a private constructor.</summary>
    private sealed class PrivateEffect : ShaderEffect
    {
        /// <summary>Initializes a new instance of the <see cref="PrivateEffect"/> class.</summary>
        private PrivateEffect()
        {
        }

        /// <inheritdoc />
        public override int FixtureIdentity => 0;

        /// <summary>Constructs a source effect.</summary>
        /// <returns>The source.</returns>
        public static PrivateEffect Create() => new();
    }

    /// <summary>An unregistered effect.</summary>
    private sealed class MissingEffect : ShaderEffect
    {
        /// <inheritdoc />
        public override int FixtureIdentity => 0;
    }

    /// <summary>An effect with a failing constructor.</summary>
    private sealed class ThrowingEffect : ShaderEffect
    {
        /// <summary>Initializes a new instance of the <see cref="ThrowingEffect"/> class.</summary>
        public ThrowingEffect() => throw new InvalidOperationException("Constructor failed.");

        /// <summary>Initializes a new instance of the <see cref="ThrowingEffect"/> class.</summary>
        /// <param name="source">The source-construction marker.</param>
        public ThrowingEffect(bool source) => _ = source;

        /// <inheritdoc />
        public override int FixtureIdentity => 0;
    }
}
