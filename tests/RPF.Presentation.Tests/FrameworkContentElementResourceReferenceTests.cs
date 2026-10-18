// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies canonical live resource assignment on framework content.</summary>
public sealed class FrameworkContentElementResourceReferenceTests
{
    /// <summary>The shared resource identity.</summary>
    private const string AccentKey = "DocumentAccent";

    /// <summary>Tracks nearest document scopes, mutations and reparenting through the public WPF API.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetResourceReferenceTracksDocumentScopesAcrossReparenting()
    {
        var first = new SolidColorBrush(Color.FromRgb(0x24, 0x7B, 0xA0));
        var nearer = new SolidColorBrush(Color.FromRgb(0xC7, 0x78, 0x26));
        var replacement = new SolidColorBrush(Color.FromRgb(0x3A, 0xA7, 0x6D));
        var second = new SolidColorBrush(Color.FromRgb(0x88, 0x5A, 0xC7));
        var run = new Run("live resource");
        var span = new Span(run);
        var paragraph = new Paragraph(span);
        var firstDocument = new FlowDocument(paragraph);
        firstDocument.Resources[AccentKey] = first;

        run.SetResourceReference(dp: TextElement.ForegroundProperty, name: AccentKey);
        var inherited = run.Foreground;
        paragraph.Resources[AccentKey] = nearer;
        var nearest = run.Foreground;
        paragraph.Resources[AccentKey] = replacement;
        var changed = run.Foreground;
        paragraph.Resources.Clear();
        var revealed = run.Foreground;

        _ = span.Inlines.Remove(run);
        var secondParagraph = new Paragraph();
        var secondDocument = new FlowDocument(secondParagraph);
        secondDocument.Resources[AccentKey] = second;
        secondParagraph.Inlines.Add(run);
        var reparented = run.Foreground;

        await Assert.That(ReferenceEquals(inherited, first)).IsTrue();
        await Assert.That(ReferenceEquals(nearest, nearer)).IsTrue();
        await Assert.That(ReferenceEquals(changed, replacement)).IsTrue();
        await Assert.That(ReferenceEquals(revealed, first)).IsTrue();
        await Assert.That(ReferenceEquals(reparented, second)).IsTrue();
        await Assert.That(ReferenceEquals(run.Parent, secondParagraph)).IsTrue();
    }

    /// <summary>Tracks the nonlogical formatting owner used by an editor without changing the public document tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetResourceReferenceTracksFlowDocumentFormattingOwner()
    {
        var first = new SolidColorBrush(Color.FromRgb(0x2B, 0x6C, 0xB0));
        var replacement = new SolidColorBrush(Color.FromRgb(0xD6, 0x9E, 0x2E));
        var second = new SolidColorBrush(Color.FromRgb(0x38, 0xA1, 0x69));
        var run = new Run("host resource");
        var document = new FlowDocument(new Paragraph(new Span(run)));
        var editor = new RichTextBox { Document = document };
        var firstWindow = new Window { Content = editor };
        firstWindow.Resources[AccentKey] = first;

        run.SetResourceReference(dp: TextElement.ForegroundProperty, name: AccentKey);
        var initialLookup = run.TryFindResource(AccentKey);
        var initialValue = run.Foreground;
        firstWindow.Resources[AccentKey] = replacement;
        var replacedValue = run.Foreground;

        firstWindow.Content = null;
        var secondWindow = new Window { Content = editor };
        secondWindow.Resources[AccentKey] = second;
        var movedLookup = run.TryFindResource(AccentKey);
        var movedValue = run.Foreground;

        await Assert.That(ReferenceEquals(initialLookup, first)).IsTrue();
        await Assert.That(ReferenceEquals(initialValue, first)).IsTrue();
        await Assert.That(ReferenceEquals(replacedValue, replacement)).IsTrue();
        await Assert.That(ReferenceEquals(movedLookup, second)).IsTrue();
        await Assert.That(ReferenceEquals(movedValue, second)).IsTrue();
        await Assert.That(document.Parent).IsNull();
        await Assert.That(LogicalTreeHelper.GetParent(document)).IsNull();
    }

    /// <summary>Rejects invalid arguments without replacing the existing local value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetResourceReferenceRejectsNullArgumentsBeforeAssignment()
    {
        var run = new Run("retained") { Foreground = Brushes.Blue };
        await Assert.That(() => run.SetResourceReference(null!, AccentKey)).Throws<ArgumentNullException>();
        await Assert.That(() => run.SetResourceReference(TextElement.ForegroundProperty, null!)).Throws<ArgumentNullException>();
        await Assert.That(ReferenceEquals(run.Foreground, Brushes.Blue)).IsTrue();
    }
}
