// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks aligned visual islands with explicit and automatic child baselines.</summary>
public sealed partial class TextBlockBaselineAlignmentTests
{
    /// <summary>The measured inline child's width.</summary>
    private const double ChildWidth = 18;

    /// <summary>The measured inline child's height.</summary>
    private const double ChildHeight = 24;

    /// <summary>The explicit child baseline measured from its top.</summary>
    private const double ChildBaseline = 6;

    /// <summary>Uses the same canonical alignment equations for embedded objects and glyph runs.</summary>
    /// <remarks>
    /// The text anchor has ascent 9/descent 3. An explicit child baseline gives ascent 6/descent 18;
    /// NaN uses the child's full 24-DIP height as its baseline. Only Baseline objects participate in
    /// the initial text anchors. Top objects extend the bottom anchor to 15 before offsets are applied.
    /// </remarks>
    /// <param name="alignment">The object's alignment.</param>
    /// <param name="childBaseline">The attached child baseline, including NaN for automatic.</param>
    /// <param name="expectedTextY">The text anchor's final top.</param>
    /// <param name="expectedChildY">The visual island's final top.</param>
    /// <param name="expectedHeight">The final line height.</param>
    /// <param name="expectedBaseline">The final line ascent.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BaselineAlignment.Baseline, ChildBaseline, 0.0, 3.0, 27.0, 9.0)]
    [Arguments(BaselineAlignment.Top, ChildBaseline, 0.0, 0.0, 24.0, 9.0)]
    [Arguments(BaselineAlignment.Bottom, ChildBaseline, 12.0, 0.0, 24.0, 21.0)]
    [Arguments(BaselineAlignment.Center, ChildBaseline, 6.0, 0.0, 24.0, 15.0)]
    [Arguments(BaselineAlignment.Subscript, ChildBaseline, 0.0, 4.5, 28.5, 9.0)]
    [Arguments(BaselineAlignment.Superscript, ChildBaseline, 3.0, 0.0, 24.0, 12.0)]
    [Arguments(BaselineAlignment.TextTop, ChildBaseline, 0.0, 0.0, 24.0, 9.0)]
    [Arguments(BaselineAlignment.TextBottom, ChildBaseline, 12.0, 0.0, 24.0, 21.0)]
    [Arguments(BaselineAlignment.Baseline, double.NaN, 15.0, 0.0, 27.0, 24.0)]
    [Arguments(BaselineAlignment.Top, double.NaN, 0.0, 0.0, 24.0, 9.0)]
    [Arguments(BaselineAlignment.Bottom, double.NaN, 12.0, 0.0, 24.0, 21.0)]
    [Arguments(BaselineAlignment.Center, double.NaN, 6.0, 0.0, 24.0, 15.0)]
    [Arguments(BaselineAlignment.Subscript, double.NaN, 13.5, 0.0, 25.5, 22.5)]
    [Arguments(BaselineAlignment.Superscript, double.NaN, 21.0, 0.0, 33.0, 30.0)]
    [Arguments(BaselineAlignment.TextTop, double.NaN, 0.0, 0.0, 24.0, 9.0)]
    [Arguments(BaselineAlignment.TextBottom, double.NaN, 12.0, 0.0, 24.0, 21.0)]
    public async Task EmbeddedObjectsUseExplicitOrAutomaticBaseline(
        BaselineAlignment alignment,
        double childBaseline,
        double expectedTextY,
        double expectedChildY,
        double expectedHeight,
        double expectedBaseline)
    {
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        TextBlock.SetBaselineOffset(child, childBaseline);
        var target = new TextBlock(new Run("A")) { FontSize = FontSize };
        target.Inlines.Add(new InlineUIContainer(child) { BaselineAlignment = alignment });
        Layout(target);
        var commands = Draw(target);
        var island = (ContainerVisual)VisualTreeHelper.GetParent(child)!;

        await Assert.That(commands.Count).IsEqualTo(1);
        await Assert.That(commands[0].Origin).IsEqualTo(new(0, expectedTextY));
        await Assert.That(island.Offset).IsEqualTo(new(FontSize, expectedChildY));
        await Assert.That(child.RenderSize).IsEqualTo(new(ChildWidth, ChildHeight));
        await Assert.That(child.IsArrangeValid).IsTrue();
        await Assert.That(target.DesiredSize).IsEqualTo(new(FontSize + ChildWidth, expectedHeight));
        await Assert.That(target.BaselineOffset).IsEqualTo(expectedBaseline);
    }

    /// <summary>Refreshes aligned line metrics after changing the child's attached baseline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedBaselineChangeRefreshesAlignedGlyphsAndVisualIsland()
    {
        const double InitialHeight = 24;
        const double InitialTextY = 3;
        const double FinalHeight = 33;
        const double FinalTextY = 21;
        const double FinalBaseline = 30;
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        TextBlock.SetBaselineOffset(child, ChildBaseline);
        var target = new TextBlock(new Run("A")) { FontSize = FontSize };
        target.Inlines.Add(new InlineUIContainer(child) { BaselineAlignment = BaselineAlignment.Superscript });
        Layout(target);
        var island = (ContainerVisual)VisualTreeHelper.GetParent(child)!;
        await Assert.That(target.DesiredSize.Height).IsEqualTo(InitialHeight);
        await Assert.That(Draw(target)[0].Origin.Y).IsEqualTo(InitialTextY);

        TextBlock.SetBaselineOffset(child, double.NaN);
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);

        await Assert.That(target.DesiredSize.Height).IsEqualTo(FinalHeight);
        await Assert.That(target.BaselineOffset).IsEqualTo(FinalBaseline);
        await Assert.That(Draw(target)[0].Origin.Y).IsEqualTo(FinalTextY);
        await Assert.That(island.Offset.Y).IsEqualTo(0.0);
    }
}
