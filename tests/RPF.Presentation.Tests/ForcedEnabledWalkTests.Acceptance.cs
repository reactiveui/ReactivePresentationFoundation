// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Exercises actual reactive delivery between acceptance and historical native metadata.</summary>
public sealed partial class ForcedEnabledWalkTests
{
    /// <summary>Counts the native gate read for attachment and detachment.</summary>
    private const int TwoGateReads = 2;

    /// <summary>Retains historical metadata after equal reactive acceptance retires expansion.</summary>
    /// <param name="replaceBinding">Whether acceptance replaces the binding instead of setting a local value.</param>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReactiveEqualAcceptanceKeepsHistoricalEventWithoutRestartingExpiredExpansion(bool replaceBinding)
    {
        var (root, child, leaf, later, eventOrder) = CreateHistoricalAcceptanceTree();
        var replacement = new UIElement { IsEnabled = false };
        BindingExpressionBase? expression = null;
        var observerCalls = 0;
        using var observer = child.ObserveChanges(UIElement.IsEnabledProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(change =>
        {
            if (change.NewValue is not false)
            {
                return;
            }

            var firstCall = observerCalls == 0;
            observerCalls++;
            if (!firstCall)
            {
                return;
            }

            eventOrder.Add("observer");
            if (replaceBinding)
            {
                expression = BindingOperations.SetBinding(
                    child,
                    UIElement.IsEnabledProperty,
                    new Binding(nameof(UIElement.IsEnabled)) { Source = replacement, Mode = BindingMode.OneWay });
            }
            else
            {
                child.IsEnabled = false;
            }
        }));
        var leafBefore = leaf.Evaluations;
        var laterBefore = later.Evaluations;
        var failure = CaptureFailure(() => root.IsEnabled = false);
        var leafCalls = leaf.Evaluations - leafBefore;
        var laterCalls = later.Evaluations - laterBefore;
        var childValue = child.IsEnabled;
        var leafValue = leaf.IsEnabled;
        var laterValue = later.IsEnabled;
        var local = child.ReadLocalValue(UIElement.IsEnabledProperty);
        var order = string.Join(",", eventOrder);
        observer.Dispose();
        if (replaceBinding)
        {
            BindingOperations.ClearBinding(child, UIElement.IsEnabledProperty);
        }

        await AssertHistoricalAcceptance(
            (failure, observerCalls, leafCalls, laterCalls, childValue, leafValue, laterValue, order),
            local,
            expression,
            replaceBinding);
    }

    /// <summary>Distinguishes a nested public effective callback from historical forced delivery.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task ReactiveNestedPublicEffectiveCallbackIsIndependentOfHistoricalForcedDelivery()
    {
        var root = new VisualHost();
        var child = new MutableContentParentHost();
        var leaf = new EvaluatedHost();
        var later = new EvaluatedHost();
        child.Add(leaf);
        root.Add(child);
        root.Add(later);
        var enabledContent = new ContentElement();
        List<string> events = [];
        child.IsEnabledChanged += (_, args) => events.Add($"child:{args.NewValue}");
        var reentered = false;
        using var observer = child.ObserveChanges(UIElement.IsEnabledProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(change =>
        {
            if (change.NewValue is not false || reentered)
            {
                return;
            }

            reentered = true;

            // The documented content-parent priority changes the effective constraint. The real public
            // setter now accepts true and delivers its own metadata while the older forced call is pending.
            child.ContentParent = enabledContent;
            child.IsEnabled = true;
        }));
        var before = leaf.Evaluations;
        var laterBefore = later.Evaluations;
        root.IsEnabled = false;
        var calls = leaf.Evaluations - before;
        var laterCalls = later.Evaluations - laterBefore;
        var actual = child.IsEnabled;
        var descendant = leaf.IsEnabled;
        var local = child.ReadLocalValue(UIElement.IsEnabledProperty);
        var trace = string.Join(",", events);
        observer.Dispose();
        await Assert.That(reentered).IsTrue();
        await Assert.That(trace).IsEqualTo("child:True,child:False");
        await Assert.That(calls).IsEqualTo(OneEvaluation);
        await Assert.That(laterCalls).IsEqualTo(NoEvaluations);
        await Assert.That(actual).IsTrue();
        await Assert.That(descendant).IsTrue();
        await Assert.That((bool)local).IsTrue();
    }

    /// <summary>Stops an ordinary unchanged visual branch before evaluating its descendant.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task OrdinaryEqualVisualIntermediateDoesNotEvaluateArmedDescendant()
    {
        var root = new VisualHost();
        var middle = new VisualHost { IsEnabled = false };
        var leaf = new EvaluatedHost();
        var later = new UIElement();
        middle.Add(leaf);
        root.Add(middle);
        root.Add(later);
        var before = leaf.Evaluations;
        leaf.Failure = new InvalidOperationException("unchanged branch must stop");
        var failure = CaptureFailure(() => root.IsEnabled = false);
        var calls = leaf.Evaluations - before;
        leaf.Failure = null;
        var leafValue = leaf.IsEnabled;
        var laterValue = later.IsEnabled;
        await Assert.That(failure).IsNull();
        await Assert.That(calls).IsEqualTo(NoEvaluations);
        await Assert.That(leafValue).IsFalse();
        await Assert.That(laterValue).IsFalse();
    }

    /// <summary>Stops an ordinary unchanged span before evaluating its real run descendant.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task OrdinaryEqualSpanDoesNotEvaluateArmedRealRun()
    {
        var root = new TextBlock();
        var middle = new Span { IsEnabled = false };
        var leaf = new ArmedRun();
        var later = new Run("later");
        middle.Inlines.Add(leaf);
        root.Inlines.Add(middle);
        root.Inlines.Add(later);
        var before = leaf.Evaluations;
        leaf.Failure = new InvalidOperationException("unchanged content branch must stop");
        var failure = CaptureFailure(() => root.IsEnabled = false);
        var calls = leaf.Evaluations - before;
        leaf.Failure = null;
        var leafValue = leaf.IsEnabled;
        var laterValue = later.IsEnabled;
        await Assert.That(failure).IsNull();
        await Assert.That(calls).IsEqualTo(NoEvaluations);
        await Assert.That(leafValue).IsFalse();
        await Assert.That(laterValue).IsFalse();
    }

    /// <summary>Stops topology propagation at an unchanged input root, matching native metadata delivery.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task UnchangedTopologyRootDoesNotRefreshDescendants()
    {
        var root = new VisualHost();
        var topologyRoot = new VisualHost { IsEnabled = false };
        var child = new EvaluatedHost();
        var grandchild = new EvaluatedHost();
        child.Add(grandchild);
        topologyRoot.Add(child);
        var childBefore = child.Evaluations;
        var grandchildBefore = grandchild.Evaluations;
        grandchild.Failure = new InvalidOperationException("silent refresh privilege must not spread");
        var failure = CaptureFailure(() => root.Add(topologyRoot));
        var childCalls = child.Evaluations - childBefore;
        var grandchildCalls = grandchild.Evaluations - grandchildBefore;
        grandchild.Failure = null;
        var parent = topologyRoot.VisualParent;
        await Assert.That(failure).IsNull();
        await Assert.That(parent).IsSameReferenceAs(root);
        await Assert.That(childCalls).IsEqualTo(NoEvaluations);
        await Assert.That(grandchildCalls).IsEqualTo(NoEvaluations);
    }

    /// <summary>Does not invoke a throwing child when the topology root remains unchanged.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task UnchangedTopologyRootDoesNotInvokeThrowingChildAfterParentCommit()
    {
        var root = new VisualHost();
        var topologyRoot = new VisualHost { IsEnabled = false };
        var leaf = new EvaluatedHost();
        topologyRoot.Add(leaf);
        var before = leaf.Evaluations;
        leaf.Failure = new InvalidOperationException("unchanged topology root must not refresh its child");
        var failure = CaptureFailure(() => root.Add(topologyRoot));
        var calls = leaf.Evaluations - before;
        leaf.Failure = null;
        var parent = topologyRoot.VisualParent;
        await Assert.That(failure).IsNull();
        await Assert.That(calls).IsEqualTo(NoEvaluations);
        await Assert.That(parent).IsSameReferenceAs(root);
    }

    /// <summary>Reads the native visual parent gate without evaluating children of an enabled parent.</summary>
    /// <returns>The asynchronous assertions over synchronous observations.</returns>
    [Test]
    public async Task EnabledVisualParentGateSkipsChildEvaluationOnAttachAndDetach()
    {
        var parent = new EnabledGateHost();
        var child = new EvaluatedHost();
        _ = child.IsEnabled;
        var before = child.Evaluations;
        parent.Add(child);
        parent.Remove(child);
        var calls = child.Evaluations - before;
        var reads = parent.EnabledReads;
        var detached = child.VisualParent;
        await Assert.That(calls).IsEqualTo(NoEvaluations);
        await Assert.That(reads).IsEqualTo(TwoGateReads);
        await Assert.That(detached).IsNull();
    }

    /// <summary>Coerces the actual child on both sides of a disabled visual parent's attachment.</summary>
    /// <returns>The asynchronous assertions over synchronous observations.</returns>
    [Test]
    public async Task DisabledVisualParentGateCoercesChildOnAttachAndDetach()
    {
        var parent = new EnabledGateHost { IsEnabled = false };
        var child = new EvaluatedHost();
        _ = child.IsEnabled;
        var before = child.Evaluations;
        parent.Add(child);
        var attachedCalls = child.Evaluations - before;
        var attachedValue = child.IsEnabled;
        before = child.Evaluations;
        parent.Remove(child);
        var detachedCalls = child.Evaluations - before;
        var detachedValue = child.IsEnabled;
        await Assert.That(attachedCalls).IsEqualTo(OneEvaluation);
        await Assert.That(detachedCalls).IsEqualTo(OneEvaluation);
        await Assert.That(attachedValue).IsFalse();
        await Assert.That(detachedValue).IsTrue();
    }

    /// <summary>Does not invent coercion from a content parent when the native visual gate is enabled.</summary>
    /// <returns>The asynchronous assertions over synchronous observations.</returns>
    [Test]
    public async Task EnabledVisualGateDoesNotRefreshDisabledCustomContentParent()
    {
        var parent = new EnabledGateHost();
        var child = new MutableContentParentHost();
        _ = child.IsEnabled;
        child.ContentParent = new ContentElement { IsEnabled = false };
        parent.Add(child);
        var attachedValue = child.IsEnabled;
        parent.Remove(child);
        var detachedValue = child.IsEnabled;
        var reads = parent.EnabledReads;
        await Assert.That(attachedValue).IsTrue();
        await Assert.That(detachedValue).IsTrue();
        await Assert.That(reads).IsEqualTo(TwoGateReads);
    }

    /// <summary>Rejects an obsolete gate read after an ancestor leaves and returns to the same owner.</summary>
    /// <returns>The asynchronous assertions over synchronous observations.</returns>
    [Test]
    public async Task VisualParentGateRejectsAncestorDetachReattachDuringValueRead()
    {
        var root = new VisualHost();
        var parent = new EnabledGateHost { IsEnabled = false };
        root.Add(parent);
        var child = new EvaluatedHost();
        _ = child.IsEnabled;
        parent.DuringEnabledRead = () =>
        {
            parent.DuringEnabledRead = null;
            root.Remove(parent);
            root.Add(parent);
        };
        var before = child.Evaluations;
        parent.Add(child);
        var calls = child.Evaluations - before;
        var value = child.IsEnabled;
        var owner = parent.VisualParent;
        var childOwner = child.VisualParent;
        await Assert.That(calls).IsEqualTo(NoEvaluations);
        await Assert.That(value).IsTrue();
        await Assert.That(owner).IsSameReferenceAs(root);
        await Assert.That(childOwner).IsSameReferenceAs(parent);
    }

    /// <summary>Creates the actual visual tree and records input/event order before observer registration.</summary>
    /// <returns>The root, observed child, descendant, later sibling and shared callback order.</returns>
    private static (VisualHost Root, OrderedHost Child, EvaluatedHost Leaf, EvaluatedHost Later, List<string> Order) CreateHistoricalAcceptanceTree()
    {
        var root = new VisualHost();
        var child = new OrderedHost();
        var leaf = new EvaluatedHost();
        var later = new EvaluatedHost();
        child.Add(leaf);
        root.Add(child);
        root.Add(later);
        child.Leaf = leaf;
        List<string> order = [];
        child.Order = order;
        child.RecordNextInput = true;
        child.IsEnabledChanged += (_, args) => order.Add($"event:{args.NewValue}");
        return (root, child, leaf, later, order);
    }

    /// <summary>Checks owner-thread observations of historical reactive acceptance.</summary>
    /// <param name="observed">The synchronous observations captured before cleanup and awaits.</param>
    /// <param name="local">The captured local source.</param>
    /// <param name="expression">The replacement binding expression, when used.</param>
    /// <param name="replaceBinding">Whether acceptance installed a binding.</param>
    /// <returns>The asynchronous assertions over captured observations.</returns>
    private static async Task AssertHistoricalAcceptance(
        (Exception? Failure, int ObserverCalls, int LeafCalls, int LaterCalls, bool ChildValue, bool LeafValue, bool LaterValue, string Order) observed,
        object local,
        BindingExpressionBase? expression,
        bool replaceBinding)
    {
        const int ExpectedObserverCalls = 1;
        await Assert.That(observed.Failure).IsNull();
        await Assert.That(observed.ObserverCalls).IsEqualTo(ExpectedObserverCalls);
        await Assert.That(observed.LeafCalls).IsEqualTo(NoEvaluations);
        await Assert.That(observed.LaterCalls).IsEqualTo(NoEvaluations);
        await Assert.That(observed.ChildValue).IsFalse();
        await Assert.That(observed.LeafValue).IsTrue();
        await Assert.That(observed.LaterValue).IsTrue();
        await Assert.That(observed.Order).IsEqualTo("observer,event:False,input,metadata:True:True,end:True:True");
        if (replaceBinding)
        {
            await Assert.That(local).IsSameReferenceAs(expression);
        }
        else
        {
            await Assert.That((bool)local).IsFalse();
        }
    }

    /// <summary>Observes the real virtual value read used by native visual topology synchronization.</summary>
    private sealed class EnabledGateHost : VisualHost
    {
        /// <summary>Gets the number of enabled value reads.</summary>
        public int EnabledReads { get; private set; }

        /// <summary>Gets or sets the callback invoked during an enabled value read.</summary>
        public Action? DuringEnabledRead { get; set; }

        /// <inheritdoc/>
#nullable disable annotations
        protected override object GetValueCore(DependencyProperty dp)
#nullable restore annotations
        {
            if (ReferenceEquals(dp, IsEnabledProperty))
            {
                EnabledReads++;
                DuringEnabledRead?.Invoke();
            }

            return base.GetValueCore(dp);
        }
    }

    /// <summary>Allows the real content-parent constraint to change during storage observation.</summary>
    private sealed class MutableContentParentHost : VisualHost
    {
        /// <summary>Gets or sets the effective content parent.</summary>
        public ContentElement? ContentParent { get; set; }

        /// <inheritdoc/>
        protected override DependencyObject? GetUIParentCore() => ContentParent;
    }

    /// <summary>Records real run evaluation and can reject an unexpected descendant visit.</summary>
    private sealed class ArmedRun : Run
    {
        /// <summary>Gets the number of enabled evaluations.</summary>
        public int Evaluations { get; private set; }

        /// <summary>Gets or sets the failure thrown during evaluation.</summary>
        public Exception? Failure { get; set; }

        /// <inheritdoc/>
        protected override object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue)
        {
            if (ReferenceEquals(dependencyProperty, IsEnabledProperty))
            {
                Evaluations++;
                if (Failure is { } failure)
                {
                    throw failure;
                }
            }

            return base.EvaluateEffectiveValue(dependencyProperty, baseValue);
        }
    }

    /// <summary>Forwards real synchronous reactive notifications to the test callback.</summary>
    /// <typeparam name="T">The observed notification type.</typeparam>
    /// <param name="next">The callback invoked for each notification.</param>
    private sealed class Observer<T>(Action<T> next) : IObserver<T>
    {
        /// <inheritdoc/>
        public void OnCompleted()
        {
        }

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnNext(T value) => next(value);
    }
}
