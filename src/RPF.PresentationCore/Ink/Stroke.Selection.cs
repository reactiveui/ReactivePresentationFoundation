// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Ink/Stroke2.cs.
using System.Windows.Media;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>The hollow drawing of a selected stroke.</summary>
public partial class Stroke
{
    /// <summary>The width of the line that the outline of a hollow stroke is drawn with.</summary>
    private const double HollowLineSize = 1;

    /// <summary>The opacity at which a highlighter stroke is drawn.</summary>
    private const double HighlighterOpacity = 0.5;

    /// <summary>Whether the stroke is drawn as a hollow outline during the current draw.</summary>
    private bool _drawAsHollow;

    /// <summary>Whether the stroke is selected, which an ink canvas draws as a hollow outline.</summary>
    private bool _isSelected;

    /// <summary>Gets or sets a value indicating whether the stroke is selected; a selected stroke is drawn as a hollow outline by an ink presenter.</summary>
    internal bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (value == _isSelected)
            {
                return;
            }

            _isSelected = value;
            OnInvalidated(EventArgs.Empty);
        }
    }

    /// <summary>Draws the stroke, as a hollow outline when asked to.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="drawingAttributes">The drawing attributes to draw with.</param>
    /// <param name="drawAsHollow">Whether to draw the outline of the stroke only.</param>
    internal void DrawInternal(DrawingContext drawingContext, DrawingAttributes drawingAttributes, bool drawAsHollow)
    {
        if (drawingAttributes.IsHighlighter && ReferenceEquals(drawingAttributes, DrawingAttributes))
        {
            DrawHighlighter(drawingContext, drawAsHollow);
            return;
        }

        if (!drawAsHollow)
        {
            DrawCore(drawingContext, drawingAttributes);
            return;
        }

        try
        {
            _drawAsHollow = true;
            DrawCore(drawingContext, drawingAttributes);
        }
        finally
        {
            _drawAsHollow = false;
        }
    }

    /// <summary>Computes the transforms of the outer and the inner pass of a hollow stroke.</summary>
    /// <param name="originalDa">The drawing attributes of the stroke.</param>
    /// <param name="innerTransform">The transform of the stylus tip of the white inner pass.</param>
    /// <param name="outerTransform">The transform of the stylus tip of the coloured outer pass.</param>
    private static void CalcHollowTransforms(DrawingAttributes originalDa, out Matrix innerTransform, out Matrix outerTransform)
    {
        innerTransform = Matrix.Identity;
        outerTransform = Matrix.Identity;
        var w = originalDa.StylusTipTransform.Transform(new Point(originalDa.Width, 0));
        var h = originalDa.StylusTipTransform.Transform(new Point(0, originalDa.Height));
        var newWidth = Math.Sqrt((w.X * w.X) + (w.Y * w.Y));
        var newHeight = Math.Sqrt((h.X * h.X) + (h.Y * h.Y));
        var innerScaleX = newWidth > HollowLineSize ? (newWidth - HollowLineSize) / newWidth : 1;
        var innerScaleY = newHeight > HollowLineSize ? (newHeight - HollowLineSize) / newHeight : 1;
        innerTransform.Scale(innerScaleX, innerScaleY);
        innerTransform *= originalDa.StylusTipTransform;
        outerTransform.Scale((newWidth + HollowLineSize) / newWidth, (newHeight + HollowLineSize) / newHeight);
        outerTransform *= originalDa.StylusTipTransform;
    }

    /// <summary>Draws a highlighter stroke at the opacity of a highlighter with the colour made opaque, as an outline when asked to.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="drawAsHollow">Whether to draw the outline of the stroke only.</param>
    private void DrawHighlighter(DrawingContext drawingContext, bool drawAsHollow)
    {
        var attributes = DrawingAttributes;
        if (attributes.Color.A != byte.MaxValue)
        {
            attributes = attributes.Clone();
            var color = attributes.Color;
            color.A = byte.MaxValue;
            attributes.Color = color;
        }

        drawingContext.PushOpacity(HighlighterOpacity);
        try
        {
            if (drawAsHollow)
            {
                _drawAsHollow = true;
            }

            DrawCore(drawingContext, attributes);
        }
        finally
        {
            _drawAsHollow = false;
            drawingContext.Pop();
        }
    }

    /// <summary>Draws the stroke as an outline: a pass in the colour of the stroke, one unit larger, and a white pass, one unit smaller, over it.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="drawingAttributes">The drawing attributes to draw with.</param>
    private void DrawHollow(DrawingContext drawingContext, DrawingAttributes drawingAttributes)
    {
        var selected = drawingAttributes.Clone();
        selected.Height = Math.Max(selected.Height, DrawingAttributes.DefaultHeight);
        selected.Width = Math.Max(selected.Width, DrawingAttributes.DefaultWidth);
        CalcHollowTransforms(selected, out var innerTransform, out var outerTransform);
        selected.StylusTipTransform = outerTransform;
        drawingContext.DrawGeometry(new SolidColorBrush(drawingAttributes.Color), null, GetGeometry(selected));
        selected.StylusTipTransform = innerTransform;
        drawingContext.DrawGeometry(Brushes.White, null, GetGeometry(selected));
    }
}
