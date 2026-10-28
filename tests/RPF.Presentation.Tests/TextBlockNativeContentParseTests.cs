// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Xaml;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Exercises actual object graphs produced by the public content parser.</summary>
[NotInParallel]
public sealed class TextBlockNativeContentParseTests
{
    /// <summary>The standard presentation namespace declaration.</summary>
    private const string NamespaceDeclaration = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'";

    /// <summary>The scalar text shared by the root element forms.</summary>
    private const string ContentText = "content text";

    /// <summary>The number of children in a single-run graph.</summary>
    private const int SingleInlineCount = 1;

    /// <summary>The number of children in the mixed plain-text and explicit-run graph.</summary>
    private const int MixedInlineCount = 3;

    /// <summary>The number of independent parses performed against cached schema metadata.</summary>
    private const int ParseCount = 3;

    /// <summary>Creates a Run object for scalar content rather than returning its string value.</summary>
    /// <param name="body">The content or attribute text in the root element.</param>
    /// <param name="expected">The expected resulting text.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("<Run {0}>content text</Run>", ContentText)]
    [Arguments("<Run {0} Text='content text'/>", ContentText)]
    [Arguments("<Run {0}><Run.Text>content text</Run.Text></Run>", ContentText)]
    [Arguments("<Run {0}/>", "")]
    [Arguments("<Run {0}>  content   text  </Run>", ContentText)]
    public async Task RunRootRetainsItsTypeAndTextAcrossPublicContentForms(string body, string expected)
    {
        object result = WpfXamlReader.Parse(body.Replace("{0}", NamespaceDeclaration, StringComparison.Ordinal));

        await Assert.That(result).IsTypeOf<Run>();
        var run = (Run)result;
        await Assert.That(run.Text).IsEqualTo(expected);
        await Assert.That(run.Parent).IsNull();
    }

    /// <summary>Keeps TextBlock roots and projects their actual inline children for direct text and Run content.</summary>
    /// <param name="body">The root's child content.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(ContentText)]
    [Arguments("<Run>content text</Run>")]
    [Arguments("<TextBlock.Inlines><Run>content text</Run></TextBlock.Inlines>")]
    public async Task TextBlockContentFormsPopulateOwnedRunGraph(string body)
    {
        object result = WpfXamlReader.Parse($"<TextBlock {NamespaceDeclaration}>{body}</TextBlock>");

        await Assert.That(result).IsTypeOf<TextBlock>();
        var target = (TextBlock)result;
        await Assert.That(target.Text).IsEqualTo(body == ContentText ? ContentText : string.Empty);
        await Assert.That(target.Inlines.Count).IsEqualTo(SingleInlineCount);
        await Assert.That(target.Inlines[0]).IsTypeOf<Run>();
        var run = (Run)target.Inlines[0];
        await Assert.That(run.Text).IsEqualTo(ContentText);
        await Assert.That(run.Parent).IsSameReferenceAs(target);
        XamlMember member = WpfXamlReader.GetWpfSchemaContext().GetXamlType(typeof(TextBlock)).GetMember(nameof(TextBlock.Inlines));
        var view = (InlineCollection)member.Invoker.GetValue(target);
        await Assert.That(view).IsNotSameReferenceAs(target.Inlines);
        await Assert.That(view[0]).IsSameReferenceAs(run);
    }

    /// <summary>Retains the ordering and types of implicit and explicit runs in mixed text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MixedPlainTextAndRunContentRetainsOrderedInlineGraph()
    {
        var target = (TextBlock)WpfXamlReader.Parse($"<TextBlock {NamespaceDeclaration}>before<Run>middle</Run>after</TextBlock>");
        string[] expected = ["before", "middle", "after"];

        await Assert.That(target.Text).IsEqualTo("before");
        await Assert.That(target.Inlines.Count).IsEqualTo(MixedInlineCount);
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(target.Inlines[index]).IsTypeOf<Run>();
            var run = (Run)target.Inlines[index];
            await Assert.That(run.Text).IsEqualTo(expected[index]);
            await Assert.That(run.Parent).IsSameReferenceAs(target);
        }
    }

    /// <summary>Loads explicit nested span content and keeps both ownership levels and plain-text projection.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExplicitNestedSpanContentRetainsItsRunAndOwnership()
    {
        var target = (TextBlock)WpfXamlReader.Parse($"<TextBlock {NamespaceDeclaration}><Span><Span.Inlines><Run>content text</Run></Span.Inlines></Span></TextBlock>");

        await Assert.That(target.Inlines.Count).IsEqualTo(SingleInlineCount);
        await Assert.That(target.Inlines[0]).IsTypeOf<Span>();
        var span = (Span)target.Inlines[0];
        await Assert.That(span.Parent).IsSameReferenceAs(target);
        await Assert.That(span.Inlines.Count).IsEqualTo(SingleInlineCount);
        await Assert.That(span.Inlines[0]).IsTypeOf<Run>();
        var run = (Run)span.Inlines[0];
        await Assert.That(run.Parent).IsSameReferenceAs(span);
        await Assert.That(run.Text).IsEqualTo(ContentText);
        await Assert.That(target.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Keeps nested text as a Run inside paragraph and document roots.</summary>
    /// <param name="documentRoot">Whether the paragraph is wrapped by a document.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ParagraphAndDocumentContentRetainNestedRun(bool documentRoot)
    {
        string markup = documentRoot
            ? $"<FlowDocument {NamespaceDeclaration}><Paragraph><Run>content text</Run></Paragraph></FlowDocument>"
            : $"<Paragraph {NamespaceDeclaration}><Run>content text</Run></Paragraph>";
        object result = WpfXamlReader.Parse(markup);
        Paragraph paragraph;
        if (documentRoot)
        {
            await Assert.That(result).IsTypeOf<FlowDocument>();
            var document = (FlowDocument)result;
            await Assert.That(document.Blocks.Count).IsEqualTo(SingleInlineCount);
            await Assert.That(document.Blocks[0]).IsTypeOf<Paragraph>();
            paragraph = (Paragraph)document.Blocks[0];
            await Assert.That(paragraph.Parent).IsSameReferenceAs(document);
        }
        else
        {
            await Assert.That(result).IsTypeOf<Paragraph>();
            paragraph = (Paragraph)result;
        }

        await Assert.That(paragraph.Inlines.Count).IsEqualTo(SingleInlineCount);
        await Assert.That(paragraph.Inlines[0]).IsTypeOf<Run>();
        var run = (Run)paragraph.Inlines[0];
        await Assert.That(run.Text).IsEqualTo(ContentText);
        await Assert.That(run.Parent).IsSameReferenceAs(paragraph);
    }

    /// <summary>Reuses cached metadata while each parse owns a distinct mutable run and collection.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RepeatedParsesShareSchemaAndKeepGraphsIndependent()
    {
        XamlSchemaContext schema = WpfXamlReader.GetWpfSchemaContext();
        XamlType cachedType = schema.GetXamlType(typeof(TextBlock));
        XamlMember cachedContent = cachedType.ContentProperty;
        TextBlock? previous = null;
        Run? previousRun = null;
        for (var index = 0; index < ParseCount; index++)
        {
            var target = (TextBlock)WpfXamlReader.Parse($"<TextBlock {NamespaceDeclaration}><Run>content text</Run></TextBlock>");
            await Assert.That(target.Inlines.Count).IsEqualTo(SingleInlineCount);
            await Assert.That(target.Inlines[0]).IsTypeOf<Run>();
            var run = (Run)target.Inlines[0];
            await Assert.That(ReferenceEquals(target, previous)).IsFalse();
            await Assert.That(ReferenceEquals(run, previousRun)).IsFalse();
            await Assert.That(target.Text).IsEqualTo(string.Empty);
            await Assert.That(run.Text).IsEqualTo(ContentText);
            await Assert.That(schema.GetXamlType(typeof(TextBlock))).IsSameReferenceAs(cachedType);
            await Assert.That(cachedType.ContentProperty).IsSameReferenceAs(cachedContent);
            run.Text = "changed previous graph";
            previous = target;
            previousRun = run;
        }
    }
}
