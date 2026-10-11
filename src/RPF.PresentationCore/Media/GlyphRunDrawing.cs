// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Describes a glyph run painted with a foreground brush.</summary>
/// <remarks>The Skia backend paints the subset supported by <see cref="GlyphRun.BuildGeometry"/> as normalized outlines rather than hinted text.</remarks>
public sealed class GlyphRunDrawing : Drawing
{
    /// <summary>Identifies the GlyphRun dependency property.</summary>
    public static readonly DependencyProperty GlyphRunProperty = DependencyProperty.Register(nameof(GlyphRun), typeof(GlyphRun), typeof(GlyphRunDrawing), new((object?)null));

    /// <summary>Identifies the ForegroundBrush dependency property.</summary>
    public static readonly DependencyProperty ForegroundBrushProperty = DependencyProperty.Register(nameof(ForegroundBrush), typeof(Brush), typeof(GlyphRunDrawing), new((object?)null));

    /// <summary>Initializes a new instance of the <see cref="GlyphRunDrawing"/> class.</summary>
    public GlyphRunDrawing()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GlyphRunDrawing"/> class with drawing content.</summary>
    /// <param name="foregroundBrush">The optional foreground brush.</param>
    /// <param name="glyphRun">The optional glyph run.</param>
    public GlyphRunDrawing(Brush? foregroundBrush, GlyphRun? glyphRun)
    {
        GlyphRun = glyphRun;
        ForegroundBrush = foregroundBrush;
    }

    /// <summary>Gets or sets the glyph run.</summary>
    public GlyphRun? GlyphRun
    {
        get => (GlyphRun?)GetValue(GlyphRunProperty);
        set => SetValue(GlyphRunProperty, value);
    }

    /// <summary>Gets or sets the foreground brush.</summary>
    public Brush? ForegroundBrush
    {
        get => (Brush?)GetValue(ForegroundBrushProperty);
        set => SetValue(ForegroundBrushProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent drawing copy.</returns>
    public new GlyphRunDrawing Clone() => (GlyphRunDrawing)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent drawing copy.</returns>
    public new GlyphRunDrawing CloneCurrentValue() => (GlyphRunDrawing)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override Rect GetBoundsCore()
    {
        if (GlyphRun is not { } run || ForegroundBrush is null)
        {
            return Rect.Empty;
        }

        var bounds = run.ComputeInkBoundingBox();
        if (!bounds.IsEmpty)
        {
            var origin = run.BaselineOrigin;
            bounds.Offset(origin.X, origin.Y);
        }

        return bounds;
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new GlyphRunDrawing();
}
