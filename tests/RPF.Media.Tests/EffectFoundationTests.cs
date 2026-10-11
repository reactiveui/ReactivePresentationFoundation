// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace RPF.Media.Tests;

/// <summary>Verifies the shared WPF effect contract independently of concrete effect rendering.</summary>
public sealed class EffectFoundationTests
{
    /// <summary>The mutable test value used to verify independent effect cloning.</summary>
    private const double InitialValue = 17;

    /// <summary>The replacement value applied after cloning.</summary>
    private const double ReplacementValue = 23;

    /// <summary>The context input is a single frozen brush hidden from property browsing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContextInputIsFrozenAndStable()
    {
        var input = Effect.ImplicitInput;
        await Assert.That(input.IsFrozen).IsTrue();
        await Assert.That(ReferenceEquals(input, Effect.ImplicitInput)).IsTrue();
        var property = typeof(Effect).GetProperty(nameof(Effect.ImplicitInput))!;
        await Assert.That(property.GetSetMethod(true)!.IsPrivate).IsTrue();
        var attribute = (BrowsableAttribute)property.GetCustomAttributes(typeof(BrowsableAttribute), false)[0];
        await Assert.That(attribute.Browsable).IsFalse();
        await Assert.That(input.Clone().IsFrozen).IsFalse();
    }

    /// <summary>Both canonical clone methods preserve values in independent mutable instances.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EffectClonesRetainValuesAndIdentityMapping()
    {
        var effect = new ProbeEffect();
        effect.SetValue(ProbeEffect.ValueProperty, InitialValue);
        var clone = effect.Clone();
        var current = effect.CloneCurrentValue();
        effect.SetValue(ProbeEffect.ValueProperty, ReplacementValue);

        await Assert.That(clone.GetValue(ProbeEffect.ValueProperty)).IsEqualTo(InitialValue);
        await Assert.That(current.GetValue(ProbeEffect.ValueProperty)).IsEqualTo(InitialValue);
        await Assert.That(ReferenceEquals(clone, effect)).IsFalse();
        await Assert.That(ReferenceEquals(current, effect)).IsFalse();
        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(current.IsFrozen).IsFalse();
        await Assert.That(ReferenceEquals(effect.Mapping, Transform.Identity)).IsTrue();
    }

    /// <summary>Supplies the internal implementation required by the canonical abstract effect base.</summary>
    private sealed class ProbeEffect : Effect
    {
        /// <summary>Identifies the test effect's ordinary dependency-property storage.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(double),
            typeof(ProbeEffect),
            new(0D));

        /// <summary>Gets the protected default mapping for inspection.</summary>
        internal GeneralTransform Mapping => EffectMapping;

        /// <inheritdoc/>
        internal override Rect GetRenderBounds(Rect contentBounds) => contentBounds;

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ProbeEffect();
    }
}
