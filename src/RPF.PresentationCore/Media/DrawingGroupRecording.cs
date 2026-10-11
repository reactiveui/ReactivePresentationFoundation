// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Converts supported retained commands into a drawing resource tree.</summary>
internal static class DrawingGroupRecording
{
    /// <summary>Builds a new tree before publishing any children to the owner.</summary>
    /// <param name="commands">The closed context's commands.</param>
    /// <returns>The independently owned child collection.</returns>
    internal static DrawingCollection Build(IReadOnlyList<DrawCommand> commands)
    {
        DrawingGroup root = new();
        Stack<DrawingGroup> scopes = new();
        scopes.Push(root);
        foreach (var command in commands)
        {
            if (CreateScope(command) is { } scope)
            {
                scopes.Peek().Children.Add(scope);
                scopes.Push(scope);
            }
            else if (command is PopDrawCommand)
            {
                if (scopes.Count == 1)
                {
                    throw new InvalidOperationException("The drawing context has no pushed state to restore.");
                }

                _ = scopes.Pop();
            }
            else
            {
                scopes.Peek().Children.Add(CreateDrawing(command));
            }
        }

        return root.Children;
    }

    /// <summary>Creates a group for a scope transition, or null for a leaf or pop.</summary>
    /// <param name="command">The retained command.</param>
    /// <returns>The new state group when this command pushes state.</returns>
    private static DrawingGroup? CreateScope(DrawCommand command)
    {
        if (command is ClipDrawCommand clip)
        {
            return new() { ClipGeometry = clip.Geometry ?? new RectangleGeometry(clip.Rect) };
        }

        if (command is RPF.Presentation.TransformDrawCommand transform)
        {
            return new() { Transform = transform.Transform, GuidelineSet = transform.Guidelines };
        }

        if (command is RPF.Presentation.OpacityMaskDrawCommand mask)
        {
            return new() { OpacityMask = mask.OpacityMask };
        }

        if (command is RPF.Presentation.EffectDrawCommand effect)
        {
            return new() { BitmapEffect = effect.Effect, BitmapEffectInput = effect.EffectInput };
        }

        if (command is not RPF.Presentation.OpacityDrawCommand opacity)
        {
            return null;
        }

        DrawingGroup scope = new() { Opacity = opacity.Opacity };
        if (opacity.OpacityClock is { } clock)
        {
            scope.ApplyAnimationClock(DrawingGroup.OpacityProperty, clock);
        }

        return scope;
    }

    /// <summary>Creates a retained resource for a supported leaf command.</summary>
    /// <param name="command">The recorded command.</param>
    /// <returns>The retained drawing.</returns>
    private static Drawing CreateDrawing(DrawCommand command) => command switch
    {
        RPF.Presentation.DrawingResourceDrawCommand resource => resource.Drawing,
        RectangleDrawCommand rectangle => new GeometryDrawing(rectangle.Brush, rectangle.Pen, new RectangleGeometry(rectangle.Rect, rectangle.RadiusX, rectangle.RadiusY)),
        GeometryDrawCommand { GlyphRun: { } run } glyphs => new GlyphRunDrawing(glyphs.Brush, run),
        GeometryDrawCommand geometry => CreateGeometryDrawing(geometry),
        ImageDrawCommand image => CreateImageDrawing(image),
        VideoDrawCommand video => CreateVideoDrawing(video),
        _ => throw new NotSupportedException("This drawing context command cannot yet be represented as a retained drawing resource."),
    };

    /// <summary>Copies value-based primitive geometry while preserving explicit resource identity.</summary>
    /// <param name="command">The retained geometry command.</param>
    /// <returns>The drawing resource.</returns>
    private static GeometryDrawing CreateGeometryDrawing(GeometryDrawCommand command)
    {
        if (!command.IsGeneratedPrimitive)
        {
            return new(command.Brush, command.Pen, command.Geometry);
        }

        var geometry = command.Geometry.Clone();
        if (command.PrimitiveClocks is { } clocks)
        {
            foreach (var (property, clock) in clocks)
            {
                if (clock is not null)
                {
                    geometry.ApplyAnimationClock(property, clock);
                }
            }
        }

        if (geometry.CanFreeze)
        {
            geometry.Freeze();
        }

        return new(command.Brush, command.Pen, geometry);
    }

    /// <summary>Creates an independent destination while retaining source and clock identities.</summary>
    /// <param name="command">The recorded image command.</param>
    /// <returns>The live image drawing.</returns>
    private static ImageDrawing CreateImageDrawing(ImageDrawCommand command)
    {
        ImageDrawing drawing = new(command.ImageSource, command.Rect);
        if (command.RectangleClock is { } clock)
        {
            drawing.ApplyAnimationClock(ImageDrawing.RectProperty, clock);
        }

        return drawing;
    }

    /// <summary>Retains video identity and any rectangle animation.</summary>
    /// <param name="command">The recorded video command.</param>
    /// <returns>The live video drawing.</returns>
    private static VideoDrawing CreateVideoDrawing(VideoDrawCommand command)
    {
        VideoDrawing drawing = new() { Player = command.Player, Rect = command.Rect };
        if (command.RectangleClock is { } clock)
        {
            drawing.ApplyAnimationClock(VideoDrawing.RectProperty, clock);
        }

        return drawing;
    }
}
