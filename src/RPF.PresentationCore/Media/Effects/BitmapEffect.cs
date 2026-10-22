// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Legacy operation behavior follows .NET WPF, licensed under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

namespace System.Windows.Media.Effects;

/// <summary>Provides the obsolete bitmap effect extension contract.</summary>
public abstract class BitmapEffect : Animatable
{
    /// <summary>Initializes a new instance of the <see cref="BitmapEffect"/> class.</summary>
    protected BitmapEffect()
    {
    }

    /// <summary>Copies base values.</summary>
    /// <returns>The mutable copy.</returns>
    public new BitmapEffect Clone() => (BitmapEffect)base.Clone();

    /// <summary>Copies current values.</summary>
    /// <returns>The mutable copy.</returns>
    public new BitmapEffect CloneCurrentValue() => (BitmapEffect)base.CloneCurrentValue();

    /// <summary>Copies the supplied bitmap, matching the retired WPF effect pipeline.</summary>
    /// <param name="input">The explicit bitmap input.</param>
    /// <returns>An independent bitmap.</returns>
    [SuppressMessage("Design", "SST2310", Justification = "The obsolete extension member is required by the canonical WPF API.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
    public BitmapSource GetOutput(BitmapEffectInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var source = input.Input ?? throw new ArgumentException("The effect has no input bitmap.", nameof(input));
        if (ReferenceEquals(source, BitmapEffectInput.ContextInputSource))
        {
            throw new InvalidOperationException("A context-derived input requires a rendering context.");
        }

        return (BitmapSource)source.Clone();
    }

    /// <summary>Retains WPF's retired no-op unmanaged property operation.</summary>
    /// <param name="effect">The unmanaged handle.</param>
    /// <param name="propertyName">The property name.</param>
    /// <param name="value">The property value.</param>
    [SuppressMessage("Design", "SST2310", Justification = "The obsolete extension member is required by the canonical WPF API.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
    protected static void SetValue(SafeHandle effect, string propertyName, object value)
    {
    }

    /// <summary>Retains WPF's retired unmanaged factory.</summary>
    /// <returns>Null, matching the retired implementation.</returns>
    [SuppressMessage("Design", "SST2310", Justification = "The obsolete extension member is required by the canonical WPF API.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
    protected static SafeHandle CreateBitmapEffectOuter() => null!;

    /// <summary>Retains WPF's retired no-op initialization operation.</summary>
    /// <param name="outerObject">The outer handle.</param>
    /// <param name="innerObject">The inner handle.</param>
    [SuppressMessage("Design", "SST2310", Justification = "The obsolete extension member is required by the canonical WPF API.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
    protected static void InitializeBitmapEffect(SafeHandle outerObject, SafeHandle innerObject)
    {
    }

    /// <summary>Retains the obsolete unmanaged property extension point.</summary>
    /// <param name="unmanagedEffect">The unmanaged effect.</param>
    [SuppressMessage("Design", "SST2310", Justification = "The obsolete extension member is required by the canonical WPF API.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
    protected abstract void UpdateUnmanagedPropertyState(SafeHandle unmanagedEffect);

    /// <summary>Retains the obsolete unmanaged creation extension point.</summary>
    /// <returns>The unmanaged effect handle.</returns>
    [SuppressMessage("Design", "SST2310", Justification = "The obsolete extension member is required by the canonical WPF API.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
    protected abstract SafeHandle CreateUnmanagedEffect();
}
