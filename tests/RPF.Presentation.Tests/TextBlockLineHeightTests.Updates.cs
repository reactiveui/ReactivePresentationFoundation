// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks live invalidation and reentrant line-stacking changes.</summary>
public sealed partial class TextBlockLineHeightTests
{
    /// <summary>Refreshes measured extents and retained drawing when either property changes or is cleared.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LocalHeightAndStrategyChangesInvalidateCachedLayout()
    {
        var target = new TextBlock { Text = "A\nB", FontSize = FontSize, LineHeight = SmallAdvance };
        Layout(target);
        await Assert.That(target.IsMeasureValid).IsTrue();
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(FontSize);
        target.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(SmallAdvance);
        await Assert.That(target.DesiredSize.Height).IsEqualTo(SmallAdvance * TwoLines);
        target.LineHeight = LargeAdvance;
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(LargeAdvance);
        await Assert.That(target.DesiredSize.Height).IsEqualTo(LargeAdvance * TwoLines);
        target.ClearValue(TextBlock.LineHeightProperty);
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(FontSize);
        await Assert.That(target.BaselineOffset).IsEqualTo(FontSize + FontBaseline);
        target.LineHeight = SmallAdvance;
        Layout(target);
        target.ClearValue(TextBlock.LineStackingStrategyProperty);
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(FontSize);
    }

    /// <summary>Ancestor writes and local overrides recalculate the actual text owner's line stack.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InheritedChangesAndClearedOverridesRefreshLineStacking()
    {
        var target = new TextBlock(new Run("A\nB")) { FontSize = FontSize };
        var parent = new Border { Child = target };
        Block.SetLineHeight(parent, LargeAdvance);
        Block.SetLineStackingStrategy(parent, LineStackingStrategy.BlockLineHeight);
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(LargeAdvance);
        TextBlock.SetLineHeight(parent, SmallAdvance);
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(SmallAdvance);
        target.LineHeight = double.NaN;
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(FontSize);
        Block.SetLineHeight(parent, LargeAdvance);
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(FontSize);
        target.ClearValue(TextBlock.LineHeightProperty);
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(LargeAdvance);
        Block.SetLineHeight(parent, SmallAdvance);
        TextBlock.SetLineStackingStrategy(parent, LineStackingStrategy.MaxHeight);
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(FontSize);
        parent.ClearValue(Block.LineHeightProperty);
        parent.ClearValue(Block.LineStackingStrategyProperty);
        Layout(target);
        await Assert.That(target.DesiredSize.Height).IsEqualTo(FontSize * TwoLines);
    }

    /// <summary>A text measurement callback can replace either local or inherited line-stack values.</summary>
    /// <param name="inherited">Whether the callback writes to the logical ancestor.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReentrantTextMeasurementPublishesOnlyCurrentStacking(bool inherited)
    {
        var target = new TextBlock(new Run("A\nB")) { FontSize = FontSize };
        var parent = new Border { Child = target };
        DependencyObject source = inherited ? parent : target;
        Block.SetLineHeight(source, SmallAdvance);
        _backend.Callback = () =>
        {
            Block.SetLineHeight(source, LargeAdvance);
            Block.SetLineStackingStrategy(source, LineStackingStrategy.BlockLineHeight);
        };
        Layout(target);

        await Assert.That(target.LineHeight).IsEqualTo(LargeAdvance);
        await Assert.That(target.LineStackingStrategy).IsEqualTo(LineStackingStrategy.BlockLineHeight);
        await Assert.That(target.DesiredSize.Height).IsEqualTo(LargeAdvance * TwoLines);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(LargeAdvance);
        await Assert.That(target.BaselineOffset).IsEqualTo(LargeAdvance + FontBaseline);
    }

    /// <summary>A nested measure after changing line height cannot publish the outer stale stack.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReentrantNestedMeasureCannotRestoreTheOldLineHeight()
    {
        var target = new TextBlock { Text = "A\nB", FontSize = FontSize, LineHeight = SmallAdvance };
        _backend.Callback = () =>
        {
            target.LineHeight = LargeAdvance;
            target.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            target.Measure(new(Extent, Extent));
        };
        Layout(target);

        await Assert.That(target.DesiredSize.Height).IsEqualTo(LargeAdvance * TwoLines);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(LargeAdvance);
        await Assert.That(target.BaselineOffset).IsEqualTo(LargeAdvance + FontBaseline);
    }

    /// <summary>A measuring inline child can change stack properties before layout publishes its snapshot.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReentrantInlineChildMeasurementRefreshesLineAdvance()
    {
        var child = new StackChangingChild();
        var target = new TextBlock(new Run("A"))
        {
            FontSize = FontSize,
            LineHeight = SmallAdvance,
        };
        target.Inlines.Add(new InlineUIContainer(child));
        target.Inlines.Add(new LineBreak());
        target.Inlines.Add(new Run("B"));
        child.Callback = () =>
        {
            target.LineHeight = LargeAdvance;
            target.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        };
        Layout(target);

        await Assert.That(target.DesiredSize.Height).IsEqualTo(LargeAdvance * TwoLines);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(LargeAdvance);
        await Assert.That(child.RenderSize).IsEqualTo(new(FontSize, FontSize));
        await Assert.That(child.IsArrangeValid).IsTrue();
    }

    /// <summary>An explicit baseline readout overrides automatic stacking until its local value is cleared.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExplicitBaselineReadoutSurvivesLineStackChanges()
    {
        const double ExplicitBaseline = 4;
        var target = new TextBlock
        {
            Text = "A\nB",
            FontSize = FontSize,
            BaselineOffset = ExplicitBaseline,
            LineHeight = LargeAdvance,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
        };
        Layout(target);
        await Assert.That(target.BaselineOffset).IsEqualTo(ExplicitBaseline);
        await Assert.That(target.ShouldSerializeBaselineOffset()).IsTrue();
        target.LineHeight = SmallAdvance;
        Layout(target);
        await Assert.That(target.BaselineOffset).IsEqualTo(ExplicitBaseline);
        target.ClearValue(TextBlock.BaselineOffsetProperty);
        await Assert.That(target.BaselineOffset).IsEqualTo(SmallAdvance + FontBaseline);
        await Assert.That(target.ShouldSerializeBaselineOffset()).IsFalse();
    }

    /// <summary>Exposes a one-shot callback at the embedded object's measurement boundary.</summary>
    private sealed class StackChangingChild : FrameworkElement
    {
        /// <summary>Gets or sets the callback consumed by the next measurement.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            return new(FontSize, FontSize);
        }
    }
}
