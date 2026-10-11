// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>Copies the floaters and figures that are anchored in the paragraphs of a document.</content>
public partial class FlowDocument
{
    /// <summary>The properties of floaters and figures that a copy keeps, besides those of every block.</summary>
    private static readonly DependencyProperty[] AnchoredProperties =
    [
        AnchoredBlock.MarginProperty,
        AnchoredBlock.PaddingProperty,
        AnchoredBlock.BorderThicknessProperty,
        AnchoredBlock.BorderBrushProperty,
        AnchoredBlock.LineHeightProperty,
        AnchoredBlock.LineStackingStrategyProperty,
        AnchoredBlock.TextAlignmentProperty,
        Floater.WidthProperty,
        Floater.HorizontalAlignmentProperty,
        Figure.WidthProperty,
        Figure.HeightProperty,
        Figure.HorizontalAnchorProperty,
        Figure.VerticalAnchorProperty,
        Figure.HorizontalOffsetProperty,
        Figure.VerticalOffsetProperty,
        Figure.WrapDirectionProperty,
        Figure.CanDelayPlacementProperty,
    ];

    /// <summary>Copies a floater with its blocks.</summary>
    /// <param name="floater">The floater.</param>
    /// <param name="cloneEmbedded">The optional embedded-object snapshot strategy.</param>
    /// <returns>The copy.</returns>
    private static Floater CloneFloater(Floater floater, Func<InlineUIContainer, InlineUIContainer>? cloneEmbedded)
    {
        var copy = new Floater();
        CloneAnchoredContent(floater, copy, cloneEmbedded);
        return copy;
    }

    /// <summary>Copies a figure with its blocks.</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="cloneEmbedded">The optional embedded-object snapshot strategy.</param>
    /// <returns>The copy.</returns>
    private static Figure CloneFigure(Figure figure, Func<InlineUIContainer, InlineUIContainer>? cloneEmbedded)
    {
        var copy = new Figure();
        CloneAnchoredContent(figure, copy, cloneEmbedded);
        return copy;
    }

    /// <summary>Copies the properties and the blocks of a floater or figure.</summary>
    /// <param name="source">The original.</param>
    /// <param name="target">The copy.</param>
    /// <param name="cloneEmbedded">The optional embedded-object snapshot strategy.</param>
    private static void CloneAnchoredContent(AnchoredBlock source, AnchoredBlock target, Func<InlineUIContainer, InlineUIContainer>? cloneEmbedded)
    {
        CopyLocalValues(source, target, AnchoredProperties);
        foreach (var block in source.Blocks)
        {
            target.Blocks.Add(CloneBlock(block, cloneEmbedded));
        }
    }
}
