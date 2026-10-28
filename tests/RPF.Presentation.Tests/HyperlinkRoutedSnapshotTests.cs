// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies navigation subscriptions survive rich text editor snapshots.</summary>
public sealed class HyperlinkRoutedSnapshotTests
{
    /// <summary>The expected invocation order for the complete registration set.</summary>
    private const string CompleteCalls = "clr,duplicate,duplicate,handled,handled-too";

    /// <summary>Undo and redo retain instance registrations and their handled-event options.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task UndoAndRedoPreserveNavigationRegistrationsIndependently()
    {
        var calls = new List<string>();
        var run = new Run("link");
        var original = new Hyperlink(run) { NavigateUri = new("https://example.test/") };
        RequestNavigateEventHandler clr = (_, _) => calls.Add("clr");
        RequestNavigateEventHandler duplicate = (_, _) => calls.Add("duplicate");
        RequestNavigateEventHandler markHandled = (_, args) =>
        {
            calls.Add("handled");
            args.Handled = true;
        };
        RequestNavigateEventHandler skipped = (_, _) => calls.Add("skipped");
        RequestNavigateEventHandler handledToo = (_, _) => calls.Add("handled-too");
        original.RequestNavigate += clr;
        original.AddHandler(Hyperlink.RequestNavigateEvent, duplicate);
        original.AddHandler(Hyperlink.RequestNavigateEvent, duplicate);
        original.AddHandler(Hyperlink.RequestNavigateEvent, markHandled);
        original.AddHandler(Hyperlink.RequestNavigateEvent, skipped);
        original.AddHandler(Hyperlink.RequestNavigateEvent, handledToo, true);
        var editor = new RichTextBox(new FlowDocument(new Paragraph(original)));

        run.Text = "changed";
        await Assert.That(editor.Undo()).IsTrue();
        var restored = (Hyperlink)((Paragraph)editor.Document.Blocks[0]).Inlines[0];
        await Assert.That(ReferenceEquals(original, restored)).IsFalse();
        restored.DoClick();
        await Assert.That(string.Join(",", calls)).IsEqualTo(CompleteCalls);

        restored.RequestNavigate -= clr;
        restored.RemoveHandler(Hyperlink.RequestNavigateEvent, duplicate);
        restored.RemoveHandler(Hyperlink.RequestNavigateEvent, handledToo);
        calls.Clear();
        restored.DoClick();
        await Assert.That(string.Join(",", calls)).IsEqualTo("duplicate,handled");

        calls.Clear();
        original.DoClick();
        await Assert.That(string.Join(",", calls)).IsEqualTo(CompleteCalls);

        await Assert.That(editor.Redo()).IsTrue();
        var redone = (Hyperlink)((Paragraph)editor.Document.Blocks[0]).Inlines[0];
        calls.Clear();
        redone.DoClick();
        await Assert.That(string.Join(",", calls)).IsEqualTo(CompleteCalls);
    }
}
