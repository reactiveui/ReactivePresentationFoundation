// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies native WPF document host exclusivity independently of logical parent parity.</summary>
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class RichTextBoxDocumentOwnershipParityTests
{
    /// <summary>Defines the first competing editor font size.</summary>
    private const double FirstCompetingFontSize = 21;

    /// <summary>Defines the second competing editor font size.</summary>
    private const double SecondCompetingFontSize = 22;

    /// <summary>Defines the inherited editor font size.</summary>
    private const double InheritedFontSize = 30;

    /// <summary>Defines the expected outer and nested replacement notifications.</summary>
    private const int NestedReplacementNotifications = 2;

    /// <summary>Constructors and setters reject sharing before changing either editor.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SharingRejectsWithoutChangingEditors()
    {
        var document = new FlowDocument(new Paragraph(new Run("first")));
        var first = new RichTextBox(document);
        var second = new RichTextBox();
        second.AppendText("second");
        var prior = second.Document;
        var selection = second.Selection;
        var canUndo = second.CanUndo;
        var constructorFailure = CaptureFailure(() => _ = new RichTextBox(document));
        var setterFailure = CaptureFailure(() => second.Document = document);
        first.Document = document;
        await Assert.That(constructorFailure?.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That((constructorFailure as ArgumentException)?.ParamName).IsNull();
        await Assert.That(setterFailure?.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That((setterFailure as ArgumentException)?.ParamName).IsNull();
        await Assert.That(first.Document).IsSameReferenceAs(document);
        await Assert.That(second.Document).IsSameReferenceAs(prior);
        await Assert.That(second.Selection).IsSameReferenceAs(selection);
        await Assert.That(second.CanUndo).IsEqualTo(canUndo);
    }

    /// <summary>A detached document transfers and subsequent attempts cannot redirect navigation.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TransferAndRejectedSharingPreserveNavigationHost()
    {
        var link = new Hyperlink(new Run("link"));
        var document = new FlowDocument(new Paragraph(link));
        var first = new RichTextBox(document);
        var second = new RichTextBox();
        var firstCalls = 0;
        var secondCalls = 0;
        first.AddHandler(Hyperlink.RequestNavigateEvent, new RequestNavigateEventHandler((_, _) => firstCalls++));
        second.AddHandler(Hyperlink.RequestNavigateEvent, new RequestNavigateEventHandler((_, _) => secondCalls++));
        _ = CaptureFailure(() => second.Document = document);
        _ = second.Document;
        _ = second.Selection;
        second.FontSize = FirstCompetingFontSize;
        link.RaiseEvent(new RequestNavigateEventArgs(null!, null!));
        first.Document = new();
        second.Document = document;
        _ = CaptureFailure(() => first.Document = document);
        _ = first.Document;
        _ = first.Selection;
        first.FontSize = SecondCompetingFontSize;
        link.RaiseEvent(new RequestNavigateEventArgs(null!, null!));
        await Assert.That(firstCalls).IsEqualTo(1);
        await Assert.That(secondCalls).IsEqualTo(1);
        await Assert.That(second.Document).IsSameReferenceAs(document);
    }

    /// <summary>Text change callbacks see committed ownership and may transfer the old document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReplacementCallbackSeesCommittedOwnership()
    {
        var editor = new RichTextBox();
        var old = editor.Document;
        var next = new FlowDocument();
        var transferred = new List<RichTextBox>();
        var rejection = new List<Exception?>();
        editor.TextChanged += (_, _) =>
        {
            transferred.Add(new(old));
            rejection.Add(CaptureFailure(() => _ = new RichTextBox(next)));
        };
        editor.Document = next;
        await Assert.That(transferred.Count).IsEqualTo(1);
        await Assert.That(rejection.Count).IsEqualTo(1);
        await Assert.That(transferred[0].Document).IsSameReferenceAs(old);
        await Assert.That(rejection[0]?.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(editor.Document).IsSameReferenceAs(next);
    }

    /// <summary>A nested replacement becomes the final document without an outer ownership reset.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    [TUnit.Core.Category("RpfRobustness")]
    public async Task ReplacementCallbackCanReplaceAgain()
    {
        var editor = new RichTextBox();
        var next = new FlowDocument();
        var final = new FlowDocument();
        var calls = 0;
        editor.TextChanged += (_, _) =>
        {
            calls++;
            if (calls != 1)
            {
                return;
            }

            editor.Document = final;
        };
        editor.Document = next;
        var released = new RichTextBox(next);
        await Assert.That(calls).IsEqualTo(NestedReplacementNotifications);
        await Assert.That(editor.Document).IsSameReferenceAs(final);
        await Assert.That(released.Document).IsSameReferenceAs(next);
        await Assert.That(CaptureFailure(() => _ = new RichTextBox(final))?.GetType()).IsEqualTo(typeof(ArgumentException));
    }

    /// <summary>Observer failure preserves the committed document and its exclusive host.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThrowingTextChangeCallbackKeepsCommittedOwnership()
    {
        var editor = new RichTextBox();
        var old = editor.Document;
        var next = new FlowDocument();
        editor.TextChanged += static (_, _) => throw new InvalidOperationException("observer failure");
        var failure = CaptureFailure(() => editor.Document = next);
        var released = new RichTextBox(old);
        await Assert.That(failure?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(editor.Document).IsSameReferenceAs(next);
        await Assert.That(released.Document).IsSameReferenceAs(old);
        await Assert.That(CaptureFailure(() => _ = new RichTextBox(next))?.GetType()).IsEqualTo(typeof(ArgumentException));
    }

    /// <summary>Detachment reentry retains the native nested parent while the outer replacement resumes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    [TUnit.Core.Category("RpfRobustness")]
    public async Task InheritedDetachmentCallbackCanReplaceAgain()
    {
        var run = new OwnershipRun();
        var editor = new RichTextBox(new FlowDocument(new Paragraph(run))) { FontSize = InheritedFontSize };
        var next = new FlowDocument();
        var final = new FlowDocument();
        var replacements = 0;
        OwnershipRun.Record.Value = () =>
        {
            if (replacements != 0)
            {
                return;
            }

            replacements++;
            editor.Document = final;
        };
        try
        {
            editor.Document = next;
        }
        finally
        {
            OwnershipRun.Record.Value = null;
        }

        await Assert.That(replacements).IsEqualTo(1);
        await Assert.That(editor.Document).IsSameReferenceAs(next);
        await Assert.That(next.Parent).IsSameReferenceAs(editor);
        await Assert.That(final.Parent).IsSameReferenceAs(editor);
        var children = ReadLogicalChildren(editor);
        await Assert.That(children.Length).IsEqualTo(1);
        await Assert.That(children[0]).IsSameReferenceAs(next);
        await Assert.That(CaptureFailure(() => _ = new RichTextBox(next))?.GetType()).IsEqualTo(typeof(ArgumentException));
    }

    /// <summary>An inherited callback failure leaves subscriptions and exclusive ownership committed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThrowingInheritedCallbackKeepsCommittedOwnership()
    {
        var editor = new RichTextBox { FontSize = InheritedFontSize };
        var old = editor.Document;
        var run = new OwnershipRun();
        var next = new FlowDocument(new Paragraph(run));
        OwnershipRun.Record.Value = static () => throw new InvalidOperationException("inheritance observer failure");
        Exception? failure;
        try
        {
            failure = CaptureFailure(() => editor.Document = next);
        }
        finally
        {
            OwnershipRun.Record.Value = null;
        }

        var changes = 0;
        editor.TextChanged += (_, _) => changes++;
        run.Text = "after failure";
        await Assert.That(failure?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(editor.Document).IsSameReferenceAs(next);
        await Assert.That(new RichTextBox(old).Document).IsSameReferenceAs(old);
        await Assert.That(changes).IsEqualTo(1);
        await Assert.That(CaptureFailure(() => _ = new RichTextBox(next))?.GetType()).IsEqualTo(typeof(ArgumentException));
    }

    /// <summary>A stale document change invocation cannot create history in a replacement editor state.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    [TUnit.Core.Category("RpfRobustness")]
    public async Task StaleDocumentChangedInvocationIsIgnored()
    {
        var document = new FlowDocument(new Paragraph(new Run("old")));
        var replacement = new FlowDocument();
        RichTextBox? editor = null;
        var replaced = false;
        document.Changed += (_, _) =>
        {
            // Detaching the document ends the style of the editor that overrides its default style, which changes the document again.
            if (replaced)
            {
                return;
            }

            replaced = true;
            editor!.Document = replacement;
        };
        editor = new(document);
        var changes = 0;
        editor.TextChanged += (_, _) => changes++;
        document.Blocks.Add(new Paragraph());
        await Assert.That(editor.Document).IsSameReferenceAs(replacement);
        await Assert.That(editor.CanUndo).IsFalse();
        await Assert.That(changes).IsEqualTo(1);
    }

    /// <summary>An earlier document observer can detach and reattach without reviving a stale subscription.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    [TUnit.Core.Category("RpfRobustness")]
    public async Task SameDocumentReattachmentIgnoresStaleChangedInvocation()
    {
        var document = new FlowDocument(new Paragraph(new Run("original")));
        var intermediate = new FlowDocument();
        RichTextBox? editor = null;
        var replaced = false;
        document.Changed += (_, _) =>
        {
            // Detaching and attaching the document changes its style from the editor, which changes the document again.
            if (replaced)
            {
                return;
            }

            replaced = true;
            editor!.Document = intermediate;
            editor.Document = document;
        };
        editor = new(document);
        var changes = 0;
        editor.TextChanged += (_, _) => changes++;
        document.Blocks.Add(new Paragraph());
        await Assert.That(editor.Document).IsSameReferenceAs(document);
        await Assert.That(editor.CanUndo).IsFalse();
        await Assert.That(editor.CanRedo).IsFalse();
        await Assert.That(changes).IsEqualTo(NestedReplacementNotifications);
    }

    /// <summary>External logical parent failures retain the native partially committed document field.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExternallyParentedDocumentFailureRetainsCommittedDocument()
    {
        var document = new FlowDocument();
        var parent = new ContentControl { Content = document };
        var editor = new RichTextBox();
        var old = editor.Document;
        await Assert.That(CaptureFailure(() => editor.Document = document)?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        var constructorDocument = new FlowDocument();
        var constructorParent = new ContentControl { Content = constructorDocument };
        await Assert.That(CaptureFailure(() => _ = new RichTextBox(constructorDocument))?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(constructorDocument.Parent).IsSameReferenceAs(constructorParent);
        await Assert.That(editor.Document).IsSameReferenceAs(document);
        await Assert.That(old.Parent).IsNull();
        var children = ReadLogicalChildren(editor);
        await Assert.That(children.Length).IsEqualTo(1);
        await Assert.That(children[0]).IsSameReferenceAs(document);
        await Assert.That(document.Parent).IsSameReferenceAs(parent);
    }

    /// <summary>Copies the public logical document membership.</summary>
    /// <param name="editor">The editor to inspect.</param>
    /// <returns>The current logical children.</returns>
    private static object[] ReadLogicalChildren(RichTextBox editor)
    {
        var children = new List<object>();
        foreach (var child in LogicalTreeHelper.GetChildren(editor))
        {
            children.Add(child);
        }

        return children.ToArray();
    }

    /// <summary>Captures an exception so assertions remain exclusively TUnit assertions.</summary>
    /// <param name="action">The observed operation.</param>
    /// <returns>The thrown exception, if any.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Exposes inherited formatting notifications through native-compatible metadata.</summary>
    public sealed class OwnershipRun : Run
    {
        /// <summary>Stores the current execution context's callback.</summary>
        internal static readonly AsyncLocal<Action?> Record = new();

        /// <summary>Initializes the inherited formatting observer.</summary>
        static OwnershipRun() => FontSizeProperty.OverrideMetadata(
            typeof(OwnershipRun),
            new FrameworkPropertyMetadata(
                FontSizeProperty.GetMetadata(typeof(Run)).DefaultValue,
                FrameworkPropertyMetadataOptions.Inherits,
                static (_, _) => Record.Value?.Invoke()));
    }
}
