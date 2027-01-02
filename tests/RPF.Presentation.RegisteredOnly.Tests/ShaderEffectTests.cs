// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media.Effects;
using RPF;

namespace ShaderEffectAot;

/// <summary>Checks cloning of registered shader effects with reflection fallback disabled.</summary>
public sealed class ShaderEffectTests
{
    /// <summary>The source padding, different from the constructor default.</summary>
    private const double SourcePadding = 3;

    /// <summary>Checks that a clone uses the private constructor and preserves custom fields.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PrivateConstructorAndCloneFieldsSurvive()
    {
        await Assert.That(ShaderEffectTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        ShaderEffectTypeRegistry.Register(typeof(PrivateEffect));
        var source = PrivateEffect.Create();
        source.Left = SourcePadding;
        var clone = (PrivateEffect)source.Clone();
        await Assert.That(clone).IsNotSameReferenceAs(source);
        await Assert.That(clone.Left).IsEqualTo(SourcePadding);
        await Assert.That(((PrivateEffect)source.CloneCurrentValue()).Left).IsEqualTo(SourcePadding);
        await Assert.That(((PrivateEffect)source.GetAsFrozen()).IsFrozen).IsTrue();
        await Assert.That(((PrivateEffect)source.GetCurrentValueAsFrozen()).IsFrozen).IsTrue();
    }

    /// <summary>Checks clear failures for missing and invalid registrations.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InvalidAndUnregisteredTypesAreRejected()
    {
        await Assert.That(static () => ShaderEffectTypeRegistry.Register(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ShaderEffectTypeRegistry.Register(typeof(string))).Throws<ArgumentException>();
        await Assert.That(static () => ShaderEffectTypeRegistry.Register(typeof(ShaderEffect))).Throws<ArgumentException>();
        await Assert.That(static () => new UnregisteredEffect().Clone()).Throws<InvalidOperationException>();
    }

    /// <summary>Checks the reflection-compatible failures of registered constructors.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ConstructorFailuresKeepActivatorSemantics()
    {
        ShaderEffectTypeRegistry.Register(typeof(NoDefaultEffect));
        ShaderEffectTypeRegistry.Register(typeof(ThrowingEffect));
        var missing = new NoDefaultEffect(true);
        var throwing = new ThrowingEffect(true);
        await Assert.That(() => missing.Clone()).Throws<MissingMethodException>();
        await Assert.That(() => throwing.Clone()).Throws<TargetInvocationException>();
    }

    /// <summary>A shader effect whose constructor is private.</summary>
    private sealed class PrivateEffect : ShaderEffect
    {
        /// <summary>Initializes a new instance of the <see cref="PrivateEffect"/> class.</summary>
        private PrivateEffect()
        {
        }

        /// <summary>Gets or sets the copied padding.</summary>
        public double Left
        {
            get => PaddingLeft;
            set => PaddingLeft = value;
        }

        /// <summary>Creates a source effect.</summary>
        /// <returns>The effect.</returns>
        public static PrivateEffect Create() => new();
    }

    /// <summary>An effect intentionally lacking registration.</summary>
    private sealed class UnregisteredEffect : ShaderEffect;

    /// <summary>An effect without a parameterless constructor.</summary>
    private sealed class NoDefaultEffect : ShaderEffect
    {
        /// <summary>Initializes a new instance of the <see cref="NoDefaultEffect"/> class.</summary>
        /// <param name="source">A source-construction marker.</param>
        public NoDefaultEffect(bool source) => _ = source;
    }

    /// <summary>An effect whose parameterless constructor fails.</summary>
    private sealed class ThrowingEffect : ShaderEffect
    {
        /// <summary>Initializes a new instance of the <see cref="ThrowingEffect"/> class.</summary>
        public ThrowingEffect() => throw new InvalidOperationException("Constructor failed.");

        /// <summary>Initializes a new instance of the <see cref="ThrowingEffect"/> class.</summary>
        /// <param name="source">A source-construction marker.</param>
        public ThrowingEffect(bool source) => _ = source;
    }
}
