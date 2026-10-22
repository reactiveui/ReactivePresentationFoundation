// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Records retained drawing resources.</summary>
public partial class DrawingContext
{
    /// <summary>Draws the current content of a retained drawing resource.</summary>
    /// <param name="drawing">The drawing, or null for no content.</param>
#nullable disable annotations
    public void DrawDrawing(Drawing drawing)
#nullable restore annotations
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
        if (drawing is null)
        {
            return;
        }

        drawing.VerifyAccess();
        _commands.Add(new RPF.Presentation.DrawingResourceDrawCommand(drawing));
    }
}
