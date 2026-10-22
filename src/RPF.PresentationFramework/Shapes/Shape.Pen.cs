// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Shapes;

/// <summary>Maintains the cached stroke resource used by retained shape drawings.</summary>
public abstract partial class Shape
{
    /// <summary>The stroke resource, invalidated when a stroke property changes.</summary>
    private Pen? _pen;

    /// <summary>Creates metadata preserving an independent mutable default dash collection.</summary>
    /// <returns>The layout and render metadata.</returns>
    private static FrameworkPropertyMetadata CreateDashMetadata()
    {
        var prototype = new DoubleCollection();
        prototype.Freeze();
        var metadata = new FrameworkPropertyMetadata
        {
            AffectsMeasure = true,
            AffectsRender = true,
            PropertyChangedCallback = OnPenChanged,
        };
        metadata.SetDefaultFrom(PropertyMetadata.CreateFreezableDefault(prototype));
        return metadata;
    }

    /// <summary>Invalidates the cached pen after a stroke property or child changes.</summary>
    /// <param name="owner">The shape owning the property.</param>
    /// <param name="args">The effective property change.</param>
    private static void OnPenChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((Shape)owner)._pen = null;

    /// <summary>Validates the canonical line cap enumeration.</summary>
    /// <param name="value">The proposed cap.</param>
    /// <returns>Whether the value identifies a line cap.</returns>
    private static bool IsValidCap(object? value) => value is PenLineCap.Flat or PenLineCap.Square or PenLineCap.Round or PenLineCap.Triangle;

    /// <summary>Validates the canonical line join enumeration.</summary>
    /// <param name="value">The proposed join.</param>
    /// <returns>Whether the value identifies a line join.</returns>
    private static bool IsValidJoin(object? value) => value is PenLineJoin.Miter or PenLineJoin.Bevel or PenLineJoin.Round;

    /// <summary>Validates the canonical stretch enumeration.</summary>
    /// <param name="value">The proposed stretch mode.</param>
    /// <returns>Whether the value identifies a stretch mode.</returns>
    private static bool IsValidStretch(object? value) => value is Stretch.None or Stretch.Fill or Stretch.Uniform or Stretch.UniformToFill;

    /// <summary>Gets the current stroke, retaining its identity until its inputs change.</summary>
    /// <returns>The configured pen, or null for a stroke that contributes no ink.</returns>
    private Pen? GetPen()
    {
        if (Stroke is null || double.IsNaN(StrokeThickness) || StrokeThickness == 0)
        {
            return null;
        }

        if (_pen is not null)
        {
            return _pen;
        }

        var pen = new Pen(Stroke, Math.Abs(StrokeThickness))
        {
            StartLineCap = StrokeStartLineCap,
            EndLineCap = StrokeEndLineCap,
            DashCap = StrokeDashCap,
            LineJoin = StrokeLineJoin,
            MiterLimit = StrokeMiterLimit,
        };
        var dashes = StrokeDashArray;
        if (dashes is { Count: > 0 } || StrokeDashOffset != 0)
        {
            pen.DashStyle = new(dashes, StrokeDashOffset);
        }

        _pen = pen;
        return pen;
    }
}
