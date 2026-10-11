// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Validates resource traversal before recursive bounds evaluation.</summary>
internal static class DrawingResourceGraph
{
    /// <summary>The maximum supported active drawing path length.</summary>
    private const int MaximumDepth = 128;

    /// <summary>Checks access, cycles and depth while permitting shared resources.</summary>
    /// <param name="drawing">The root resource.</param>
    internal static void Validate(Drawing drawing) => Visit(drawing, [with(comparer: ReferenceEqualityComparer.Instance)]);

    /// <summary>Checks vector mask resources before recursive bounds evaluation.</summary>
    /// <param name="brush">The mask brush.</param>
    /// <param name="active">The active drawing path.</param>
    private static void VisitMask(Brush? brush, HashSet<Drawing> active)
    {
        brush?.VerifyAccess();
        var drawing = brush switch
        {
            DrawingBrush vector => vector.Drawing,
            ImageBrush { ImageSource: DrawingImage image } => image.Drawing,
            _ => null,
        };
        if (drawing is null)
        {
            return;
        }

        Visit(drawing, active);
    }

    /// <summary>Visits a bounded active resource path.</summary>
    /// <param name="drawing">The current resource.</param>
    /// <param name="active">The active path.</param>
    private static void Visit(Drawing drawing, HashSet<Drawing> active)
    {
        drawing.VerifyAccess();
        if (active.Count >= MaximumDepth)
        {
            throw new NotSupportedException("Drawing resource graphs cannot exceed 128 nested drawings.");
        }

        if (!active.Add(drawing))
        {
            throw new InvalidOperationException("A drawing contains a recursive resource graph.");
        }

        try
        {
            if (drawing is DrawingGroup group)
            {
                VisitMask(group.OpacityMask, active);
            }

            if (drawing is DrawingGroup { Children: { } children })
            {
                foreach (var child in children)
                {
                    Visit(child, active);
                }
            }
            else if (drawing is ImageDrawing { ImageSource: DrawingImage { Drawing: { } nested } })
            {
                Visit(nested, active);
            }
            else if (drawing is GlyphRunDrawing glyph)
            {
                VisitMask(glyph.ForegroundBrush, active);
            }
            else if (drawing is GeometryDrawing geometry)
            {
                VisitMask(geometry.Brush, active);
                VisitMask(geometry.Pen?.Brush, active);
            }
        }
        finally
        {
            _ = active.Remove(drawing);
        }
    }
}
