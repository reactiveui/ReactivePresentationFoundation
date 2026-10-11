// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wpf.Skia.Tests;

/// <summary>Provides controlled public-root reentrancy without changing source visual ownership.</summary>
/// <param name="draw">The draw.</param>
internal sealed class ViewportBorrowRoot(Action<DrawingContext> draw) : UIElement
{
    /// <inheritdoc/>
    public override void RenderDrawing(DrawingContext context) => draw(context);
}
