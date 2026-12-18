// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Records glyph runs and guideline scopes.</summary>
public partial class DrawingRecorder
{
    /// <inheritdoc/>
    public override void DrawGlyphRun(Brush? foregroundBrush, GlyphRun glyphRun)
    {
        VerifyApiNonstructuralChange();
        ArgumentNullException.ThrowIfNull(glyphRun);
        if (foregroundBrush is null)
        {
            return;
        }

        var geometry = glyphRun.GetDrawingGeometry();
        _commands.Add(new GeometryDrawCommand(foregroundBrush, null, geometry) { GlyphRun = glyphRun });
    }

    /// <inheritdoc/>
    public override void PushGuidelineSet(GuidelineSet guidelines)
    {
        VerifyApiNonstructuralChange();
        ArgumentNullException.ThrowIfNull(guidelines);

        // The scope is an identity transform that carries the guidelines for the renderer.
        RecordState(new TransformDrawCommand(null, guidelines));
    }
}
