// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the real nonvisual context prerequisite through content ownership.</summary>
public sealed partial class ContentControlLogicalOwnershipTests
{
    /// <summary>Materialized contexts in a preassembled document subtree follow its actual content owner.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task PreassembledSpanAndRunRefreshTheirCachedContextsThroughContentOwnership()
    {
        var run = new Run("cached document context");
        var span = new Span(run);
        span.CoerceValue(FrameworkContentElement.DataContextProperty);
        run.CoerceValue(FrameworkContentElement.DataContextProperty);
        var observed = new ContextObserver();
        using var subscription = run.ObserveValue(FrameworkContentElement.DataContextProperty).Subscribe(observed);
        var owner = new ObservedContent();
        var first = new object();
        var next = new object();
        owner.DataContext = first;
        owner.Content = span;
        var attachedBeforeRead = ReferenceEquals(observed.Values[^1], first);
        var attached = ReferenceEquals(span.Parent, owner) && ReferenceEquals(run.Parent, span) && ReferenceEquals(run.DataContext, first);
        owner.DataContext = next;
        var updatedBeforeRead = ReferenceEquals(observed.Values[^1], next);
        var current = ReferenceEquals(span.DataContext, next) && ReferenceEquals(run.DataContext, next);
        owner.Content = null;
        var removedBeforeRead = observed.Values[^1] is null;
        var removed = span.Parent is null && ReferenceEquals(run.Parent, span) && span.DataContext is null && run.DataContext is null;
        await Assert.That(attachedBeforeRead && attached).IsTrue();
        await Assert.That(updatedBeforeRead && current).IsTrue();
        await Assert.That(removedBeforeRead && removed).IsTrue();
    }

    /// <summary>A throwing typed event that reparents content cannot restore the stale outer context or parent.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task TypedContextEventReentryKeepsTheNewOwnerAndOriginalFailure()
    {
        var firstContext = new object();
        var nextContext = new object();
        var first = new ObservedContent { DataContext = firstContext };
        var next = new ObservedContent { DataContext = nextContext };
        var child = new ContentNode();
        child.CoerceValue(FrameworkContentElement.DataContextProperty);
        var payloads = new List<DependencyPropertyChangedEventArgs>();
        var entered = new Counter();
        var expected = new InvalidOperationException("typed context reentry");
        child.DataContextChanged += (_, args) =>
        {
            payloads.Add(args);
            if (entered.Value != 0 || !ReferenceEquals(args.NewValue, firstContext))
            {
                return;
            }

            entered.Value++;
            first.Content = null;
            next.Content = child;
            ThrowFailure(expected);
        };
        var actual = Capture(() => first.Content = child);
        var current = first.Content is null && ReferenceEquals(next.Content, child) && ReferenceEquals(child.Parent, next);
        var context = ReferenceEquals(child.DataContext, nextContext) && IsContextChange(payloads[^1], null, nextContext);
        var membership = first.Read().Length == 0 && IsSingle(next.Read(), child);
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(current && context && membership && entered.Value == 1).IsTrue();
    }

    /// <summary>The editor preserves receiver defaults, then refreshes explicit context through clear and document replacement.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task EditorOwnerContextRefreshesMaterializedDocumentRunsAndReleasesTheOldDocument()
    {
        var run = new Run("old document");
        var document = new FlowDocument(new Paragraph(new Span(run)));
        document.CoerceValue(FrameworkContentElement.DataContextProperty);
        run.CoerceValue(FrameworkContentElement.DataContextProperty);
        var observed = new ContextObserver();
        using var subscription = run.ObserveValue(FrameworkContentElement.DataContextProperty).Subscribe(observed);
        var payloads = new List<DependencyPropertyChangedEventArgs>();
        run.DataContextChanged += (_, args) => payloads.Add(args);
        var next = new object();
        var local = new object();
        var hidden = new object();
        var editor = new ConstructorContextEditor(document);
        var attachedBeforeRead = observed.Values[^1] is null;
        var editorDefaultRetained = ReferenceEquals(editor.DataContext, ConstructorContextEditor.InitialContext);
        editor.DataContext = next;
        var updatedBeforeRead = ReferenceEquals(observed.Values[^1], next);
        var typedUpdate = IsContextChange(payloads[^1], null, next);
        run.DataContext = local;
        editor.DataContext = hidden;
        var localRetained = ReferenceEquals(run.DataContext, local);
        run.ClearValue(FrameworkContentElement.DataContextProperty);
        var clearedBeforeRead = ReferenceEquals(observed.Values[^1], hidden);
        var nextRun = new Run("new document");
        var nextDocument = new FlowDocument(new Paragraph(nextRun));
        nextRun.CoerceValue(FrameworkContentElement.DataContextProperty);
        var nextObserved = new ContextObserver();
        using var nextSubscription = nextRun.ObserveValue(FrameworkContentElement.DataContextProperty).Subscribe(nextObserved);
        editor.Document = nextDocument;
        var oldRemovedBeforeRead = observed.Values[^1] is null;
        var newAttachedBeforeRead = ReferenceEquals(nextObserved.Values[^1], hidden);
        var logicalParent = document.Parent is null && ReferenceEquals(nextDocument.Parent, editor);
        var final = run.DataContext is null && ReferenceEquals(nextRun.DataContext, hidden);
        await Assert.That(attachedBeforeRead && updatedBeforeRead).IsTrue();
        await Assert.That(editorDefaultRetained).IsTrue();
        await Assert.That(typedUpdate).IsTrue();
        await Assert.That(localRetained && clearedBeforeRead).IsTrue();
        await Assert.That(oldRemovedBeforeRead && newAttachedBeforeRead).IsTrue();
        await Assert.That(logicalParent && final).IsTrue();
    }

    /// <summary>Exposes constructor-time context without a setter or Document getter establishing the route later.</summary>
    private sealed class ConstructorContextEditor : RichTextBox
    {
        /// <summary>The independently selected default effective context for this derived editor.</summary>
        internal static readonly object InitialContext = new();

        /// <summary>Initializes the real inherited metadata before the editor's base constructor runs.</summary>
        static ConstructorContextEditor() => DataContextProperty.OverrideMetadata(
            typeof(ConstructorContextEditor),
            new FrameworkPropertyMetadata(InitialContext, FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>Initializes a new instance of the <see cref="ConstructorContextEditor"/> class.</summary>
        /// <param name="document">The actual preassembled document.</param>
        internal ConstructorContextEditor(FlowDocument document)
            : base(document)
        {
        }
    }
}
