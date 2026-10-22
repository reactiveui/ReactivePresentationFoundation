// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace System.Windows;

/// <summary>Describes the position and pen used to decorate text.</summary>
[Localizability(LocalizationCategory.None)]
public sealed class TextDecoration : Animatable
{
    /// <summary>Identifies the Location dependency property.</summary>
    public static readonly DependencyProperty LocationProperty = DependencyProperty.Register(
        nameof(Location),
        typeof(TextDecorationLocation),
        typeof(TextDecoration),
        new(TextDecorationLocation.Underline),
        static value => value is TextDecorationLocation location && location is >= TextDecorationLocation.Underline and <= TextDecorationLocation.Baseline);

    /// <summary>Identifies the Pen dependency property.</summary>
    public static readonly DependencyProperty PenProperty = DependencyProperty.Register(
        nameof(Pen),
        typeof(Pen),
        typeof(TextDecoration),
        new((object?)null));

    /// <summary>Identifies the PenOffset dependency property.</summary>
    public static readonly DependencyProperty PenOffsetProperty = DependencyProperty.Register(
        nameof(PenOffset),
        typeof(double),
        typeof(TextDecoration),
        new(0.0));

    /// <summary>Identifies the PenOffsetUnit dependency property.</summary>
    public static readonly DependencyProperty PenOffsetUnitProperty = DependencyProperty.Register(
        nameof(PenOffsetUnit),
        typeof(TextDecorationUnit),
        typeof(TextDecoration),
        new(TextDecorationUnit.FontRecommended),
        IsValidUnit);

    /// <summary>Identifies the PenThicknessUnit dependency property.</summary>
    public static readonly DependencyProperty PenThicknessUnitProperty = DependencyProperty.Register(
        nameof(PenThicknessUnit),
        typeof(TextDecorationUnit),
        typeof(TextDecoration),
        new(TextDecorationUnit.FontRecommended),
        IsValidUnit);

    /// <summary>Initializes a new instance of the <see cref="TextDecoration"/> class.</summary>
    public TextDecoration()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextDecoration"/> class with drawing resources.</summary>
    /// <param name="location">The line location.</param>
    /// <param name="pen">The optional drawing pen.</param>
    /// <param name="penOffset">The offset from the line location.</param>
    /// <param name="penOffsetUnit">The offset unit.</param>
    /// <param name="penThicknessUnit">The pen thickness unit.</param>
    public TextDecoration(TextDecorationLocation location, Pen? pen, double penOffset, TextDecorationUnit penOffsetUnit, TextDecorationUnit penThicknessUnit)
    {
        Location = location;
        Pen = pen;
        PenOffset = penOffset;
        PenOffsetUnit = penOffsetUnit;
        PenThicknessUnit = penThicknessUnit;
    }

    /// <summary>Gets or sets the line location.</summary>
    public TextDecorationLocation Location
    {
        get => (TextDecorationLocation)GetValue(LocationProperty)!;
        set => SetValue(LocationProperty, value);
    }

    /// <summary>Gets or sets the optional drawing pen.</summary>
    public Pen? Pen
    {
        get => (Pen?)GetValue(PenProperty);
        set => SetValue(PenProperty, value);
    }

    /// <summary>Gets or sets the offset from the line location.</summary>
    public double PenOffset
    {
        get => (double)GetValue(PenOffsetProperty)!;
        set => SetValue(PenOffsetProperty, value);
    }

    /// <summary>Gets or sets the unit used by the offset.</summary>
    public TextDecorationUnit PenOffsetUnit
    {
        get => (TextDecorationUnit)GetValue(PenOffsetUnitProperty)!;
        set => SetValue(PenOffsetUnitProperty, value);
    }

    /// <summary>Gets or sets the unit used by the pen thickness.</summary>
    public TextDecorationUnit PenThicknessUnit
    {
        get => (TextDecorationUnit)GetValue(PenThicknessUnitProperty)!;
        set => SetValue(PenThicknessUnitProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new TextDecoration Clone() => (TextDecoration)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new TextDecoration CloneCurrentValue() => (TextDecoration)base.CloneCurrentValue();

    /// <summary>Compares public property values using the canonical pen equality semantics.</summary>
    /// <param name="textDecoration">The decoration to compare.</param>
    /// <returns>Whether the public property values match.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Correctness", "SST1473", Justification = "WPF decoration value equality uses exact double equality, including NaN inequality.")]
    internal bool ValueEquals(TextDecoration? textDecoration) => textDecoration is not null
        && (ReferenceEquals(this, textDecoration)
            || (Location == textDecoration.Location
                && PenOffset == textDecoration.PenOffset
                && PenOffsetUnit == textDecoration.PenOffsetUnit
                && PenThicknessUnit == textDecoration.PenThicknessUnit
                && (Pen is null ? textDecoration.Pen is null : Pen.Equals(textDecoration.Pen))));

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new TextDecoration();

    /// <summary>Validates an offset or pen thickness unit.</summary>
    /// <param name="value">The proposed dependency property value.</param>
    /// <returns>Whether the unit is supported.</returns>
    private static bool IsValidUnit(object value) => value is TextDecorationUnit unit && unit is >= TextDecorationUnit.FontRecommended and <= TextDecorationUnit.Pixel;
}
