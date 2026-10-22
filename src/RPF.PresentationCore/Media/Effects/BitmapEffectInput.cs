// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Media.Imaging;

namespace System.Windows.Media.Effects;

/// <summary>Describes input and application bounds for a legacy bitmap effect.</summary>
public sealed class BitmapEffectInput : Animatable
{
    /// <summary>Identifies the input bitmap property.</summary>
    public static readonly DependencyProperty InputProperty = DependencyProperty.Register(
        nameof(Input),
        typeof(BitmapSource),
        typeof(BitmapEffectInput),
        new(ContextInputSource));

    /// <summary>Identifies the coordinate units property.</summary>
    public static readonly DependencyProperty AreaToApplyEffectUnitsProperty = DependencyProperty.Register(
        nameof(AreaToApplyEffectUnits),
        typeof(BrushMappingMode),
        typeof(BitmapEffectInput),
        new(BrushMappingMode.RelativeToBoundingBox),
        static value => value is BrushMappingMode.Absolute or BrushMappingMode.RelativeToBoundingBox);

    /// <summary>Identifies the effect rectangle property.</summary>
    public static readonly DependencyProperty AreaToApplyEffectProperty = DependencyProperty.Register(
        nameof(AreaToApplyEffect),
        typeof(Rect),
        typeof(BitmapEffectInput),
        new(Rect.Empty));

    /// <summary>Initializes a new instance of the <see cref="BitmapEffectInput"/> class.</summary>
    public BitmapEffectInput()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BitmapEffectInput"/> class.</summary>
    /// <param name="input">The input bitmap.</param>
    public BitmapEffectInput(BitmapSource input) => Input = input;

    /// <summary>Gets the shared frozen marker for context-derived input.</summary>
    public static BitmapSource ContextInputSource => ContextHolder.Source;

    /// <summary>Gets or sets the bitmap input.</summary>
    public BitmapSource? Input
    {
        get => (BitmapSource?)GetValue(InputProperty);
        set => SetValue(InputProperty, value);
    }

    /// <summary>Gets or sets the coordinate units.</summary>
    public BrushMappingMode AreaToApplyEffectUnits
    {
        get => (BrushMappingMode)GetValue(AreaToApplyEffectUnitsProperty)!;
        set => SetValue(AreaToApplyEffectUnitsProperty, value);
    }

    /// <summary>Gets or sets the application rectangle.</summary>
    public Rect AreaToApplyEffect
    {
        get => (Rect)GetValue(AreaToApplyEffectProperty)!;
        set => SetValue(AreaToApplyEffectProperty, value);
    }

    /// <summary>Reports whether the input differs from the context marker.</summary>
    /// <returns>Whether the input should be serialized.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeInput() => !ReferenceEquals(Input, ContextInputSource);

    /// <summary>Copies base values.</summary>
    /// <returns>The mutable copy.</returns>
    public new BitmapEffectInput Clone() => (BitmapEffectInput)base.Clone();

    /// <summary>Copies current values.</summary>
    /// <returns>The mutable copy.</returns>
    public new BitmapEffectInput CloneCurrentValue() => (BitmapEffectInput)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new BitmapEffectInput();

    /// <summary>Initializes the marker independently of dependency property registration.</summary>
    private static class ContextHolder
    {
        /// <summary>The immutable context marker.</summary>
        internal static readonly BitmapSource Source = CreateContextSource();

        /// <summary>Builds an immutable, empty marker without a native bitmap allocation.</summary>
        /// <returns>The context marker.</returns>
        private static ContextBitmapSource CreateContextSource()
        {
            ContextBitmapSource source = new();
            source.Freeze();
            return source;
        }
    }

    /// <summary>Represents a context input without claiming to hold decoded pixels.</summary>
    private sealed class ContextBitmapSource : BitmapSource
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ContextBitmapSource();
    }
}
