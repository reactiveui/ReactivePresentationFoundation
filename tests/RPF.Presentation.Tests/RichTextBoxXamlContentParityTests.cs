// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks parsed editor content and document ownership against native WPF.</summary>
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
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

    /// <summary>Invalid content preserves the native known setter's cast failure.</summary>
    /// <param name="content">The invalid document content.</param>
    /// <param name="explicitProperty">Whether to use the explicit property-element syntax.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("<Paragraph>hello</Paragraph>", false)]
    [Arguments("<Paragraph>hello</Paragraph>", true)]
    [Arguments("<Run>hello</Run>", false)]
    [Arguments("<Run>hello</Run>", true)]
    [Arguments("<Button />", false)]
    [Arguments("<Button />", true)]
    public async Task InvalidDocumentContentPreservesCastException(string content, bool explicitProperty)
    {
        var body = explicitProperty ? $"<RichTextBox.Document>{content}</RichTextBox.Document>" : content;
        var markup = $"<RichTextBox xmlns='{PresentationNamespace}'>{body}</RichTextBox>";

        var error = await Assert.That(() => XamlReader.Parse(markup)).Throws<XamlParseException>();
        await Assert.That(error!.InnerException).IsTypeOf<InvalidCastException>();
    }

    /// <summary>An inherited canonical property retains the known setter's casts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritedDocumentMemberPreservesCastException()
    {
        var member = XamlReader.GetWpfSchemaContext().GetXamlType(typeof(InheritedDocumentEditor)).GetMember(nameof(RichTextBox.Document));
        var editor = new InheritedDocumentEditor();
        var original = editor.Document;

        await Assert.That(() => member.Invoker.SetValue(editor, new Paragraph())).Throws<InvalidCastException>();
        await Assert.That(editor.Document).IsSameReferenceAs(original);
    }

    /// <summary>The canonical member invokes both accessors and retains document ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DocumentMemberInvokesCanonicalAccessors()
    {
        var member = XamlReader.GetWpfSchemaContext().GetXamlType(typeof(RichTextBox)).GetMember(nameof(RichTextBox.Document));
        var editor = new RichTextBox();
        var document = new FlowDocument(new Paragraph(new Run("replacement")));

        member.Invoker.SetValue(editor, document);

        await Assert.That(member.Invoker.GetValue(editor)).IsSameReferenceAs(document);
        await Assert.That(editor.Document).IsSameReferenceAs(document);
        await Assert.That(document.Parent).IsSameReferenceAs(editor);
    }

    /// <summary>A custom hidden property retains its own value type and setters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenDocumentMemberKeepsCustomSetter()
    {
        var member = XamlReader.GetWpfSchemaContext().GetXamlType(typeof(HiddenDocumentEditor)).GetMember(nameof(RichTextBox.Document));
        var editor = new HiddenDocumentEditor();
        var paragraph = new Paragraph();
        var original = ((RichTextBox)editor).Document;

        member.Invoker.SetValue(editor, paragraph);

        await Assert.That(member.Type.UnderlyingType).IsEqualTo(typeof(object));
        await Assert.That(editor.Document).IsSameReferenceAs(paragraph);
        await Assert.That(((RichTextBox)editor).Document).IsSameReferenceAs(original);
    }

    /// <summary>The known setter allows the CLR property to reject null documents.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullDocumentRetainsPropertyValidation()
    {
        var member = XamlReader.GetWpfSchemaContext().GetXamlType(typeof(RichTextBox)).GetMember(nameof(RichTextBox.Document));
        var editor = new RichTextBox();
        var original = editor.Document;

        var error = await Assert.That(() => member.Invoker.SetValue(editor, null!)).Throws<ArgumentNullException>();
        await Assert.That(error!.ParamName).IsEqualTo("value");
        await Assert.That(editor.Document).IsSameReferenceAs(original);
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

    /// <summary>Exercises inherited canonical property lookup.</summary>
    public sealed class InheritedDocumentEditor : RichTextBox;

    /// <summary>Exercises a custom CLR property that hides the canonical document member.</summary>
    public sealed class HiddenDocumentEditor : RichTextBox
    {
        /// <summary>Gets or sets custom content without replacing the editor's flow document.</summary>
        public new object? Document { get; set; }
    }
}
