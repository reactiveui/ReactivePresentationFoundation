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
