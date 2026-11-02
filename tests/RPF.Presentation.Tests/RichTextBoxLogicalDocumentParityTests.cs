// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies native WPF logical ownership and lookup through editor documents.</summary>
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class RichTextBoxLogicalDocumentParityTests
{
    /// <summary>The sample text shared by document probes.</summary>
    private const string SampleText = "text";

    /// <summary>The editor resource key.</summary>
    private const string ResourceKey = "host-resource";

    /// <summary>The editor name-scope registration.</summary>
    private const string RegisteredName = "hostName";

    /// <summary>The inherited font size before transfer.</summary>
    private const double InitialFontSize = 29;

    /// <summary>The inherited font size after transfer.</summary>
    private const double TransferredFontSize = 31;

    /// <summary>Checks the logical-child override retains native oblivious nullable metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LogicalChildrenHasNativeNullability()
    {
        var property = typeof(RichTextBox).GetProperty("LogicalChildren", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
        await Assert.That(new NullabilityInfoContext().Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Checks constructor and default document are logical children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorAndDefaultDocumentAreLogicalChildren()
    {
        var explicitDocument = new FlowDocument(new Paragraph(new Run(SampleText)));
        var editor = new RichTextBox(explicitDocument);
        var defaultEditor = new RichTextBox();
        var defaultDocument = defaultEditor.Document;
        await Assert.That(explicitDocument.Parent).IsSameReferenceAs(editor);
        await Assert.That(LogicalTreeHelper.GetParent(explicitDocument)).IsSameReferenceAs(editor);
        await Assert.That(Children(editor).Length).IsEqualTo(1);
        await Assert.That(Children(editor)[0]).IsSameReferenceAs(explicitDocument);
        await Assert.That(defaultDocument.Parent).IsSameReferenceAs(defaultEditor);
        await Assert.That(Children(defaultEditor)[0]).IsSameReferenceAs(defaultDocument);
    }

    /// <summary>Checks resource and name lookup traverse editor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceAndNameLookupTraverseEditor()
    {
        var run = new Run(SampleText);
        var document = new FlowDocument(new Paragraph(run));
        var editor = new RichTextBox(document);
        var resource = new object();
        var registered = new object();
        editor.Resources[ResourceKey] = resource;
        NameScope.SetNameScope(editor, new NameScope());
        editor.RegisterName(RegisteredName, registered);
        await Assert.That(document.FindResource(ResourceKey)).IsSameReferenceAs(resource);
        await Assert.That(run.FindResource(ResourceKey)).IsSameReferenceAs(resource);
        await Assert.That(document.FindName(RegisteredName)).IsSameReferenceAs(registered);
        await Assert.That(run.FindName(RegisteredName)).IsSameReferenceAs(registered);
    }

    /// <summary>Checks replacement and transfer change logical ownership and inheritance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementAndTransferChangeLogicalOwnershipAndInheritance()
    {
        var run = new Run(SampleText);
        var old = new FlowDocument(new Paragraph(run));
        var context = new object();
        var editor = new RichTextBox(old)
        {
            DataContext = context,
            FontSize = InitialFontSize,
        };
        var next = new FlowDocument();
        var attached = ReferenceEquals(run.DataContext, context);
        var attachedFontSize = run.FontSize;
        editor.Document = next;
        var detached = old.Parent is null && run.DataContext is null;
        var context2 = new object();
        var receiver = new RichTextBox(old)
        {
            DataContext = context2,
            FontSize = TransferredFontSize,
        };
        await Assert.That(attached).IsTrue();
        await Assert.That(attachedFontSize).IsEqualTo(InitialFontSize);
        await Assert.That(detached).IsTrue();
        await Assert.That(next.Parent).IsSameReferenceAs(editor);
        await Assert.That(Children(editor).Length).IsEqualTo(1);
        await Assert.That(Children(editor)[0]).IsSameReferenceAs(next);
        await Assert.That(old.Parent).IsSameReferenceAs(receiver);
        await Assert.That(run.DataContext).IsSameReferenceAs(context2);
        await Assert.That(run.FontSize).IsEqualTo(TransferredFontSize);
    }

    /// <summary>Checks text changed sees committed logical tree and can transfer old document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextChangedSeesCommittedLogicalTreeAndCanTransferOldDocument()
    {
        var editor = new RichTextBox();
        var old = editor.Document;
        var next = new FlowDocument();
        RichTextBox? receiver = null;
        var committed = false;
        editor.TextChanged += (_, _) =>
        {
            var children = Children(editor);
            committed = ReferenceEquals(next.Parent, editor) && old.Parent is null && children.Length == 1 && ReferenceEquals(children[0], next);
            receiver = new(old);
        };
        editor.Document = next;
        await Assert.That(committed).IsTrue();
        await Assert.That(old.Parent).IsSameReferenceAs(receiver);
        await Assert.That(next.Parent).IsSameReferenceAs(editor);
    }

    /// <summary>Checks throwing text changed preserves committed logical tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingTextChangedPreservesCommittedLogicalTree()
    {
        var editor = new RichTextBox();
        var old = editor.Document;
        var next = new FlowDocument();
        var expected = new InvalidOperationException("callback");
        editor.TextChanged += (_, _) => throw expected;
        var failure = Capture(() => editor.Document = next);
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(old.Parent).IsNull();
        await Assert.That(next.Parent).IsSameReferenceAs(editor);
        var children = Children(editor);
        await Assert.That(children.Length).IsEqualTo(1);
        await Assert.That(children[0]).IsSameReferenceAs(next);
    }

    /// <summary>Checks transfer moves resource and name lookup while nearer scope stops lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransferMovesResourceAndNameLookupWhileNearerScopeStopsLookup()
    {
        var run = new Run(SampleText);
        var document = new FlowDocument(new Paragraph(run));
        var first = new RichTextBox(document);
        var second = new RichTextBox();
        var firstValue = new object();
        var secondValue = new object();
        first.Resources[ResourceKey] = firstValue;
        second.Resources[ResourceKey] = secondValue;
        NameScope.SetNameScope(first, new NameScope());
        NameScope.SetNameScope(second, new NameScope());
        first.RegisterName(RegisteredName, firstValue);
        second.RegisterName(RegisteredName, secondValue);
        var originalName = run.FindName(RegisteredName);
        var originalResource = run.FindResource(ResourceKey);
        first.Document = new();
        var detachedName = run.FindName(RegisteredName);
        var detachedResource = run.TryFindResource(ResourceKey);
        second.Document = document;
        var movedName = run.FindName(RegisteredName);
        var movedResource = run.FindResource(ResourceKey);
        var documentScope = new NameScope();
        NameScope.SetNameScope(document, documentScope);
        await Assert.That(originalName).IsSameReferenceAs(firstValue);
        await Assert.That(originalResource).IsSameReferenceAs(firstValue);
        await Assert.That(detachedName).IsNull();
        await Assert.That(detachedResource).IsNull();
        await Assert.That(movedName).IsSameReferenceAs(secondValue);
        await Assert.That(movedResource).IsSameReferenceAs(secondValue);
        await Assert.That(run.FindName(RegisteredName)).IsNull();
    }

    /// <summary>An inherited detachment callback leaves the nested document parent when the outer assignment resumes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritedDetachmentReentryRetainsNativeNestedParent()
    {
        var old = new FlowDocument();
        var editor = new RichTextBox(old) { DataContext = new() };
        var next = new FlowDocument();
        var nested = new FlowDocument();
        var entered = false;
        old.DataContextChanged += (_, args) =>
        {
            if (args.NewValue is not null || entered)
            {
                return;
            }

            entered = true;
            editor.Document = nested;
        };
        editor.Document = next;
        await Assert.That(entered).IsTrue();
        await Assert.That(editor.Document).IsSameReferenceAs(next);
        await Assert.That(old.Parent).IsNull();
        await Assert.That(next.Parent).IsSameReferenceAs(editor);
        await Assert.That(nested.Parent).IsSameReferenceAs(editor);
        var children = Children(editor);
        await Assert.That(children.Length).IsEqualTo(1);
        await Assert.That(children[0]).IsSameReferenceAs(next);
        var changes = new List<UndoAction>();
        editor.TextChanged += (_, args) => changes.Add(args.UndoAction);
        nested.Blocks.Add(new Paragraph(new Run("nested mutation")));
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0]).IsEqualTo(UndoAction.Clear);
        await Assert.That(editor.CanUndo).IsFalse();
        await Assert.That(editor.Selection.Text).IsEqualTo(string.Empty);
        await Assert.That(editor.Document).IsSameReferenceAs(next);
        await Assert.That(Capture(() => _ = new RichTextBox(next))?.GetType()).IsEqualTo(typeof(ArgumentException));
        var replacement = new FlowDocument();
        editor.Document = replacement;
        changes.Clear();
        nested.Blocks.Add(new Paragraph(new Run("later nested mutation")));
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0]).IsEqualTo(UndoAction.Clear);
        await Assert.That(editor.CanUndo).IsFalse();
        await Assert.That(editor.Selection.Text).IsEqualTo(string.Empty);
        await Assert.That(editor.Document).IsSameReferenceAs(replacement);
        await Assert.That(Capture(() => _ = new RichTextBox(nested))?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(Capture(() => _ = new RichTextBox(replacement))?.GetType()).IsEqualTo(typeof(ArgumentException));
    }

    /// <summary>Copies the public logical children.</summary>
    /// <param name="value">The logical owner.</param>
    /// <returns>The current children.</returns>
    private static object[] Children(DependencyObject value)
    {
        var result = new List<object>();
        foreach (var child in LogicalTreeHelper.GetChildren(value))
        {
            result.Add(child);
        }

        return result.ToArray();
    }

    /// <summary>Captures callback failure for assertion after the native operation.</summary>
    /// <param name="action">The operation to observe.</param>
    /// <returns>The observed exception.</returns>
    private static Exception? Capture(Action action)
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
}
