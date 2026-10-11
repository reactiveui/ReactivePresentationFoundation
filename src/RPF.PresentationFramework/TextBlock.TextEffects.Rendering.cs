// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using InlineTextEffect = System.Windows.Controls.TextEffectRenderSupport.TextEffectSnapshot;

namespace System.Windows.Controls;

/// <summary>Encloses glyph painting in ordered effects while preserving the drawing stack.</summary>
public partial class TextBlock
{
    /// <summary>Pushes each effect's transform and clip in the active drawing coordinates.</summary>
    /// <param name="drawingContext">The drawing target.</param>
    /// <param name="text">The shaped fragment with its resolved foreground.</param>
    /// <param name="effects">The captured active effects in collection order.</param>
    /// <param name="origin">The existing fragment origin.</param>
    /// <param name="revision">The captured source revision.</param>
    /// <param name="generation">The captured layout invocation.</param>
    /// <returns>Whether this snapshot still controls glyph publication.</returns>
    private bool DrawInlineEffectText(DrawingContext drawingContext, FormattedText text, InlineTextEffect[] effects, Point origin, ulong revision, ulong generation) =>
        TextEffectRenderSupport.DrawText(drawingContext, text, effects, origin, () => revision == _inlineLayoutRevision && generation == _inlineLayoutGeneration);
}
