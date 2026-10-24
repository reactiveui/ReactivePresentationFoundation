// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Effects;

namespace RPF.Media.Tests;

/// <summary>Verifies canonical legacy and modern visual effect state transitions.</summary>
public sealed class ContainerVisualEffectTests
{
    /// <summary>Removing a nonnull legacy effect clears its input and permits a modern effect.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task RemovingLegacyEffectClearsInputAndAllowsModernEffect()
    {
        var owner = new ContainerVisual();
        var legacy = new ProbeLegacyEffect();
        var input = new BitmapEffectInput();
        var modern = new ProbeEffect();
        SetLegacyInput(owner, input);
        SetLegacyEffect(owner, legacy);
        await Assert.That(() => owner.Effect = modern).ThrowsExactly<Exception>();
        owner.Effect = null!;
        await Assert.That(GetLegacyInput(owner)).IsSameReferenceAs(input);
        SetLegacyEffect(owner, null);
        await Assert.That(GetLegacyInput(owner)).IsNull();
        owner.Effect = modern;
        await Assert.That(owner.Effect).IsSameReferenceAs(modern);
        await Assert.That(() => SetLegacyInput(owner, input)).ThrowsExactly<Exception>();
        await Assert.That(() => SetLegacyEffect(owner, legacy)).ThrowsExactly<Exception>();
        SetLegacyInput(owner, null);
        SetLegacyEffect(owner, null);
        await Assert.That(owner.Effect).IsSameReferenceAs(modern);
    }

    /// <summary>Clearing an input alone retains WPF's legacy state until a nonnull effect is set and removed.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ClearingInputAlonePreservesLegacyState()
    {
        var owner = new ContainerVisual();
        var modern = new ProbeEffect();
        SetLegacyInput(owner, new());
        SetLegacyInput(owner, null);
        SetLegacyEffect(owner, null);
        await Assert.That(GetLegacyInput(owner)).IsNull();
        await Assert.That(() => owner.Effect = modern).ThrowsExactly<Exception>();
        SetLegacyEffect(owner, new ProbeLegacyEffect());
        SetLegacyEffect(owner, null);
        owner.Effect = modern;
        await Assert.That(owner.Effect).IsSameReferenceAs(modern);
    }

    /// <summary>Calls only the canonical obsolete effect property.</summary>
    /// <param name="owner">The retained visual.</param>
    /// <param name="effect">The legacy effect to assign.</param>
    private static void SetLegacyEffect(ContainerVisual owner, BitmapEffect? effect)
    {
#pragma warning disable CS0618 // Exercise the canonical WPF legacy effect property.
        owner.BitmapEffect = effect!;
#pragma warning restore CS0618
    }

    /// <summary>Calls only the canonical obsolete effect input property.</summary>
    /// <param name="owner">The retained visual.</param>
    /// <param name="input">The legacy input to assign.</param>
    private static void SetLegacyInput(ContainerVisual owner, BitmapEffectInput? input)
    {
#pragma warning disable CS0618 // Exercise the canonical WPF legacy effect input property.
        owner.BitmapEffectInput = input!;
#pragma warning restore CS0618
    }

    /// <summary>Reads the canonical obsolete effect input property.</summary>
    /// <param name="owner">The retained visual.</param>
    /// <returns>The retained legacy input.</returns>
    private static BitmapEffectInput? GetLegacyInput(ContainerVisual owner)
    {
#pragma warning disable CS0618 // Exercise the canonical WPF legacy effect input property.
        return owner.BitmapEffectInput;
#pragma warning restore CS0618
    }

    /// <summary>Supplies the canonical abstract modern effect contract without rendering a concrete effect.</summary>
    private sealed class ProbeEffect : Effect
    {
        /// <inheritdoc/>
        internal override Rect GetRenderBounds(Rect contentBounds) => contentBounds;

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ProbeEffect();
    }

    /// <summary>Supplies the retired abstract effect hooks solely for property-state transitions.</summary>
    private sealed class ProbeLegacyEffect : BitmapEffect
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ProbeLegacyEffect();

        /// <inheritdoc/>
        [SuppressMessage("Design", "SST2310", Justification = "This test overrides the obsolete WPF BitmapEffect extension contract to verify legacy visual state.")]
        [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
        protected override SafeHandle CreateUnmanagedEffect() => null!;

        /// <inheritdoc/>
        [SuppressMessage("Design", "SST2310", Justification = "This test overrides the obsolete WPF BitmapEffect extension contract to verify legacy visual state.")]
        [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
        protected override void UpdateUnmanagedPropertyState(SafeHandle unmanagedEffect)
        {
        }
    }
}
