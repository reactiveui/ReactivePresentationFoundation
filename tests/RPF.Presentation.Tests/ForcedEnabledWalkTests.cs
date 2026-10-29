// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Exercises actual retained visual and document routes and accepted enabled sources.</summary>
[NotInParallel]
public sealed partial class ForcedEnabledWalkTests
{
    /// <summary>Represents an intentionally unvisited enabled evaluator.</summary>
    private const int NoEvaluations = 0;

    /// <summary>Represents exactly one enabled evaluator visit.</summary>
    private const int OneEvaluation = 1;

    /// <summary>Preserves the native enabled metadata class without ordinary inheritance.</summary>
    /// <returns>The asynchronous metadata assertions.</returns>
    [Test]
    public async Task EnabledMetadataMatchesNativeClass()
    {
        var metadata = UIElement.IsEnabledProperty.GetMetadata(typeof(UIElement));
        await Assert.That(metadata.GetType()).IsEqualTo(typeof(UIPropertyMetadata));
        await Assert.That((bool)metadata.DefaultValue).IsTrue();
    }

    /// <summary>Delivers node events before descendants while retaining both local requests.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task NodeEventsPrecedeDescendantsAndKeepBothLocalRequests()
    {
        var root = new VisualHost();
        var middle = new VisualHost { IsEnabled = true };
        var yes = new UIElement { IsEnabled = true };
        var no = new UIElement { IsEnabled = false };
        root.Add(middle);
        middle.Add(yes);
        middle.Add(no);
        List<string> order = [];
        root.IsEnabledChanged += (_, _) => order.Add($"root:{root.GetValue(UIElement.IsEnabledProperty)}");
        middle.IsEnabledChanged += (_, _) => order.Add($"middle:{middle.GetValue(UIElement.IsEnabledProperty)}");
        yes.IsEnabledChanged += (_, _) => order.Add($"leaf:{yes.GetValue(UIElement.IsEnabledProperty)}");
        root.IsEnabled = false;
        var forced = yes.IsEnabled;
        var raw = yes.ReadLocalValue(UIElement.IsEnabledProperty);
        root.IsEnabled = true;
        var actual = string.Join(",", order);
        var yesValue = yes.IsEnabled;
        var noValue = no.IsEnabled;
        var noRaw = no.ReadLocalValue(UIElement.IsEnabledProperty);
        await Assert.That(actual).IsEqualTo("root:False,middle:False,leaf:False,root:True,middle:True,leaf:True");
        await Assert.That(forced).IsFalse();
        await Assert.That((bool)raw).IsTrue();
        await Assert.That(yesValue).IsTrue();
        await Assert.That(noValue).IsFalse();
        await Assert.That((bool)noRaw).IsFalse();
    }

    /// <summary>Refreshes real retained document descendants after reparenting.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task RealTextBlockSpanAndRunPropagateAndRefreshOnReparent()
    {
        var enabled = new TextBlock();
        var disabled = new TextBlock { IsEnabled = false };
        var span = new Span { IsEnabled = true };
        var run = new Run("kept") { IsEnabled = true };
        span.Inlines.Add(run);
        enabled.Inlines.Add(span);
        _ = enabled.Inlines.Remove(span);
        disabled.Inlines.Add(span);
        var forcedSpan = span.IsEnabled;
        var forcedRun = run.GetValue(UIElement.IsEnabledProperty);
        List<string> events = [];
        disabled.IsEnabledChanged += (_, _) => events.Add("block");
        span.IsEnabledChanged += (_, _) => events.Add("span");
        run.IsEnabledChanged += (_, _) => events.Add("run");
        disabled.IsEnabled = true;
        var observed = string.Join(",", events);
        var finalSpan = span.IsEnabled;
        var finalRun = run.IsEnabled;
        var raw = run.ReadLocalValue(UIElement.IsEnabledProperty);
        await Assert.That(forcedSpan).IsFalse();
        await Assert.That((bool)forcedRun!).IsFalse();
        await Assert.That(observed).IsEqualTo("block,span,run");
        await Assert.That(finalSpan).IsTrue();
        await Assert.That(finalRun).IsTrue();
        await Assert.That((bool)raw).IsTrue();
    }

    /// <summary>Refreshes ordinary visual descendants through raw container bridges.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task RawContainerVisualReparentRefreshesOrdinaryUiElementsAndTheirDescendants()
    {
        var enabled = new VisualHost();
        var disabled = new VisualHost { IsEnabled = false };
        var bridge = new ContainerVisual();
        var inner = new ContainerVisual();
        var child = new VisualHost { IsEnabled = true };
        var leaf = new UIElement { IsEnabled = true };
        child.Add(leaf);
        _ = inner.Children.Add(child);
        _ = bridge.Children.Add(inner);
        enabled.Add(bridge);
        enabled.Remove(bridge);
        disabled.Add(bridge);
        var first = child.IsEnabled;
        var second = leaf.IsEnabled;
        disabled.Remove(bridge);
        enabled.Add(bridge);
        var restored = child.IsEnabled && leaf.IsEnabled;
        var raw = leaf.ReadLocalValue(UIElement.IsEnabledProperty);
        await Assert.That(first).IsFalse();
        await Assert.That(second).IsFalse();
        await Assert.That(restored).IsTrue();
        await Assert.That((bool)raw).IsTrue();
    }

    /// <summary>Rejects stale bridge revisions even when parent identities are restored.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task EveryRawBridgeRevisionRejectsDetachReattachToTheSameParent()
    {
        const int ExpectedEvaluations = 2;
        var root = new VisualHost();
        var first = new UIElement();
        var outer = new ContainerVisual();
        var inner = new ContainerVisual();
        var second = new EvaluatedHost();
        _ = inner.Children.Add(second);
        _ = outer.Children.Add(inner);
        root.Add(first);
        root.Add(outer);
        var before = second.Evaluations;
        first.IsEnabledChanged += (_, _) =>
        {
            // The leaf and direct-parent identities finish unchanged; only the raw bridge revision proves staleness.
            outer.Children.Remove(inner);
            _ = outer.Children.Add(inner);
        };
        root.IsEnabled = false;
        var calls = second.Evaluations - before;
        var value = second.IsEnabled;
        await Assert.That(calls).IsEqualTo(ExpectedEvaluations);
        await Assert.That(value).IsFalse();
    }

    /// <summary>Applies native content-parent priority and plain content-parent distinctions.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task ContentParentPriorityAndPlainContentOperationsDistinctionMatchNativeSelection()
    {
        var content = new FrameworkContentElement { IsEnabled = false };
        var child = new ContentParentVisual(content);
        var visual = new VisualHost();
        visual.Add(child);
        var beforeCoercion = child.IsEnabled;
        child.CoerceValue(UIElement.IsEnabledProperty);
        var contentWins = child.IsEnabled;
        var plain = new ContentElement { IsEnabled = true };
        ContentOperations.SetParent(plain, content);
        plain.CoerceValue(UIElement.IsEnabledProperty);
        var plainValue = plain.IsEnabled;
        var logical = new LogicalHost { IsEnabled = false };
        var ordinary = new FrameworkElement { IsEnabled = true };
        logical.Add(ordinary);
        visual.Add(ordinary);
        var ordinaryValue = ordinary.IsEnabled;
        visual.IsEnabled = false;
        var visualWins = ordinary.IsEnabled;
        await Assert.That(beforeCoercion).IsTrue();
        await Assert.That(contentWins).IsFalse();
        await Assert.That(plainValue).IsTrue();
        await Assert.That(ordinaryValue).IsTrue();
        await Assert.That(visualWins).IsFalse();
    }

    /// <summary>Preserves the actual binding and accepts its latest source after reenabling.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task RealBindingSurvivesForceAndLatestSourceWinsAfterReenable()
    {
        var source = new UIElement();
        var parent = new VisualHost();
        var child = new UIElement();
        var expression = BindingOperations.SetBinding(
            child,
            UIElement.IsEnabledProperty,
            new Binding(nameof(UIElement.IsEnabled)) { Source = source, Mode = BindingMode.OneWay });
        parent.Add(child);
        parent.IsEnabled = false;
        source.IsEnabled = false;
        source.IsEnabled = true;
        var forced = child.IsEnabled;
        parent.IsEnabled = true;
        var restored = child.IsEnabled;
        var raw = child.ReadLocalValue(UIElement.IsEnabledProperty);
        source.IsEnabled = false;
        var latest = child.IsEnabled;
        BindingOperations.ClearBinding(child, UIElement.IsEnabledProperty);
        await Assert.That(forced).IsFalse();
        await Assert.That(restored).IsTrue();
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(latest).IsFalse();
    }

    /// <summary>Retires captured sibling expansion after equal root binding replacement.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task EqualRootBindingReplacementRetiresTheCapturedSiblingWalk()
    {
        var source = new UIElement();
        var replacement = new UIElement { IsEnabled = false };
        var root = new VisualHost();
        var first = new UIElement();
        var second = new EvaluatedHost();
        root.Add(first);
        root.Add(second);
        _ = BindingOperations.SetBinding(
            root,
            UIElement.IsEnabledProperty,
            new Binding(nameof(UIElement.IsEnabled)) { Source = source });
        BindingExpressionBase? newer = null;
        first.IsEnabledChanged += (_, args) =>
        {
            if (args.NewValue is not false)
            {
                return;
            }

            newer = BindingOperations.SetBinding(
                root,
                UIElement.IsEnabledProperty,
                new Binding(nameof(UIElement.IsEnabled)) { Source = replacement });
        };
        var before = second.Evaluations;
        source.IsEnabled = false;
        var calls = second.Evaluations - before;
        var local = root.ReadLocalValue(UIElement.IsEnabledProperty);
        var firstValue = first.IsEnabled;
        var laterValue = second.IsEnabled;
        BindingOperations.ClearBinding(root, UIElement.IsEnabledProperty);
        await Assert.That(calls).IsEqualTo(NoEvaluations);
        await Assert.That(local).IsSameReferenceAs(newer);
        await Assert.That(firstValue).IsFalse();
        await Assert.That(laterValue).IsTrue();
    }

    /// <summary>Enforces the actual mutation guard inside an admitted child event.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task ActualGuardIsEnforcedInsideTheAdmittedChildEvent()
    {
        var root = new VisualHost();
        var child = new GuardedHost { IsEnabled = true };
        root.Add(child);
        child.Block = true;
        Exception? setFailure = null;
        Exception? coerceFailure = null;
        child.IsEnabledChanged += (_, _) =>
        {
            setFailure = CaptureFailure(() => child.IsEnabled = true);
            coerceFailure = CaptureFailure(() => child.CoerceValue(UIElement.IsEnabledProperty));
        };
        root.IsEnabled = false;
        var effective = child.IsEnabled;
        var raw = child.ReadLocalValue(UIElement.IsEnabledProperty);
        var rejection = child.Rejection;
        await Assert.That(setFailure).IsSameReferenceAs(rejection);
        await Assert.That(coerceFailure).IsSameReferenceAs(rejection);
        await Assert.That(effective).IsFalse();
        await Assert.That((bool)raw).IsTrue();
    }

    /// <summary>Captures the exact synchronous failure without altering its identity.</summary>
    /// <param name="action">The operation to invoke.</param>
    /// <returns>The original exception, or null when the operation succeeds.</returns>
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

    /// <summary>Exposes real retained visual attachment operations.</summary>
    private class VisualHost : UIElement
    {
        /// <summary>Attaches a retained visual child.</summary>
        /// <param name="child">The child to attach.</param>
        public void Add(Visual child) => AddVisualChild(child);

        /// <summary>Detaches a retained visual child.</summary>
        /// <param name="child">The child to detach.</param>
        public void Remove(Visual child) => RemoveVisualChild(child);
    }

    /// <summary>Records actual effective-value evaluations and optional failures.</summary>
    private sealed class EvaluatedHost : VisualHost
    {
        /// <summary>Gets the number of enabled evaluations.</summary>
        public int Evaluations { get; private set; }

        /// <summary>Gets or sets the failure thrown before acceptance.</summary>
        public Exception? Failure { get; set; }

        /// <summary>Gets or sets the callback invoked during evaluation.</summary>
        public Action? DuringEvaluation { get; set; }

        /// <inheritdoc/>
        protected override object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue)
        {
            if (ReferenceEquals(dependencyProperty, IsEnabledProperty))
            {
                Evaluations++;
                DuringEvaluation?.Invoke();
                if (Failure is { } failure)
                {
                    throw failure;
                }
            }

            return base.EvaluateEffectiveValue(dependencyProperty, baseValue);
        }
    }

    /// <summary>Applies a real application mutation guard.</summary>
    private sealed class GuardedHost : VisualHost
    {
        /// <summary>Gets or sets whether public mutation is rejected.</summary>
        public bool Block { get; set; }

        /// <summary>Gets the exact mutation rejection.</summary>
        public InvalidOperationException Rejection { get; } = new("application mutation rejected");

        /// <inheritdoc/>
        protected override void VerifyMutationAccess()
        {
            if (Block)
            {
                throw Rejection;
            }

            base.VerifyMutationAccess();
        }
    }

    /// <summary>Supplies an actual overridable content-parent constraint.</summary>
    /// <param name="parent">The parent supplying the enabled constraint.</param>
    private sealed class ContentParentVisual(ContentElement parent) : UIElement
    {
        /// <inheritdoc/>
        protected override DependencyObject GetUIParentCore() => parent;
    }

    /// <summary>Retains actual framework logical children.</summary>
    private class LogicalHost : FrameworkElement
    {
        /// <summary>Stores the retained logical children.</summary>
        private readonly List<object> _children = [];

        /// <inheritdoc/>
        protected override IEnumerator LogicalChildren => _children.GetEnumerator();

        /// <summary>Attaches a retained logical child.</summary>
        /// <param name="child">The child to attach.</param>
        public void Add(FrameworkElement child)
        {
            _children.Add(child);
            AddLogicalChild(child);
        }
    }
}
