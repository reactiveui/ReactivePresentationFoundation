// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Exercises public parser graphs for span and section collection content.</summary>
[NotInParallel]
public sealed class TextBlockSpanSectionContentParseTests
{
    /// <summary>The standard presentation namespace declaration.</summary>
    private const string NamespaceDeclaration = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'";

    /// <summary>The number of inlines in the mixed-content graph.</summary>
    private const int MixedInlineCount = 3;

    /// <summary>Retains exact span roots and their owned inline graph for implicit and explicit content.</summary>
    /// <param name="ownerType">The exact root type.</param>
    /// <param name="explicitCollection">Whether to spell out the read-only collection member.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span), false)]
    [Arguments(typeof(Span), true)]
    [Arguments(typeof(Bold), false)]
    [Arguments(typeof(Bold), true)]
    [Arguments(typeof(Italic), false)]
    [Arguments(typeof(Italic), true)]
    [Arguments(typeof(Underline), false)]
    [Arguments(typeof(Underline), true)]
    public async Task SpanRootsRetainMixedRunContentAndParentOwnership(Type ownerType, bool explicitCollection)
    {
        string name = ownerType.Name;
        const string body = "before<Run>middle</Run>after";
        string content = explicitCollection ? $"<{name}.Inlines>{body}</{name}.Inlines>" : body;
        object result = WpfXamlReader.Parse($"<{name} {NamespaceDeclaration}>{content}</{name}>");

        await Assert.That(result.GetType()).IsEqualTo(ownerType);
        var target = (Span)result;
        await Assert.That(target.Parent).IsNull();
        await Assert.That(target.Inlines.Count).IsEqualTo(MixedInlineCount);
        string[] expected = ["before", "middle", "after"];
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(target.Inlines[index]).IsTypeOf<Run>();
            var run = (Run)target.Inlines[index];
            await Assert.That(run.Text).IsEqualTo(expected[index]);
            await Assert.That(run.Parent).IsSameReferenceAs(target);
        }
    }

    /// <summary>Constructs empty root objects with independent writable child collections.</summary>
    /// <param name="ownerType">The exact root type.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span))]
    [Arguments(typeof(Bold))]
    [Arguments(typeof(Italic))]
    [Arguments(typeof(Underline))]
    [Arguments(typeof(Section))]
    public async Task EmptyRootsKeepTheirTypeAndAcceptOwnedChildren(Type ownerType)
    {
        object result = WpfXamlReader.Parse($"<{ownerType.Name} {NamespaceDeclaration}/>");

        await Assert.That(result.GetType()).IsEqualTo(ownerType);
        await Assert.That(((TextElement)result).Parent).IsNull();
        if (result is Span span)
        {
            await Assert.That(span.Inlines.Count).IsEqualTo(0);
            Run run = new("later");
            span.Inlines.Add(run);
            await Assert.That(run.Parent).IsSameReferenceAs(span);
            await Assert.That(span.Inlines[0]).IsSameReferenceAs(run);
        }
        else
        {
            var section = (Section)result;
            await Assert.That(section.Blocks.Count).IsEqualTo(0);
            Paragraph paragraph = new();
            section.Blocks.Add(paragraph);
            await Assert.That(paragraph.Parent).IsSameReferenceAs(section);
            await Assert.That(section.Blocks[0]).IsSameReferenceAs(paragraph);
        }
    }

    /// <summary>Preserves both block levels and every nested span kind through a public parse.</summary>
    /// <param name="documentRoot">Whether the section is owned by a document.</param>
    /// <param name="explicitCollection">Whether section blocks use property-element syntax.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task SectionGraphsRetainNestedBlocksSpanKindsAndText(bool documentRoot, bool explicitCollection)
    {
        const string paragraphMarkup = "<Section><Paragraph><Span><Bold><Italic><Underline><Run>nested text</Run></Underline></Italic></Bold></Span></Paragraph></Section>";
        string blocks = explicitCollection ? $"<Section.Blocks>{paragraphMarkup}</Section.Blocks>" : paragraphMarkup;
        string sectionMarkup = $"<Section {NamespaceDeclaration}>{blocks}</Section>";
        object result = WpfXamlReader.Parse(documentRoot ? $"<FlowDocument {NamespaceDeclaration}>{sectionMarkup}</FlowDocument>" : sectionMarkup);
        Section section;
        if (documentRoot)
        {
            await Assert.That(result).IsTypeOf<FlowDocument>();
            var document = (FlowDocument)result;
            await Assert.That(document.Blocks.Count).IsEqualTo(1);
            section = (Section)document.Blocks[0];
            await Assert.That(section.Parent).IsSameReferenceAs(document);
            await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("nested text\r\n");
        }
        else
        {
            await Assert.That(result).IsTypeOf<Section>();
            section = (Section)result;
            await Assert.That(section.Parent).IsNull();
        }

        await Assert.That(section.Blocks.Count).IsEqualTo(1);
        await Assert.That(section.Blocks[0]).IsTypeOf<Section>();
        var nested = (Section)section.Blocks[0];
        await Assert.That(nested.Parent).IsSameReferenceAs(section);
        await Assert.That(nested.Blocks.Count).IsEqualTo(1);
        await Assert.That(nested.Blocks[0]).IsTypeOf<Paragraph>();
        var paragraph = (Paragraph)nested.Blocks[0];
        await Assert.That(paragraph.Parent).IsSameReferenceAs(nested);
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        Type[] expected = [typeof(Span), typeof(Bold), typeof(Italic), typeof(Underline)];
        Inline current = paragraph.Inlines[0];
        TextElement parent = paragraph;
        foreach (Type expectedType in expected)
        {
            await Assert.That(current.GetType()).IsEqualTo(expectedType);
            await Assert.That(current.Parent).IsSameReferenceAs(parent);
            var span = (Span)current;
            await Assert.That(span.Inlines.Count).IsEqualTo(1);
            parent = span;
            current = span.Inlines[0];
        }

        await Assert.That(current).IsTypeOf<Run>();
        await Assert.That(current.Parent).IsSameReferenceAs(parent);
        await Assert.That(((Run)current).Text).IsEqualTo("nested text");
    }

    /// <summary>Projects nested inherited span content to its owning text block and keeps live ownership.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextBlockProjectsNestedSpanTextAndTracksRunChanges()
    {
        var target = (TextBlock)WpfXamlReader.Parse($"<TextBlock {NamespaceDeclaration}>before<Bold><Italic><Underline>inside</Underline></Italic></Bold>after</TextBlock>");

        await Assert.That(target.Text).IsEqualTo("before");
        await Assert.That(target.Inlines.Count).IsEqualTo(MixedInlineCount);
        await Assert.That(target.Inlines[1]).IsTypeOf<Bold>();
        var bold = (Bold)target.Inlines[1];
        await Assert.That(bold.Parent).IsSameReferenceAs(target);
        await Assert.That(bold.Inlines[0]).IsTypeOf<Italic>();
        var italic = (Italic)bold.Inlines[0];
        await Assert.That(italic.Parent).IsSameReferenceAs(bold);
        await Assert.That(italic.Inlines[0]).IsTypeOf<Underline>();
        var underline = (Underline)italic.Inlines[0];
        await Assert.That(underline.Parent).IsSameReferenceAs(italic);
        await Assert.That(underline.Inlines[0]).IsTypeOf<Run>();
        var run = (Run)underline.Inlines[0];
        await Assert.That(run.Parent).IsSameReferenceAs(underline);
        using var textService = LayoutTestServices.ActivateInlineProjection(target);
        run.Text = "changed";
        await Assert.That(target.Text).IsEqualTo("beforechangedafter");
    }
}
