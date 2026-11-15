// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Reports a fixed natural size and records every measure constraint and arrange size it receives.</summary>
/// <param name="naturalSize">The natural content size the element reports from its measure override.</param>
internal sealed class GridRecordingElement(Size naturalSize) : FrameworkElement
{
    /// <summary>Gets the constraints received by <see cref="MeasureOverride"/>, in call order.</summary>
    public List<Size> Measures { get; } = [];

    /// <summary>Gets the sizes received by <see cref="ArrangeOverride"/>, in call order.</summary>
    public List<Size> Arranges { get; } = [];

    /// <summary>Gets the most recent arrange size.</summary>
    public Size LastArrange => Arranges[^1];

    /// <summary>Records the constraint and reports the natural size.</summary>
    /// <param name="availableSize">The constraint.</param>
    /// <returns>The natural size.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        Measures.Add(availableSize);
        return naturalSize;
    }

    /// <summary>Records the arrange size.</summary>
    /// <param name="finalSize">The final size.</param>
    /// <returns>The size the element used.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        Arranges.Add(finalSize);
        return finalSize;
    }
}
