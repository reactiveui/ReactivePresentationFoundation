// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Uses actual document and embedded visual ownership rather than scalar route models.</summary>
public sealed partial class ForcedEnabledWalkTests
{
    /// <summary>The document text retained across enabled parent changes.</summary>
    private const string RetainedText = "retained";

    /// <summary>Leaves unchanged enabled content descendants unobserved when logical ownership commits.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task AttachingUnchangedEnabledContentDoesNotEnumerateChildrenOrMaterializeRunText()
    {
        var parent = new ContentAttachHost();
        var child = new ObservedContentHost();
        var run = new TextReadRun();
        child.Inlines.Add(run);
        var enumerationsBefore = child.Enumerations;
        var readsBefore = run.TextReads;
        parent.Add(child);
        var enumerations = child.Enumerations - enumerationsBefore;
        var reads = run.TextReads - readsBefore;
        var committedParent = child.Parent;
        var enabled = child.IsEnabled;
        await Assert.That(enumerations).IsEqualTo(0);
        await Assert.That(reads).IsEqualTo(0);
        await Assert.That(committedParent).IsSameReferenceAs(parent);
        await Assert.That(enabled).IsTrue();
    }

    /// <summary>Constrains an embedded framework child through real logical content ownership.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task LogicalContentParentConstrainsItsEmbeddedFrameworkChildBeforeVisualFallback()
    {
        var root = new TextBlock();
        var child = new FrameworkElement { IsEnabled = true };
        var container = new InlineUIContainer(child);
        root.Inlines.Add(container);
        var visual = new VisualHost();
        visual.Add(child);
        root.IsEnabled = false;
        var forced = child.IsEnabled;
        root.IsEnabled = true;
        var restored = child.IsEnabled;
        visual.IsEnabled = false;
        var contentPriority = child.IsEnabled;
        var parent = child.Parent;
        var raw = child.ReadLocalValue(UIElement.IsEnabledProperty);
        await Assert.That(forced).IsFalse();
        await Assert.That(restored).IsTrue();
        await Assert.That(contentPriority).IsTrue();
        await Assert.That(parent).IsSameReferenceAs(container);
        await Assert.That((bool)raw).IsTrue();
    }

    /// <summary>Retires captured logical membership after real detach and reattachment.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task RealLogicalDetachReattachRetiresTheOldSameParentMembership()
    {
        var root = new TextBlock();
        var first = new Run("first");
        var span = new Span();
        var second = new EvaluatedRun();
        span.Inlines.Add(second);
        root.Inlines.Add(first);
        root.Inlines.Add(span);
        var before = second.Evaluations;
        first.IsEnabledChanged += (_, _) =>
        {
            _ = root.Inlines.Remove(span);
            root.Inlines.Add(span);
        };
        root.IsEnabled = false;
        var count = second.Evaluations - before;
        var value = second.IsEnabled;
        var parent = span.Parent;

        // Removal from a disabled owner leaves the still-enabled span unchanged. Only
        // reattachment changes it to false and propagates to the retained run once.
        await Assert.That(count).IsEqualTo(OneEvaluation);
        await Assert.That(value).IsFalse();
        await Assert.That(parent).IsSameReferenceAs(root);
    }

    /// <summary>Skips the derived content core for false requests and disabled parents.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task RequestedFalseAndDisabledParentDoNotInvokeTheContentDerivedCore()
    {
        var root = new TextBlock { IsEnabled = false };
        var run = new CoreRun { IsEnabled = true };
        root.Inlines.Add(run);
        var before = run.CoreCalls;
        run.Failure = new InvalidOperationException("must skip native core");
        var firstFailure = CaptureFailure(() => run.CoerceValue(UIElement.IsEnabledProperty));
        var afterParent = run.CoreCalls;
        var secondFailure = CaptureFailure(() => run.IsEnabled = false);
        var afterFalse = run.CoreCalls;
        var value = run.IsEnabled;
        await Assert.That(firstFailure).IsNull();
        await Assert.That(secondFailure).IsNull();
        await Assert.That(afterParent).IsEqualTo(before);
        await Assert.That(afterFalse).IsEqualTo(before);
        await Assert.That(value).IsFalse();
    }

    /// <summary>Stops reenabling before a throwing real content core accepts its node.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task ThrowingRealContentCoreStopsTheReenableWalkBeforeItsOwnAcceptance()
    {
        var root = new TextBlock();
        var first = new CoreRun();
        var later = new Run("later");
        root.Inlines.Add(first);
        root.Inlines.Add(later);
        root.IsEnabled = false;
        var failure = new InvalidOperationException("content core failed");
        first.Failure = failure;
        var thrown = CaptureFailure(() => root.IsEnabled = true);
        first.Failure = null;
        var rootValue = root.IsEnabled;
        var firstValue = first.IsEnabled;
        var laterValue = later.IsEnabled;
        await Assert.That(thrown).IsSameReferenceAs(failure);
        await Assert.That(rootValue).IsTrue();
        await Assert.That(firstValue).IsFalse();
        await Assert.That(laterValue).IsFalse();
    }

    /// <summary>Retains current values while parent enabled constraints change.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task CurrentValueIsPreservedWhileTheParentConstraintComesAndGoes()
    {
        var parent = new VisualHost();
        var child = new UIElement();
        parent.Add(child);
        child.SetCurrentValue(UIElement.IsEnabledProperty, false);
        parent.IsEnabled = false;
        parent.IsEnabled = true;
        var retainedFalse = child.IsEnabled;
        child.SetCurrentValue(UIElement.IsEnabledProperty, true);
        var localBefore = child.ReadLocalValue(UIElement.IsEnabledProperty);
        parent.IsEnabled = false;
        var forced = child.IsEnabled;
        parent.IsEnabled = true;
        var retainedTrue = child.IsEnabled;
        var local = child.ReadLocalValue(UIElement.IsEnabledProperty);
        await Assert.That(retainedFalse).IsFalse();
        await Assert.That(forced).IsFalse();
        await Assert.That(retainedTrue).IsTrue();
        await Assert.That(local).IsEqualTo(localBefore);
    }

    /// <summary>Refreshes content and its retained descendants through protected logical owner APIs.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task FrameworkContentLogicalAttachmentAndDetachmentRefreshRetainedRun()
    {
        var owner = new ContentLogicalHost { IsEnabled = false };
        var span = new Span();
        var run = new Run(RetainedText) { IsEnabled = true };
        span.Inlines.Add(run);
        owner.Add(span);
        var attachedParent = span.Parent;
        var attachedSpan = span.IsEnabled;
        var attachedRun = run.IsEnabled;
        owner.Remove(span);
        var detachedParent = span.Parent;
        var detachedSpan = span.IsEnabled;
        var detachedRun = run.IsEnabled;
        var local = run.ReadLocalValue(UIElement.IsEnabledProperty);
        await Assert.That(attachedParent).IsSameReferenceAs(owner);
        await Assert.That(attachedSpan).IsFalse();
        await Assert.That(attachedRun).IsFalse();
        await Assert.That(detachedParent).IsNull();
        await Assert.That(detachedSpan).IsTrue();
        await Assert.That(detachedRun).IsTrue();
        await Assert.That((bool)local).IsTrue();
    }

    /// <summary>Refreshes an embedded framework element through a content owner's logical APIs.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task FrameworkContentLogicalAttachmentAndDetachmentRefreshFrameworkElement()
    {
        var owner = new ContentLogicalHost { IsEnabled = false };
        var child = new FrameworkElement { IsEnabled = true };
        owner.Add(child);
        var attachedParent = child.Parent;
        var attached = child.IsEnabled;
        owner.Remove(child);
        var detachedParent = child.Parent;
        var detached = child.IsEnabled;
        var local = child.ReadLocalValue(UIElement.IsEnabledProperty);
        await Assert.That(attachedParent).IsSameReferenceAs(owner);
        await Assert.That(attached).IsFalse();
        await Assert.That(detachedParent).IsNull();
        await Assert.That(detached).IsTrue();
        await Assert.That((bool)local).IsTrue();
    }

    /// <summary>Reparents retained document content when clear-formatting removes a disabled shell.</summary>
    /// <param name="documentEnabled">The enabled constraint supplied by the enclosing document.</param>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearAllPropertiesRefreshesRunAfterRemovingDisabledFormattingShell(bool documentEnabled)
    {
        var run = new ArmedRun { Text = RetainedText };
        var span = new Bold(run) { IsEnabled = false };
        var paragraph = new Paragraph(span);
        var document = new FlowDocument(paragraph) { IsEnabled = documentEnabled };
        var before = run.IsEnabled;
        new TextRange(span.ContentStart, span.ContentEnd).ClearAllProperties();
        var parent = run.Parent;
        var shellParent = span.Parent;
        var enabled = run.IsEnabled;
        var local = run.ReadLocalValue(UIElement.IsEnabledProperty);
        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;
        await Assert.That(before).IsFalse();
        await Assert.That(parent).IsSameReferenceAs(paragraph);
        await Assert.That(shellParent).IsNull();
        await Assert.That(enabled).IsEqualTo(documentEnabled);
        await Assert.That(local).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(text).Contains(RetainedText);
    }

    /// <summary>Retains a removed false gate while rejecting an obsolete transfer after a parent ABA.</summary>
    /// <param name="replaceOwnership">Whether the new parent getter removes and reattaches the run.</param>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearAllPropertiesRetainsRemovedGateOnlyForCurrentAtomicTransfer(bool replaceOwnership)
    {
        var run = new ArmedRun { Text = RetainedText };
        var span = new Bold(run) { IsEnabled = false };
        var paragraph = new EnabledGateParagraph();
        paragraph.Inlines.Add(span);
        var document = new FlowDocument(paragraph);
        var before = run.Evaluations;
        var reentered = false;
        paragraph.BeforeEnabledRead = () =>
        {
            if (!ReferenceEquals(run.Parent, paragraph))
            {
                return;
            }

            paragraph.BeforeEnabledRead = null;
            reentered = true;
            span.IsEnabled = true;
            if (!replaceOwnership)
            {
                return;
            }

            _ = paragraph.Inlines.Remove(run);
            paragraph.Inlines.Add(run);
            run.IsEnabled = true;
        };
        new TextRange(span.ContentStart, span.ContentEnd).ClearAllProperties();
        var calls = run.Evaluations - before;
        var enabled = run.IsEnabled;
        var parent = run.Parent;
        var shellParent = span.Parent;
        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;
        await Assert.That(reentered).IsTrue();
        await Assert.That(calls).IsEqualTo(OneEvaluation);
        await Assert.That(enabled).IsTrue();
        await Assert.That(parent).IsSameReferenceAs(paragraph);
        await Assert.That(shellParent).IsNull();
        await Assert.That(text).Contains(RetainedText);
    }

    /// <summary>Preserves the native false-only gates when an atomic transfer has enabled owners.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task ClearAllPropertiesWithEnabledOwnersDoesNotEvaluateRetainedRun()
    {
        var run = new ArmedRun { Text = RetainedText };
        var span = new Bold(run);
        var paragraph = new Paragraph(span);
        var document = new FlowDocument(paragraph);
        var before = run.Evaluations;
        run.Failure = new InvalidOperationException("enabled transfer gates must not evaluate content");
        var failure = CaptureFailure(() => new TextRange(span.ContentStart, span.ContentEnd).ClearAllProperties());
        var calls = run.Evaluations - before;
        run.Failure = null;
        var parent = run.Parent;
        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;
        await Assert.That(failure).IsNull();
        await Assert.That(calls).IsEqualTo(NoEvaluations);
        await Assert.That(parent).IsSameReferenceAs(paragraph);
        await Assert.That(text).Contains(RetainedText);
    }

    /// <summary>Exposes application reentry at the new owner's native enabled synchronization gate.</summary>
    private sealed class EnabledGateParagraph : Paragraph
    {
        /// <summary>Gets or sets the callback invoked before an enabled gate read.</summary>
        public Action? BeforeEnabledRead { get; set; }

        /// <inheritdoc/>
        protected override object GetValueCore(DependencyProperty dp)
        {
            if (ReferenceEquals(dp, IsEnabledProperty))
            {
                BeforeEnabledRead?.Invoke();
            }

            return base.GetValueCore(dp);
        }
    }

    /// <summary>Retains logical storage before publishing protected content-owner changes.</summary>
    private sealed class ContentLogicalHost : FrameworkContentElement
    {
        /// <summary>Stores the actual retained logical children.</summary>
        private readonly List<object> _children = [];

        /// <inheritdoc/>
        protected override IEnumerator LogicalChildren => _children.GetEnumerator();

        /// <summary>Commits derived storage before attaching logical ownership.</summary>
        /// <param name="child">The child to attach.</param>
        public void Add(object child)
        {
            _children.Add(child);
            AddLogicalChild(child);
        }

        /// <summary>Commits derived storage before detaching logical ownership.</summary>
        /// <param name="child">The child to detach.</param>
        public void Remove(object child)
        {
            _ = _children.Remove(child);
            RemoveLogicalChild(child);
        }
    }

    /// <summary>Exposes the actual framework logical attachment operation for content.</summary>
    private sealed class ContentAttachHost : FrameworkElement
    {
        /// <summary>Attaches a logical content child.</summary>
        /// <param name="child">The content child to attach.</param>
        public void Add(FrameworkContentElement child) => AddLogicalChild(child);
    }

    /// <summary>Records requests for a real span's logical children.</summary>
    private sealed class ObservedContentHost : Span
    {
        /// <summary>Gets the number of logical child enumeration requests.</summary>
        public int Enumerations { get; private set; }

        /// <inheritdoc/>
        protected override IEnumerator LogicalChildren
        {
            get
            {
                Enumerations++;
                return base.LogicalChildren;
            }
        }
    }

    /// <summary>Records effective text reads that would materialize a run's logical text child.</summary>
    private sealed class TextReadRun : Run
    {
        /// <summary>Gets the number of effective text reads.</summary>
        public int TextReads { get; private set; }

        /// <inheritdoc/>
#nullable disable annotations
        protected override object GetValueCore(DependencyProperty dp)
#nullable restore annotations
        {
            if (ReferenceEquals(dp, TextProperty))
            {
                TextReads++;
            }

            return base.GetValueCore(dp);
        }
    }

    /// <summary>Records real document enabled evaluations.</summary>
    private sealed class EvaluatedRun : Run
    {
        /// <summary>Gets the number of enabled evaluations.</summary>
        public int Evaluations { get; private set; }

        /// <inheritdoc/>
        protected override object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue)
        {
            if (ReferenceEquals(dependencyProperty, IsEnabledProperty))
            {
                Evaluations++;
            }

            return base.EvaluateEffectiveValue(dependencyProperty, baseValue);
        }
    }

    /// <summary>Records and optionally rejects derived document core evaluation.</summary>
    private sealed class CoreRun : Run
    {
        /// <summary>Gets the number of derived core calls.</summary>
        public int CoreCalls { get; private set; }

        /// <summary>Gets or sets the failure thrown by the core.</summary>
        public Exception? Failure { get; set; }

        /// <inheritdoc/>
        protected override bool IsEnabledCore
        {
            get
            {
                CoreCalls++;
                if (Failure is { } failure)
                {
                    throw failure;
                }

                return base.IsEnabledCore;
            }
        }
    }
}
