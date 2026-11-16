// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Wpf.Skia;

/// <summary>Composites alpha mask scopes without changing command playback or source ownership.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>Multiplies one completed child layer by the brush alpha in scope coordinates.</summary>
    /// <param name="canvas">The child layer canvas.</param>
    /// <param name="mask">The live alpha brush.</param>
    /// <param name="bounds">The enclosed geometric bounds before enclosing state.</param>
    private static void ApplyOpacityMask(SKCanvas canvas, Brush mask, Rect bounds)
    {
        using var paint = SkiaBrushPaintFactory.Create(mask, bounds);
        paint.BlendMode = SKBlendMode.DstIn;
        canvas.DrawPaint(paint);
    }

    /// <summary>Measures group children before the group's own transform and clip.</summary>
    /// <param name="children">The retained children.</param>
    /// <returns>The untransformed child bounds.</returns>
    private static Rect GetMaskContentBounds(DrawingCollection children)
    {
        var bounds = Rect.Empty;
        foreach (var child in children)
        {
            bounds.Union(child.Bounds);
        }

        return bounds;
    }

    /// <summary>Locates the paired pop across every supported state scope.</summary>
    /// <param name="commands">The retained commands.</param>
    /// <param name="start">The first enclosed command.</param>
    /// <param name="end">The exclusive range end.</param>
    /// <returns>The matching pop index.</returns>
    private static int FindMaskPop(IReadOnlyList<DrawCommand> commands, int start, int end)
    {
        var depth = 1;
        for (var index = start; index < end; index++)
        {
            var command = commands[index];
            if (command is PopDrawCommand)
            {
                depth--;
                if (depth == 0)
                {
                    return index;
                }
            }

            if (command is ClipDrawCommand or TransformDrawCommand or OpacityDrawCommand or EffectDrawCommand or OpacityMaskDrawCommand)
            {
                depth++;
            }
        }

        throw new InvalidOperationException("The opacity mask scope has no matching pop.");
    }

    /// <summary>Replays live command ranges, preserving native and extension command dispatch.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="commands">The complete retained command list.</param>
    /// <param name="start">The range start.</param>
    /// <param name="end">The exclusive range end.</param>
    /// <param name="maskDepth">The active mask nesting depth.</param>
    private void RenderCommands(SKCanvas canvas, IReadOnlyList<DrawCommand> commands, int start, int end, int maskDepth = 0)
    {
        if (maskDepth > MaximumDrawingDepth)
        {
            throw new NotSupportedException("Drawing commands cannot exceed 128 nested opacity masks.");
        }

        for (var index = start; index < end; index++)
        {
            if (commands[index] is OpacityMaskDrawCommand { OpacityMask: { } mask })
            {
                var pop = FindMaskPop(commands, index + 1, end);
                RenderMaskedCommands(canvas, commands, index + 1, pop, mask, maskDepth);
                index = pop;
            }
            else if (commands[index] is TransformDrawCommand { Guidelines: { } guidelines } && HasGuidelines(guidelines))
            {
                var pop = FindMaskPop(commands, index + 1, end);
                RenderGuidedCommands(canvas, commands, index + 1, pop, guidelines, maskDepth);
                index = pop;
            }
            else
            {
                RenderCommand(canvas, commands[index]);
            }
        }
    }

    /// <summary>Composites children before alpha multiplication and restores layers on failure.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="commands">The complete retained command list.</param>
    /// <param name="start">The first enclosed command.</param>
    /// <param name="end">The matching pop index.</param>
    /// <param name="mask">The retained mask brush.</param>
    /// <param name="maskDepth">The active mask nesting depth.</param>
    private void RenderMaskedCommands(SKCanvas canvas, IReadOnlyList<DrawCommand> commands, int start, int end, Brush mask, int maskDepth)
    {
        var bounds = DrawingCommandBounds.Measure(commands, start, end - start);
        var saved = canvas.Save();
        try
        {
            _ = canvas.SaveLayer();
            RenderCommands(canvas, commands, start, end, maskDepth + 1);
            ApplyOpacityMask(canvas, mask, bounds);
        }
        finally
        {
            canvas.RestoreToCount(saved);
        }
    }
}
