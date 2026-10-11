// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks current geometry, cluster attribution and layout callback fences.</summary>
public sealed partial class TextBlockContentHostParityTests
{
    /// <summary>Enumeration follows live document positions when content is inserted ahead of the cursor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedTraversalObservesInsertionsAheadOfItsLivePosition()
    {
        var first = new Run("A");
        var last = new Run("B");
        var inserted = new Run("C");
        var span = new Span(first);
        span.Inlines.Add(last);
        var target = new TextBlock(span);
        using var elements = ((IContentHost)target).HostedElements;
        await Assert.That(() => elements.Current).Throws<InvalidOperationException>();
        await Assert.That(elements.MoveNext()).IsTrue();
        await Assert.That(elements.Current).IsSameReferenceAs(span);
        await Assert.That(elements.MoveNext()).IsTrue();
        await Assert.That(elements.Current).IsSameReferenceAs(first);
        span.Inlines.InsertBefore(last, inserted);
        await Assert.That(elements.MoveNext()).IsTrue();
        await Assert.That(elements.Current).IsSameReferenceAs(inserted);
        await Assert.That(elements.MoveNext()).IsTrue();
        await Assert.That(elements.Current).IsSameReferenceAs(last);
        await Assert.That(elements.MoveNext()).IsFalse();
    }

    /// <summary>Wrapping returns ordered per-line bounds and respects inline font changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrappedFormattingProducesLineBoundsAndRemeasuresAfterFontChange()
    {
        const int GlyphsPerLine = 2;
        const int ExpectedLineCount = 2;
        const int FontScale = 2;
        const int EnlargedRunAdvance = 8;
        var run = new Run("ABCD");
        var target = new TextBlock(run) { FontSize = Em, TextWrapping = TextWrapping.Wrap };
        Layout(target, Em * GlyphsPerLine);
        IContentHost host = target;
        var bounds = host.GetRectangles(run);
        await Assert.That(bounds.Count).IsEqualTo(ExpectedLineCount);
        await Assert.That(bounds[0]).IsEqualTo(new(0, 0, Em * GlyphsPerLine, Em));
        await Assert.That(bounds[1]).IsEqualTo(new(0, Em, Em * GlyphsPerLine, Em));
        await Assert.That(host.InputHitTest(new(1, Em + 1))).IsSameReferenceAs(run);
        run.FontSize = Em * FontScale;
        await Assert.That(host.GetRectangles(run).Count).IsEqualTo(0);
        Layout(target);
        await AssertSingleBounds(host, run, new(0, 0, Em * EnlargedRunAdvance, Em * FontScale));
    }

    /// <summary>Visual clusters retain RTL leaf bounds and overlapping grapheme ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RtlAndSplitGraphemeRangesUseWholeVisualClusterBounds()
    {
        const int CombinedLength = 2;
        var first = new Run("\u05D0");
        var second = new Run("\u05D1");
        var span = new Span(first);
        span.Inlines.Add(second);
        var target = new TextBlock(span) { FontSize = Em };
        Layout(target);
        IContentHost host = target;
        await AssertSingleBounds(host, first, new(Em, 0, Em, Em));
        await AssertSingleBounds(host, second, new(0, 0, Em, Em));
        await AssertSingleBounds(host, span, new(0, 0, Em * CombinedLength, Em));
        await Assert.That(host.InputHitTest(new(1, 1))).IsSameReferenceAs(second);
        first.Text = "a";
        second.Text = "\u0301";
        Layout(target);
        var expected = new Rect(0, 0, Em * CombinedLength, Em);
        await AssertSingleBounds(host, first, expected);
        await AssertSingleBounds(host, second, expected);
        await AssertSingleBounds(host, span, expected);
    }

    /// <summary>Reentrant mutations during cluster shaping cannot return stale targets or bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueryShapingMutationDiscardsStaleResults()
    {
        var run = new Run("A");
        var target = new TextBlock(run) { FontSize = Em };
        Layout(target);
        IContentHost host = target;
        _measurer.Callback = () => run.Text = "changed";
        await Assert.That(host.GetRectangles(run).Count).IsEqualTo(0);
        Layout(target);
        _measurer.Callback = () => target.Inlines.Clear();
        await Assert.That(host.InputHitTest(new(1, 1))).IsSameReferenceAs(target);
        await Assert.That(run.Parent).IsNull();
    }

    /// <summary>Geometry is unavailable inside an embedded object's formatter callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddedLayoutCallbacksAndSizeNotificationRespectHostValidity()
    {
        var run = new Run("A");
        var child = new CallbackChild();
        var target = new TextBlock(run) { FontSize = Em };
        var container = new InlineUIContainer(child);
        target.Inlines.Add(container);
        IContentHost host = target;
        var invalidBounds = -1;
        IInputElement? hit = null;
        child.Callback = () =>
        {
            invalidBounds = host.GetRectangles(run).Count;
            hit = host.InputHitTest(new(1, 1));
        };
        Layout(target);
        await Assert.That(invalidBounds).IsEqualTo(0);
        await Assert.That(hit).IsSameReferenceAs(target);
        await AssertSingleBounds(host, container, new(Em, 0, Em, Em));
        await Assert.That(host.InputHitTest(new(Em + 1, 1))).IsSameReferenceAs(target);
        await Assert.That(host.InputHitTest(new(double.NaN, 1))).IsSameReferenceAs(target);
        await Assert.That(host.InputHitTest(new(1, double.NaN))).IsSameReferenceAs(target);
        host.OnChildDesiredSizeChanged(child);
        await Assert.That(target.IsMeasureValid).IsFalse();
        await Assert.That(host.GetRectangles(run).Count).IsEqualTo(0);
    }

    /// <summary>Runs a one-shot callback inside actual inline child measurement.</summary>
    private sealed class CallbackChild : FrameworkElement
    {
        /// <summary>Gets or sets the next measurement callback.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            return new(Em, Em);
        }
    }
}
