// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Provides scoped drawing transformations and composition.</summary>
public abstract partial class DrawingContext
{
    /// <summary>Pushes a retained transformation.</summary>
    /// <param name="transform">The transformation, or null for identity.</param>
    public abstract void PushTransform(Transform transform);

    /// <summary>Pushes an alpha mask over the enclosed drawing content.</summary>
    /// <param name="opacityMask">The retained mask brush, or null for identity.</param>
    public abstract void PushOpacityMask(Brush opacityMask);

    /// <summary>Pushes a composition opacity.</summary>
    /// <param name="opacity">The composition opacity.</param>
    public abstract void PushOpacity(double opacity);

    /// <summary>Pushes an optionally animated composition opacity.</summary>
    /// <param name="opacity">The base composition opacity.</param>
    /// <param name="opacityAnimations">The optional opacity clock.</param>
    public abstract void PushOpacity(double opacity, AnimationClock opacityAnimations);

    /// <summary>Pushes a set of guidelines that snap drawing to device pixels.</summary>
    /// <param name="guidelines">The guidelines.</param>
    public abstract void PushGuidelineSet(GuidelineSet guidelines);

    /// <summary>Draws a glyph run with a brush.</summary>
    /// <param name="foregroundBrush">The brush that fills the glyphs.</param>
    /// <param name="glyphRun">The glyph run to draw.</param>
    public abstract void DrawGlyphRun(Brush foregroundBrush, GlyphRun glyphRun);
}
