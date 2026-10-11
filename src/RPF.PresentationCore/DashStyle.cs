// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Describes the pattern of dashes and gaps used to stroke a geometry.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed class DashStyle : Animatable
{
    /// <summary>Identifies the offset dependency property.</summary>
    public static readonly DependencyProperty OffsetProperty = DependencyProperty.Register(nameof(Offset), typeof(double), typeof(DashStyle), new(0.0));

    /// <summary>Identifies the dashes dependency property.</summary>
    public static readonly DependencyProperty DashesProperty = DependencyProperty.Register(
        nameof(Dashes),
        typeof(DoubleCollection),
        typeof(DashStyle),
        PropertyMetadata.CreateFreezableDefault(CreateFrozenEmptyDashes()));

    /// <summary>Initializes a new instance of the <see cref="DashStyle"/> class.</summary>
    public DashStyle()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DashStyle"/> class with a pattern and offset.</summary>
    /// <param name="dashes">The alternating lengths of dashes and gaps. A null value describes a solid line.</param>
    /// <param name="offset">The distance into the pattern where the stroke begins.</param>
    public DashStyle(IEnumerable<double>? dashes, double offset)
    {
        Offset = offset;
        if (dashes is null)
        {
            return;
        }

        Dashes = new(dashes);
    }

    /// <summary>Gets or sets how far into the dash sequence the stroke begins.</summary>
    public double Offset
    {
        get => (double)GetValue(OffsetProperty)!;
        set => SetValue(OffsetProperty, value);
    }

    /// <summary>Gets or sets the alternating dash and gap lengths.</summary>
    public DoubleCollection Dashes
    {
        get => (DoubleCollection)GetValue(DashesProperty)!;
        set => SetValue(DashesProperty, value);
    }

    /// <summary>Creates a mutable deep copy of this dash style.</summary>
    /// <returns>The mutable copy.</returns>
    public new DashStyle Clone() => (DashStyle)base.Clone();

    /// <summary>Creates a mutable deep copy of the current effective values of this dash style.</summary>
    /// <returns>The mutable current-value copy.</returns>
    public new DashStyle CloneCurrentValue() => (DashStyle)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DashStyle();

    /// <summary>Creates the immutable prototype for per-instance default collections.</summary>
    /// <returns>The frozen collection.</returns>
    private static DoubleCollection CreateFrozenEmptyDashes()
    {
        var dashes = new DoubleCollection();
        dashes.Freeze();
        return dashes;
    }
}
