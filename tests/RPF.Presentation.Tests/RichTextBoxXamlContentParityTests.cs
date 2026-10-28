// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;
using TUnit.Core.Executors;

namespace RPF.Presentation.Tests;

/// <summary>Checks parsed editor content and document ownership against native WPF.</summary>
[STAThreadExecutor]
public sealed class RichTextBoxXamlContentParityTests
{
    /// <summary>The XAML presentation namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>An implicit FlowDocument is assigned to the editor's content property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImplicitFlowDocumentBecomesOwnedDocument()
    {
        const string markup = $"<RichTextBox xmlns='{PresentationNamespace}'><FlowDocument><Paragraph>hello</Paragraph></FlowDocument></RichTextBox>";
        await AssertDocument(markup);
    }

    /// <summary>An explicit Document property element has the same ownership and content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitFlowDocumentBecomesOwnedDocument()
    {
        const string markup = $"<RichTextBox xmlns='{PresentationNamespace}'><RichTextBox.Document><FlowDocument><Paragraph>hello</Paragraph></FlowDocument></RichTextBox.Document></RichTextBox>";
        await AssertDocument(markup);
    }

    /// <summary>Checks the parsed document, its logical ownership, and its text.</summary>
    /// <param name="markup">The editor markup to parse.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertDocument(string markup)
    {
        var editor = (RichTextBox)XamlReader.Parse(markup);
        var document = editor.Document;
        var children = LogicalTreeHelper.GetChildren(editor).GetEnumerator();
        var hasChild = children.MoveNext();
        var child = hasChild ? children.Current : null;
        var hasAnotherChild = children.MoveNext();
        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;

        await Assert.That(document.Parent).IsSameReferenceAs(editor);
        await Assert.That(LogicalTreeHelper.GetParent(document)).IsSameReferenceAs(editor);
        await Assert.That(hasChild).IsTrue();
        await Assert.That(child).IsSameReferenceAs(document);
        await Assert.That(hasAnotherChild).IsFalse();
        await Assert.That(document.Blocks.Count).IsEqualTo(1);
        await Assert.That(document.Blocks.FirstBlock).IsTypeOf<Paragraph>();
        await Assert.That(text).IsEqualTo("hello\r\n");
    }
}
