// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Xaml;
using WpfXamlReader = System.Windows.Markup.XamlReader;
using XamlParseException = System.Windows.Markup.XamlParseException;

namespace RPF.Presentation.Tests;

/// <summary>Exercises public parsing of the section clipboard marker and custom hidden members.</summary>
[NotInParallel]
public sealed class TextBlockSectionPasteParseTests
{
    /// <summary>The framework namespace declaration.</summary>
    private const string NamespaceDeclaration = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'";

    /// <summary>Parses the Boolean without changing the owned paragraph and run graph.</summary>
    /// <param name="value">The attribute value.</param>
    /// <param name="expected">The expected Boolean.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("True", true)]
    [Arguments("False", false)]
    public async Task BooleanAttributePreservesSectionParagraphAndRun(string value, bool expected)
    {
        var section = (Section)WpfXamlReader.Parse($"<Section {NamespaceDeclaration} HasTrailingParagraphBreakOnPaste='{value}'><Paragraph><Run>content</Run></Paragraph></Section>");

        await Assert.That(section.HasTrailingParagraphBreakOnPaste).IsEqualTo(expected);
        await Assert.That(section.Parent).IsNull();
        await Assert.That(section.Blocks.Count).IsEqualTo(1);
        await Assert.That(section.Blocks[0]).IsTypeOf<Paragraph>();
        var paragraph = (Paragraph)section.Blocks[0];
        await Assert.That(paragraph.Parent).IsSameReferenceAs(section);
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        await Assert.That(paragraph.Inlines[0]).IsTypeOf<Run>();
        var run = (Run)paragraph.Inlines[0];
        await Assert.That(run.Parent).IsSameReferenceAs(paragraph);
        await Assert.That(run.Text).IsEqualTo("content");
    }

    /// <summary>Rejects a non-Boolean value through the public parser.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InvalidBooleanAttributeRaisesXamlParseException()
    {
        await Assert.That(static () => WpfXamlReader.Parse($"<Section {NamespaceDeclaration} HasTrailingParagraphBreakOnPaste='not-a-boolean'/>")).Throws<XamlParseException>();
    }

    /// <summary>Preserves custom hidden-member type, conversion and independent base storage.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CustomHiddenMemberRetainsItsConverterAndSeparateStorage()
    {
        const string memberName = nameof(Section.HasTrailingParagraphBreakOnPaste);
        XamlType type = WpfXamlReader.GetWpfSchemaContext().GetXamlType(typeof(TextBlockSectionPasteHiddenSection));
        XamlMember member = type.GetMember(memberName);
        const string customNamespace = "xmlns='clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests'";
        var target = (TextBlockSectionPasteHiddenSection)WpfXamlReader.Parse(
            $"<TextBlockSectionPasteHiddenSection {customNamespace} {memberName}='{TextBlockNativeContentConverter.Token}'/>");

        await Assert.That(member.UnderlyingMember.DeclaringType).IsEqualTo(typeof(TextBlockSectionPasteHiddenSection));
        await Assert.That(member.Type.UnderlyingType).IsEqualTo(typeof(string));
        await Assert.That(member.TypeConverter.ConverterType).IsEqualTo(typeof(TextBlockNativeContentConverter));
        await Assert.That(member.Invoker.GetValue(target)).IsEqualTo(TextBlockNativeContentConverter.ConvertedText);
        await Assert.That(((Section)target).HasTrailingParagraphBreakOnPaste).IsTrue();
        member.Invoker.SetValue(target, "changed");
        await Assert.That(target.HasTrailingParagraphBreakOnPaste).IsEqualTo("changed");
        await Assert.That(((Section)target).HasTrailingParagraphBreakOnPaste).IsTrue();
    }
}
