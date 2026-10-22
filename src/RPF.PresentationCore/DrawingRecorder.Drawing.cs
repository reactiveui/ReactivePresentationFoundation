// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Records retained drawing resources.</summary>
public partial class DrawingRecorder
{
    /// <summary>Draws the current content of a retained drawing resource.</summary>
    /// <param name="drawing">The drawing, or null for no content.</param>
#nullable disable annotations
    public override void DrawDrawing(Drawing drawing)
#nullable restore annotations
    {
        VerifyApiNonstructuralChange();
        if (drawing is null)
        {
            return;
        }

        drawing.VerifyAccess();
        _commands.Add(new DrawingResourceDrawCommand(drawing));
    }
}
