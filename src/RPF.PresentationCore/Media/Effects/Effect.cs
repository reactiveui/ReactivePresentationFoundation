// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Contract follows .NET WPF, licensed under the MIT license.
namespace System.Windows.Media.Effects;

/// <summary>Defines the shared contract for retained visual effects.</summary>
public abstract class Effect : Animatable
{
    /// <summary>Initializes the shared frozen input marker.</summary>
    static Effect()
    {
        ImplicitInput = new ImplicitInputBrush();
        ImplicitInput.Freeze();
    }

    /// <summary>Initializes a new instance of the <see cref="Effect"/> class.</summary>
    protected Effect()
    {
    }

    /// <summary>Gets the brush marking the visual's context as an effect input.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2332", Justification = "WPF requires this private setter in the reflection contract.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "WPF's ImplicitInput property has a private setter, which is observable through reflection.")]
    public static Brush ImplicitInput { get; private set; }

    /// <summary>Gets the effect's mapping in unit coordinates.</summary>
    protected internal virtual GeneralTransform EffectMapping => Transform.Identity;

    /// <summary>Copies the effect's base values.</summary>
    /// <returns>The mutable independent effect.</returns>
    public new Effect Clone() => (Effect)base.Clone();

    /// <summary>Copies the effect's current values.</summary>
    /// <returns>The mutable independent effect.</returns>
    public new Effect CloneCurrentValue() => (Effect)base.CloneCurrentValue();

    /// <summary>Computes the output bounds of the supplied content.</summary>
    /// <param name="contentBounds">The content before applying this effect.</param>
    /// <returns>The effect's output bounds.</returns>
    internal abstract Rect GetRenderBounds(Rect contentBounds);
}
