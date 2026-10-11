// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks inline logical ownership and the visual island used by text layout.</summary>
[NotInParallel]
public sealed class TextBlockInlineUiTests
{
    /// <summary>The text em size.</summary>
    private const double FontSize = 10;

    /// <summary>The first embedded element width.</summary>
    private const double ChildWidth = 18;

    /// <summary>The embedded element height.</summary>
    private const double ChildHeight = 14;

    /// <summary>The test viewport extent.</summary>
    private const double Extent = 200;

    /// <summary>The number of inline visual islands hosted by the text block.</summary>
    private const int HostedVisualIslandCount = 1;

    /// <summary>The number of visible formatted text commands around an embedded child.</summary>
    private const int SurroundingTextCommandCount = 2;

    /// <summary>The previous measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs a deterministic measurement service.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new InlineMeasurer();
    }

    /// <summary>Restores the measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The canonical insertion constructor adds the inline at the supplied document position.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorInsertsAtTheDocumentPosition()
    {
        var paragraph = new Paragraph(new Run("after"));
        var document = new FlowDocument(paragraph);
        var child = new Border();
        var container = new InlineUIContainer(child, paragraph.ContentStart);

        await Assert.That(ReferenceEquals(paragraph.Inlines.FirstInline, container)).IsTrue();
        await Assert.That(ReferenceEquals(container.Parent, paragraph)).IsTrue();
        await Assert.That(ReferenceEquals(child.Parent, container)).IsTrue();
        await Assert.That(document.Blocks.Count).IsEqualTo(1);
    }

    /// <summary>Measures embedded content between styled text and gives it a separate visual island.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InlineChildParticipatesInLayoutThroughItsLogicalContainerAndVisualIsland()
    {
        const double InheritedSize = 20;
        var context = new object();
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        var container = new InlineUIContainer(child);
        var span = new Span(container) { DataContext = context, FontSize = InheritedSize };
        var target = new TextBlock { FontSize = FontSize };
        target.Inlines.Add(new Run("A"));
        target.Inlines.Add(span);
        target.Inlines.Add(new Run("B"));
        Layout(target);
        await Assert.That(LogicalTreeHelper.GetParent(child)).IsEqualTo(container);
        var logicalChildren = LogicalTreeHelper.GetChildren(container);
        var logicalChildEnumerator = logicalChildren.GetEnumerator();
        await Assert.That(logicalChildEnumerator.MoveNext()).IsTrue();
        await Assert.That(logicalChildEnumerator.Current).IsEqualTo(child);
        await Assert.That(logicalChildEnumerator.MoveNext()).IsFalse();
        await Assert.That(child.DataContext).IsEqualTo(context);
        await Assert.That(child.GetValue(TextElement.FontSizeProperty)).IsEqualTo(InheritedSize);
        await Assert.That(target.IsAncestorOf(child)).IsTrue();
        await Assert.That(child.VisualParent).IsNotNull();
        await Assert.That(VisualTreeHelper.GetParent(child)).IsEqualTo(child.VisualParent);
        await Assert.That(child.VisualParent!.VisualParent).IsEqualTo(target);
        await Assert.That(VisualTreeHelper.GetChildrenCount(target)).IsEqualTo(HostedVisualIslandCount);
        var expectedChildSize = new Size(ChildWidth, ChildHeight);
        await Assert.That(child.DesiredSize).IsEqualTo(expectedChildSize);
        await Assert.That(child.RenderSize).IsEqualTo(expectedChildSize);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(FontSize + ChildWidth + FontSize);
        using var drawing = new DrawingRecorder();
        target.RenderDrawing(drawing);
        var commands = new List<FormattedTextDrawCommand>();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand formattedText)
            {
                commands.Add(formattedText);
            }
        }

        await Assert.That(ConcatenateText(commands)).IsEqualTo("AB");
        await Assert.That(commands.Count).IsEqualTo(SurroundingTextCommandCount);
        await Assert.That(commands[1].Origin.X).IsEqualTo(FontSize + ChildWidth);
    }

    /// <summary>Refreshes layout after late attachment, replacement and removal of embedded content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LateChildReplacementAndRemovalReleaseOldVisualsAndInvalidateLayout()
    {
        const double ReplacementWidth = 30;
        var container = new InlineUIContainer();
        var target = new TextBlock(container) { FontSize = FontSize };
        Layout(target);
        var first = new Border { Width = ChildWidth, Height = ChildHeight };
        container.Child = first;
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(ChildWidth);
        await Assert.That(target.IsAncestorOf(first)).IsTrue();
        Border replacement = new() { Width = ReplacementWidth, Height = ChildHeight };
        container.Child = replacement;
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(first.Parent).IsNull();
        await Assert.That(target.IsAncestorOf(first)).IsFalse();
        await Assert.That(replacement.Parent).IsEqualTo(container);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(ReplacementWidth);
        _ = target.Inlines.Remove(container);
        Layout(target);
        await Assert.That(target.IsAncestorOf(replacement)).IsFalse();
        await Assert.That(replacement.Parent).IsEqualTo(container);
        await Assert.That(VisualTreeHelper.GetChildrenCount(target)).IsEqualTo(0);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(0.0);
    }

    /// <summary>Queues a hosted child before its desired-size change invalidates the text block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddedChildSizeChangeUsesNativeQueueBeforeTextBlockRemeasure()
    {
        const double ReplacementWidth = 30;
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        var target = new TextBlock(new InlineUIContainer(child)) { FontSize = FontSize };
        Layout(target);
        child.Width = ReplacementWidth;
        await Assert.That(target.IsMeasureValid).IsTrue();
        await Assert.That(child.IsMeasureValid).IsFalse();
        await Assert.That(child.IsArrangeValid).IsTrue();
        target.UpdateLayout();
        await Assert.That(target.DesiredSize.Width).IsEqualTo(ReplacementWidth);
        await Assert.That(child.RenderSize.Width).IsEqualTo(ReplacementWidth);
    }

    /// <summary>Rejects a child already owned by another element without removing the incumbent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignOwnedChildCannotDisplaceTheCurrentInlineChild()
    {
        var first = new Border();
        var occupied = new Border();
        var container = new InlineUIContainer(first);
        var foreign = new Border { Child = occupied };
        await Assert.That(() => container.Child = occupied).Throws<InvalidOperationException>();
        await Assert.That(container.Child).IsEqualTo(first);
        await Assert.That(first.Parent).IsEqualTo(container);
        await Assert.That(occupied.Parent).IsEqualTo(foreign);
    }

    /// <summary>Allows a detach observer to replace the new child without restoring stale ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantDetachReplacementKeepsTheNewestChildAndVisualIsland()
    {
        var context = new object();
        var first = new Border { Width = ChildWidth, Height = ChildHeight };
        var middle = new Border { Width = ChildWidth, Height = ChildHeight };
        var winner = new Border { Width = ChildWidth, Height = ChildHeight };
        var container = new InlineUIContainer(first) { DataContext = context };
        var target = new TextBlock(container) { FontSize = FontSize };
        Layout(target);
        var callbacks = 0;
        first.DataContextChanged += (_, _) =>
        {
            if (first.Parent is not null)
            {
                return;
            }

            callbacks++;
            container.Child = winner;
        };
        container.Child = middle;
        Layout(target);
        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(container.Child).IsEqualTo(winner);
        await Assert.That(first.Parent).IsNull();
        await Assert.That(middle.Parent).IsNull();
        await Assert.That(winner.Parent).IsEqualTo(container);
        await Assert.That(target.IsAncestorOf(first)).IsFalse();
        await Assert.That(target.IsAncestorOf(middle)).IsFalse();
        await Assert.That(target.IsAncestorOf(winner)).IsTrue();
        await Assert.That(winner.DataContext).IsEqualTo(context);
    }

    /// <summary>Allows an island attachment callback to replace content without reviving the retired island.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantIslandAttachmentKeepsTheNewestChild()
    {
        var container = new InlineUIContainer();
        var winner = new Border { Width = ChildWidth, Height = ChildHeight };
        var first = new AttachCallbackBorder(() => container.Child = winner);
        container.Child = first;
        var target = new TextBlock(container) { FontSize = FontSize };
        Layout(target);

        await Assert.That(ReferenceEquals(container.Child, winner)).IsTrue();
        await Assert.That(first.Parent).IsNull();
        await Assert.That(first.VisualParent).IsNull();
        await Assert.That(ReferenceEquals(winner.Parent, container)).IsTrue();
        await Assert.That(target.IsAncestorOf(winner)).IsTrue();
    }

    /// <summary>Measures and arranges a text block.</summary>
    /// <param name="target">The block.</param>
    private static void Layout(TextBlock target)
    {
        target.Measure(new(Extent, Extent));
        target.Arrange(new(0, 0, Extent, Extent));
    }

    /// <summary>Combines formatted command text in drawing order.</summary>
    /// <param name="commands">The commands to combine.</param>
    /// <returns>The combined text.</returns>
    private static string ConcatenateText(IEnumerable<FormattedTextDrawCommand> commands)
    {
        var text = new System.Text.StringBuilder();
        foreach (var command in commands)
        {
            _ = text.Append(command.Text.Text);
        }

        return text.ToString();
    }

    /// <summary>Publishes one application callback when the visual first enters an island.</summary>
    /// <param name="callback">The content replacement to publish.</param>
    private sealed class AttachCallbackBorder(Action callback) : Border
    {
        /// <summary>Prevents callback recursion during replacement cleanup.</summary>
        private bool _called;

        /// <inheritdoc/>
        protected override void OnVisualParentChanged(DependencyObject oldParent)
        {
            base.OnVisualParentChanged(oldParent);
            if (_called || VisualParent is null)
            {
                return;
            }

            _called = true;
            callback();
        }
    }

    /// <summary>Measures ordinary text independently of native font registration.</summary>
    private sealed class InlineMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
