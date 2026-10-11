// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Wpf.Skia;

/// <summary>Reuses the drawing recorders, guideline plans and solid paints of a renderer from frame to frame.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>The number of idle recorders and plans kept; a visual records while its ancestors still hold theirs, so this bounds the reused nesting depth.</summary>
    private const int SpareCapacity = 32;

    /// <summary>The most commands a recorder may hold and still be kept, so that one large drawing does not keep its storage for every later visual.</summary>
    private const int MaximumSpareRecorderCommands = 4096;

    /// <summary>Tells whether a recorder belongs to the current thread.</summary>
    private static readonly Func<DrawingRecorder, bool> IsOwnRecorder = static recorder => recorder.CheckAccess();

    /// <summary>The internal marker of dynamic guideline pairs, found on the first guideline set that sets it, so later sets read it without enumerating their values.</summary>
    private static DependencyProperty? _isDynamicGuidelinesProperty;

    /// <summary>The idle recorders.</summary>
    private readonly SkiaSpareSlots<DrawingRecorder> _spareRecorders = new(SpareCapacity);

    /// <summary>The idle guideline plans.</summary>
    private readonly SkiaSpareSlots<SkiaGuidelinePlan> _sparePlans = new(SpareCapacity);

    /// <summary>The paints that solid fills and strokes of this renderer reuse.</summary>
    private readonly SkiaPaintPool _paints = new();

    /// <summary>Gets the paint pool of the renderer drawing on the current thread, or null outside a render.</summary>
    internal static SkiaPaintPool? ActivePaints => _activeRenderer?._paints;

    /// <summary>Records a visual's content into a reused recorder and replays it with the remaining children.</summary>
    /// <param name="visual">The source visual.</param>
    /// <param name="canvas">The target canvas.</param>
    private void RenderRecordedVisual(Visual visual, SKCanvas canvas)
    {
        var drawing = RentRecorder();
        try
        {
            visual.RenderDrawing(drawing);
            drawing.Close();
            RenderRecordedContent(visual, canvas, drawing.Commands);
        }
        finally
        {
            ReturnRecorder(drawing);
        }
    }

    /// <summary>Takes an idle recorder of the current thread, or creates one.</summary>
    /// <returns>An open, empty recorder.</returns>
    /// <remarks>A recorder belongs to the thread that created it, so the recorders of another thread stay where they are.</remarks>
    private DrawingRecorder RentRecorder() => _spareRecorders.Take(IsOwnRecorder) ?? new();

    /// <summary>Empties a recorder and keeps it for the next visual, unless it grew large or every slot is taken.</summary>
    /// <param name="recorder">The recorder from <see cref="RentRecorder"/>.</param>
    private void ReturnRecorder(DrawingRecorder recorder)
    {
        if (recorder.Commands.Count > MaximumSpareRecorderCommands)
        {
            return;
        }

        // Emptying the recorder also releases the brushes and visuals its commands refer to.
        recorder.Reset();
        _ = _spareRecorders.Keep(recorder);
    }

    /// <summary>Renders a visual's body once per cell of its snapping guidelines, with a reused plan.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="canvas">The canvas with offset and transform applied.</param>
    /// <param name="xs">The vertical guidelines.</param>
    /// <param name="ys">The horizontal guidelines.</param>
    /// <param name="prepared">The already recorded drawing, when present.</param>
    private void RenderSnappedBody(Visual visual, SKCanvas canvas, DoubleCollection? xs, DoubleCollection? ys, IReadOnlyList<DrawCommand>? prepared)
    {
        var plan = _sparePlans.Take() ?? new();
        try
        {
            if (!plan.TryBuild(canvas.TotalMatrix, xs, ys, false))
            {
                RenderVisualBody(visual, canvas, prepared);
                return;
            }

            for (var cell = 0; cell < plan.Count; cell++)
            {
                var saved = canvas.Save();
                try
                {
                    plan.Enter(canvas, cell);
                    RenderVisualBody(visual, canvas, prepared);
                }
                finally
                {
                    canvas.RestoreToCount(saved);
                }
            }
        }
        finally
        {
            _ = _sparePlans.Keep(plan);
        }
    }
}
