// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks document construction and text ordering in unchanged WPF XAML.</summary>
public sealed class RichDocumentCompilerTests
{
    /// <summary>Compiles mixed inline text and nested formatting into a rich document.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task RichDocumentPreservesMixedInlineOrder()
    {
        var element = XamlDocument.Parse("""
            <RichTextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <FlowDocument FontSize="18" FontFamily="Arial">
                <Paragraph TextAlignment="Center">Before <Bold>bold</Bold> after<LineBreak/><Hyperlink NavigateUri="https://example.com">link</Hyperlink></Paragraph>
              </FlowDocument>
            </RichTextBox>
            """);
        var emitter = new XamlEmitter(new("RichDocument.xaml"));
        _ = emitter.Emit(element, null, false);
        var statements = emitter.Statements.ToString();
        await Assert.That(statements).Contains("new global::System.Windows.Controls.RichTextBox()");
        await Assert.That(statements).Contains("new global::System.Windows.Documents.FlowDocument()");
        await Assert.That(statements).Contains(".Document =");
        await Assert.That(statements).Contains(".Blocks.Add(");
        await Assert.That(statements).Contains(".Inlines.Add(");
        var before = statements.IndexOf("Before ", StringComparison.Ordinal);
        var bold = statements.IndexOf("\"bold\"", StringComparison.Ordinal);
        var after = statements.IndexOf(" after", StringComparison.Ordinal);
        await Assert.That(before).IsGreaterThanOrEqualTo(0);
        await Assert.That(bold).IsGreaterThan(before);
        await Assert.That(after).IsGreaterThan(bold);
    }

    /// <summary>Compiles explicit document and inline collection property elements.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ExplicitDocumentCollectionsCompile()
    {
        var element = XamlDocument.Parse("""
            <RichTextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <RichTextBox.Document>
                <FlowDocument><FlowDocument.Blocks>
                  <Paragraph><Paragraph.Inlines><Run Text="Explicit" FontWeight="Bold" FontStyle="Italic"/></Paragraph.Inlines></Paragraph>
                </FlowDocument.Blocks></FlowDocument>
              </RichTextBox.Document>
            </RichTextBox>
            """);
        var emitter = new XamlEmitter(new("RichDocument.xaml"));
        _ = emitter.Emit(element, null, false);
        var statements = emitter.Statements.ToString();
        await Assert.That(statements).Contains(".FontWeight = global::System.Windows.FontWeights.Bold;");
        await Assert.That(statements).Contains(".FontStyle = global::System.Windows.FontStyles.Italic;");
        await Assert.That(statements).Contains(".Text = \"Explicit\";");
    }
}
