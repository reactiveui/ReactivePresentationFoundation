// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

/// <summary>Stores horizontal and vertical guidelines for pixel alignment.</summary>
public sealed class GuidelineSet : Animatable
{
    /// <summary>Identifies the GuidelinesX dependency property.</summary>
    public static readonly DependencyProperty GuidelinesXProperty = DependencyProperty.Register(
        nameof(GuidelinesX),
        typeof(DoubleCollection),
        typeof(GuidelineSet),
        PropertyMetadata.CreateFreezableDefault(DefaultStorage.Guidelines));

    /// <summary>Identifies the GuidelinesY dependency property.</summary>
    public static readonly DependencyProperty GuidelinesYProperty = DependencyProperty.Register(
        nameof(GuidelinesY),
        typeof(DoubleCollection),
        typeof(GuidelineSet),
        PropertyMetadata.CreateFreezableDefault(DefaultStorage.Guidelines));

    /// <summary>Identifies the internal dynamic-pair marker.</summary>
    internal static readonly DependencyProperty IsDynamicProperty = DependencyProperty.Register(nameof(IsDynamic), typeof(bool), typeof(GuidelineSet), new(false));

    /// <summary>Initializes a new instance of the <see cref="GuidelineSet"/> class.</summary>
    public GuidelineSet()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GuidelineSet"/> class with guideline coordinates.</summary>
    /// <param name="guidelinesX">The vertical guideline coordinates, or null for an empty collection.</param>
    /// <param name="guidelinesY">The horizontal guideline coordinates, or null for an empty collection.</param>
    public GuidelineSet(double[]? guidelinesX, double[]? guidelinesY)
    {
        if (guidelinesX is not null)
        {
            GuidelinesX = new(guidelinesX);
        }

        if (guidelinesY is null)
        {
            return;
        }

        GuidelinesY = new(guidelinesY);
    }

    /// <summary>Initializes a new instance of the <see cref="GuidelineSet"/> class with dynamic guideline pairs.</summary>
    /// <param name="guidelinesX">The X coordinate pairs.</param>
    /// <param name="guidelinesY">The Y coordinate pairs.</param>
    /// <param name="isDynamic">Whether coordinates represent dynamic pairs.</param>
    internal GuidelineSet(double[]? guidelinesX, double[]? guidelinesY, bool isDynamic)
        : this(guidelinesX, guidelinesY) => IsDynamic = isDynamic;

    /// <summary>Gets or sets the X guideline coordinates.</summary>
    [SuppressMessage("Design", "SST2305", Justification = "WPF requires a replaceable GuidelinesX collection.")]
    public DoubleCollection GuidelinesX
    {
        get => (DoubleCollection)GetValue(GuidelinesXProperty)!;
        set => SetValue(GuidelinesXProperty, value);
    }

    /// <summary>Gets or sets the Y guideline coordinates.</summary>
    [SuppressMessage("Design", "SST2305", Justification = "WPF requires a replaceable GuidelinesY collection.")]
    public DoubleCollection GuidelinesY
    {
        get => (DoubleCollection)GetValue(GuidelinesYProperty)!;
        set => SetValue(GuidelinesYProperty, value);
    }

    /// <summary>Gets whether coordinates represent dynamic guideline pairs.</summary>
    internal bool IsDynamic { get => (bool)GetValue(IsDynamicProperty)!; private set => SetValue(IsDynamicProperty, value); }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new GuidelineSet Clone() => (GuidelineSet)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new GuidelineSet CloneCurrentValue() => (GuidelineSet)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new GuidelineSet();

    /// <summary>Stores the common frozen prototype before property registration.</summary>
    private static class DefaultStorage
    {
        /// <summary>The shared empty prototype.</summary>
        internal static readonly DoubleCollection Guidelines = CreateDefaultGuidelines();

        /// <summary>Creates the frozen prototype for per-owner guideline collections.</summary>
        /// <returns>The immutable empty collection.</returns>
        private static DoubleCollection CreateDefaultGuidelines()
        {
            var guidelines = new DoubleCollection();
            guidelines.Freeze();
            return guidelines;
        }
    }
}
