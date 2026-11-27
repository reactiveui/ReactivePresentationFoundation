// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/PtsHost/FigureParagraph.cs.
namespace System.Windows.Documents;

/// <summary>Finds the figures of a paginated document that do not fit what is left of their column and move to the next one (Figure.CanDelayPlacement).</summary>
internal static class FlowFigurePlacement
{
    /// <summary>The tolerance for coordinates that were computed from shares.</summary>
    private const double Tolerance = 0.01;

    /// <summary>Computes the positions of the figures that move to the next column after one pass of the layout.</summary>
    /// <param name="figures">The figures with the place the layout gave them.</param>
    /// <param name="slabs">The columns the document was cut into.</param>
    /// <param name="page">The page the columns sit on.</param>
    /// <returns>The positions, or null when no figure moves.</returns>
    internal static FlowFigureHints? ComputeHints(List<FlowFigureInfo> figures, List<FlowSlab> slabs, in FlowPageContext page)
    {
        FlowFigureHints? hints = null;
        foreach (var figure in figures)
        {
            var band = FindBand(slabs, figure.AnchorTop);
            if (band < 0 || !figure.CanDelay || figure.Height > page.ContentHeight + Tolerance || figure.AnchorTop + figure.Height <= slabs[band].Top + page.ContentHeight + Tolerance)
            {
                continue;
            }

            hints ??= new();
            hints.Set(figure.AnchorOffset, band + 1 < slabs.Count ? slabs[band + 1].Top : Math.Min(slabs[band].Bottom, slabs[band].Top + page.ContentHeight));
        }

        return hints;
    }

    /// <summary>Finds the column that holds the line of an anchor.</summary>
    /// <param name="slabs">The columns.</param>
    /// <param name="y">The top of the line of the anchor.</param>
    /// <returns>The index of the column, or minus one when no column holds the line.</returns>
    private static int FindBand(List<FlowSlab> slabs, double y)
    {
        for (var index = 0; index < slabs.Count; index++)
        {
            if (y >= slabs[index].Top - Tolerance && y < slabs[index].Bottom - Tolerance)
            {
                return index;
            }
        }

        return -1;
    }
}
