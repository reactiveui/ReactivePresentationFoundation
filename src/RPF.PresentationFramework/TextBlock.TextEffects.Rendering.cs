// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Encloses glyph painting in ordered effects while preserving the drawing stack.</summary>
public partial class TextBlock
{
    /// <summary>Counts retained scopes even when an override throws after committing a push.</summary>
    /// <param name="drawingContext">The recording target.</param>
    /// <param name="transform">The transform to push, if any.</param>
    /// <param name="clip">The clip to push when no transform is supplied.</param>
    /// <param name="pushes">The caller's count of retained scopes.</param>
    private static void PushInlineEffectResource(DrawingContext drawingContext, Transform? transform, Geometry? clip, ref int pushes)
    {
        var firstCommand = drawingContext.Commands.Count;
        try
        {
            if (transform is not null)
            {
                drawingContext.PushTransform(transform);
            }
            else
            {
                drawingContext.PushClip(clip!);
            }
        }
        finally
        {
            for (var index = firstCommand; index < drawingContext.Commands.Count; index++)
            {
                if (IsInlineEffectPush(drawingContext.Commands[index], transform, clip))
                {
                    pushes++;
                    break;
                }
            }
        }
    }

    /// <summary>Identifies the retained transition belonging to the requested captured resource.</summary>
    /// <param name="command">The recorded command.</param>
    /// <param name="transform">The requested transform.</param>
    /// <param name="clip">The requested clip.</param>
    /// <returns>Whether this is the effect's committed push.</returns>
    private static bool IsInlineEffectPush(DrawCommand command, Transform? transform, Geometry? clip) => transform is not null
        ? command is RPF.Presentation.TransformDrawCommand retainedTransform && ReferenceEquals(retainedTransform.Transform, transform)
        : command is ClipDrawCommand retainedClip && ReferenceEquals(retainedClip.Geometry, clip);

    /// <summary>Pushes each effect's transform and clip in the active drawing coordinates.</summary>
    /// <param name="drawingContext">The drawing target.</param>
    /// <param name="text">The shaped fragment with its resolved foreground.</param>
    /// <param name="effects">The captured active effects in collection order.</param>
    /// <param name="origin">The existing fragment origin.</param>
    /// <param name="revision">The captured source revision.</param>
    /// <param name="generation">The captured layout invocation.</param>
    /// <returns>Whether this snapshot still controls glyph publication.</returns>
    private bool DrawInlineEffectText(DrawingContext drawingContext, FormattedText text, InlineTextEffect[] effects, Point origin, ulong revision, ulong generation)
    {
        var pushes = 0;
        try
        {
            foreach (var effect in effects)
            {
                if (!PushInlineTextEffect(drawingContext, effect, ref pushes, revision, generation))
                {
                    return false;
                }
            }

            if (revision != _inlineLayoutRevision || generation != _inlineLayoutGeneration)
            {
                return false;
            }

            drawingContext.DrawText(text, origin);
        }
        finally
        {
            for (var index = 0; index < pushes; index++)
            {
                drawingContext.Pop();
            }
        }

        return revision == _inlineLayoutRevision && generation == _inlineLayoutGeneration;
    }

    /// <summary>Pushes one effect while stopping after any superseding drawing callback.</summary>
    /// <param name="drawingContext">The drawing target.</param>
    /// <param name="effect">The captured effect.</param>
    /// <param name="pushes">The number of retained scopes owned by the caller.</param>
    /// <param name="revision">The captured source revision.</param>
    /// <param name="generation">The captured layout invocation.</param>
    /// <returns>Whether the caller may publish glyphs from this snapshot.</returns>
    private bool PushInlineTextEffect(DrawingContext drawingContext, InlineTextEffect effect, ref int pushes, ulong revision, ulong generation)
    {
        if (revision != _inlineLayoutRevision || generation != _inlineLayoutGeneration)
        {
            return false;
        }

        if (effect.Transform is { } transform)
        {
            PushInlineEffectResource(drawingContext, transform, null, ref pushes);
            if (revision != _inlineLayoutRevision || generation != _inlineLayoutGeneration)
            {
                return false;
            }
        }

        if (effect.Clip is { } clip)
        {
            PushInlineEffectResource(drawingContext, null, clip, ref pushes);
        }

        return revision == _inlineLayoutRevision && generation == _inlineLayoutGeneration;
    }
}
