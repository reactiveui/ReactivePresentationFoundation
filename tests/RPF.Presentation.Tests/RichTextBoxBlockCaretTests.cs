// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Preserves symbol boundaries sharing a projected text offset.</summary>
[NotInParallel]
public sealed class RichTextBoxBlockCaretTests
{
    /// <summary>Setting the caret retains the supplied container side.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ContainerEndAndFollowingParagraphRemainDistinct()
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        var container = new BlockUIContainer(new Button());
        var paragraph = new Paragraph(new Run("following"));
        box.Document.Blocks.Add(container);
        box.Document.Blocks.Add(paragraph);
        var nextInsertion = paragraph.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        box.CaretPosition = container.ContentEnd;
        await Assert.That(box.CaretPosition.CompareTo(container.ContentEnd)).IsEqualTo(0);
        await Assert.That(box.Selection.Start.CompareTo(container.ContentEnd)).IsEqualTo(0);
        box.RaiseEvent(new KeyEventArgs(Key.Right) { RoutedEvent = UIElement.KeyDownEvent });
        await Assert.That(box.CaretPosition.CompareTo(nextInsertion)).IsEqualTo(0);
        box.RaiseEvent(new KeyEventArgs(Key.Left) { RoutedEvent = UIElement.KeyDownEvent });
        await Assert.That(box.CaretPosition.CompareTo(container.ContentEnd)).IsEqualTo(0);
        box.CaretPosition = nextInsertion;
        await Assert.That(box.CaretPosition.CompareTo(nextInsertion)).IsEqualTo(0);
        await Assert.That(container.ContentEnd.CompareTo(box.CaretPosition)).IsLessThan(0);
        box.CaretPosition = container.ContentStart;
        box.RaiseEvent(new KeyEventArgs(Key.Right, ModifierKeys.Shift) { RoutedEvent = UIElement.KeyDownEvent });
        await Assert.That(box.Selection.Start.CompareTo(container.ContentStart)).IsEqualTo(0);
        await Assert.That(box.Selection.End.CompareTo(container.ContentEnd)).IsEqualTo(0);
    }
}
