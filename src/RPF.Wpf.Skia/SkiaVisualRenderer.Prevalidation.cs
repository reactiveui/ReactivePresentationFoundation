// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Wpf.Skia;

/// <summary>Brings the visual targets of brushes inside retained drawings up to date before any sibling is painted.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>The visuals whose graph the current prevalidation is walking; one thread walks one graph at a time.</summary>
    [ThreadStatic]
    private static HashSet<Visual>? _validatingVisuals;

    /// <summary>Validates the visual target of a vector brush: records its content as painting does and checks every drawing, brush and child it reaches.</summary>
    /// <param name="visual">The target of a visual brush or bitmap cache brush.</param>
    /// <param name="active">The drawing path of the validation in progress.</param>
    private static void ValidateBrushVisualGraph(Visual visual, HashSet<Drawing> active)
    {
        visual.VerifyAccess();
        var path = _validatingVisuals ??= [with(comparer: ReferenceEqualityComparer.Instance)];
        if (!path.Add(visual))
        {
            throw new InvalidOperationException("A visual contains a recursive rendering graph.");
        }

        try
        {
            if (path.Count > MaximumVisualDepth)
            {
                throw new NotSupportedException("Visual rendering graphs cannot exceed 128 nested visuals.");
            }

            ValidateVisualContent(visual, active);
            foreach (var child in visual.DrawingChildren)
            {
                if (!IsUnpaintedVisual(child))
                {
                    ValidateBrushVisualGraph(child, active);
                }
            }
        }
        finally
        {
            _ = path.Remove(visual);
        }
    }

    /// <summary>Records the content of one visual and validates the drawings and brushes its commands use.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="active">The drawing path of the validation in progress.</param>
    private static void ValidateVisualContent(Visual visual, HashSet<Drawing> active)
    {
        if (visual.GetType() == typeof(ContainerVisual))
        {
            return;
        }

        using var recorder = new DrawingRecorder();
        visual.RenderDrawing(recorder);
        recorder.Close();
        var commands = recorder.Commands;
        for (var index = 0; index < commands.Count; index++)
        {
            ValidateCommandResources(commands[index], active);
        }
    }

    /// <summary>Validates the resources of one recorded command.</summary>
    /// <param name="command">The command.</param>
    /// <param name="active">The drawing path of the validation in progress.</param>
    private static void ValidateCommandResources(DrawCommand command, HashSet<Drawing> active)
    {
        if (command is DrawingResourceDrawCommand resource)
        {
            ValidateDrawingGraph(resource.Drawing, active);
        }
        else if (command is GeometryDrawCommand geometry)
        {
            ValidateMaskBrush(geometry.Brush, active);
            ValidateMaskBrush(geometry.Pen?.Brush, active);
        }
        else if (command is RectangleDrawCommand rectangle)
        {
            ValidateMaskBrush(rectangle.Brush, active);
            ValidateMaskBrush(rectangle.Pen?.Brush, active);
        }
        else if (command is OpacityMaskDrawCommand mask)
        {
            ValidateMaskBrush(mask.OpacityMask, active);
        }
        else if (command is VisualDrawCommand embedded && !IsUnpaintedVisual(embedded.Visual))
        {
            ValidateBrushVisualGraph(embedded.Visual, active);
        }
    }
}
