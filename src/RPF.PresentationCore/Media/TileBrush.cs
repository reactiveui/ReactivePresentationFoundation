// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Defines the alignment, mapping, stretching, and repetition of brush content.</summary>
public abstract class TileBrush : Brush
{
    /// <summary>Identifies the ViewportUnits dependency property.</summary>
    public static readonly DependencyProperty ViewportUnitsProperty = DependencyProperty.Register(
        nameof(ViewportUnits),
        typeof(BrushMappingMode),
        typeof(TileBrush),
        new(BrushMappingMode.RelativeToBoundingBox),
        IsValidMappingMode);

    /// <summary>Identifies the ViewboxUnits dependency property.</summary>
    public static readonly DependencyProperty ViewboxUnitsProperty = DependencyProperty.Register(
        nameof(ViewboxUnits),
        typeof(BrushMappingMode),
        typeof(TileBrush),
        new(BrushMappingMode.RelativeToBoundingBox),
        IsValidMappingMode);

    /// <summary>Identifies the Viewport dependency property.</summary>
    public static readonly DependencyProperty ViewportProperty = DependencyProperty.Register(
        nameof(Viewport),
        typeof(Rect),
        typeof(TileBrush),
        new(new Rect(0, 0, 1, 1)));

    /// <summary>Identifies the Viewbox dependency property.</summary>
    public static readonly DependencyProperty ViewboxProperty = DependencyProperty.Register(
        nameof(Viewbox),
        typeof(Rect),
        typeof(TileBrush),
        new(new Rect(0, 0, 1, 1)));

    /// <summary>Identifies the Stretch dependency property.</summary>
    public static readonly DependencyProperty StretchProperty = DependencyProperty.Register(
        nameof(Stretch),
        typeof(Stretch),
        typeof(TileBrush),
        new(Stretch.Fill),
        IsValidStretch);

    /// <summary>Identifies the TileMode dependency property.</summary>
    public static readonly DependencyProperty TileModeProperty = DependencyProperty.Register(
        nameof(TileMode),
        typeof(TileMode),
        typeof(TileBrush),
        new(TileMode.None),
        IsValidTileMode);

    /// <summary>Identifies the AlignmentX dependency property.</summary>
    public static readonly DependencyProperty AlignmentXProperty = DependencyProperty.Register(
        nameof(AlignmentX),
        typeof(AlignmentX),
        typeof(TileBrush),
        new(AlignmentX.Center),
        IsValidAlignmentX);

    /// <summary>Identifies the AlignmentY dependency property.</summary>
    public static readonly DependencyProperty AlignmentYProperty = DependencyProperty.Register(
        nameof(AlignmentY),
        typeof(AlignmentY),
        typeof(TileBrush),
        new(AlignmentY.Center),
        IsValidAlignmentY);

    /// <summary>Initializes a new instance of the <see cref="TileBrush"/> class.</summary>
    protected TileBrush()
    {
    }

    /// <summary>Gets or sets the ViewportUnits used to map brush content into tiles.</summary>
    public BrushMappingMode ViewportUnits
    {
        get => (BrushMappingMode)GetValue(ViewportUnitsProperty)!;
        set => SetValue(ViewportUnitsProperty, value);
    }

    /// <summary>Gets or sets the ViewboxUnits used to map brush content into tiles.</summary>
    public BrushMappingMode ViewboxUnits
    {
        get => (BrushMappingMode)GetValue(ViewboxUnitsProperty)!;
        set => SetValue(ViewboxUnitsProperty, value);
    }

    /// <summary>Gets or sets the Viewport used to map brush content into tiles.</summary>
    public Rect Viewport
    {
        get => (Rect)GetValue(ViewportProperty)!;
        set => SetValue(ViewportProperty, value);
    }

    /// <summary>Gets or sets the Viewbox used to map brush content into tiles.</summary>
    public Rect Viewbox
    {
        get => (Rect)GetValue(ViewboxProperty)!;
        set => SetValue(ViewboxProperty, value);
    }

    /// <summary>Gets or sets the Stretch used to map brush content into tiles.</summary>
    public Stretch Stretch
    {
        get => (Stretch)GetValue(StretchProperty)!;
        set => SetValue(StretchProperty, value);
    }

    /// <summary>Gets or sets the TileMode used to map brush content into tiles.</summary>
    public TileMode TileMode
    {
        get => (TileMode)GetValue(TileModeProperty)!;
        set => SetValue(TileModeProperty, value);
    }

    /// <summary>Gets or sets the AlignmentX used to map brush content into tiles.</summary>
    public AlignmentX AlignmentX
    {
        get => (AlignmentX)GetValue(AlignmentXProperty)!;
        set => SetValue(AlignmentXProperty, value);
    }

    /// <summary>Gets or sets the AlignmentY used to map brush content into tiles.</summary>
    public AlignmentY AlignmentY
    {
        get => (AlignmentY)GetValue(AlignmentYProperty)!;
        set => SetValue(AlignmentYProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new TileBrush Clone() => (TileBrush)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new TileBrush CloneCurrentValue() => (TileBrush)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override string ConvertToString(string? format, IFormatProvider? provider) => GetType().FullName!;

    /// <summary>Obtains the current bounds of the brush content.</summary>
    /// <param name="contentBounds">The output bounds of the content.</param>
    protected abstract void GetContentBounds(out Rect contentBounds);

    /// <summary>Validates the defined BrushMappingMode values.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is defined.</returns>
    private static bool IsValidMappingMode(object? value) => value is BrushMappingMode.Absolute or BrushMappingMode.RelativeToBoundingBox;

    /// <summary>Validates the defined Stretch values.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is defined.</returns>
    private static bool IsValidStretch(object? value) => value is Stretch.None or Stretch.Fill or Stretch.Uniform or Stretch.UniformToFill;

    /// <summary>Validates the defined TileMode values.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is defined.</returns>
    private static bool IsValidTileMode(object? value) => value is TileMode.None or TileMode.Tile or TileMode.FlipX or TileMode.FlipY or TileMode.FlipXY;

    /// <summary>Validates the defined AlignmentX values.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is defined.</returns>
    private static bool IsValidAlignmentX(object? value) => value is AlignmentX.Left or AlignmentX.Center or AlignmentX.Right;

    /// <summary>Validates the defined AlignmentY values.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is defined.</returns>
    private static bool IsValidAlignmentY(object? value) => value is AlignmentY.Top or AlignmentY.Center or AlignmentY.Bottom;
}
