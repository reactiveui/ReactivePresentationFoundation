// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Exercises independent logical ownership through real protected framework helpers.</summary>
[NotInParallel]
public sealed class FrameworkLogicalOwnershipTests
{
    /// <summary>The original logical context marker.</summary>
    private const string FirstContext = "first";

    /// <summary>The replacement logical context marker.</summary>
    private const string SecondContext = "second";

    /// <summary>The updated inherited context marker.</summary>
    private const string UpdatedInheritedContext = "new inherited";

    /// <summary>The dynamic width resource identity.</summary>
    private const string WidthResourceKey = "width";

    /// <summary>The original resource value.</summary>
    private const string FirstResourceValue = "first resource";

    /// <summary>The replacement resource value.</summary>
    private const string SecondResourceValue = "second resource";

    /// <summary>The retained context marker.</summary>
    private const string ContextValue = "context";

    /// <summary>The distinct logical context marker.</summary>
    private const string LogicalContext = "logical";

    /// <summary>The shared context resource identity.</summary>
    private const string ScopeResourceKey = "scope";

    /// <summary>The explicit style context marker.</summary>
    private const string StyledContext = "styled";

    /// <summary>The transparent bridge marker.</summary>
    private const string BridgeMarker = "bridge";

    /// <summary>The original exact double-valued dimension.</summary>
    private const double InitialDimension = 21D;

    /// <summary>The replacement exact double-valued dimension.</summary>
    private const double ChangedDimension = 37D;

    /// <summary>The replacement text size.</summary>
    private const double UpdatedTextSize = 27D;

    /// <summary>The original dimension expectation.</summary>
    private const int InitialDimensionNumber = 21;

    /// <summary>The replacement dimension expectation.</summary>
    private const int ChangedDimensionNumber = 37;

    /// <summary>The replacement text-size expectation.</summary>
    private const int UpdatedTextSizeNumber = 27;

    /// <summary>The detached metadata text-size expectation.</summary>
    private const int DefaultTextSizeNumber = 12;

    /// <summary>The valid hidden inherited value.</summary>
    private const int InheritedValue = 42;

    /// <summary>The latest local or binding winner.</summary>
    private const int LocalWinnerValue = 99;

    /// <summary>The original inherited value before reentry.</summary>
    private const int OriginalInheritedValue = 11;

    /// <summary>The replacement inherited value after reentry.</summary>
    private const int UpdatedInheritedValue = 22;

    /// <summary>The nested same-owner winner.</summary>
    private const int NestedWinnerValue = 33;

    /// <summary>The independent property value.</summary>
    private const int UnrelatedLocalValue = 77;

    /// <summary>The coerced candidate superseded by a real binding transfer.</summary>
    private const int CoercedInheritedValue = 50;

    /// <summary>The finite foreign-thread completion deadline.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Leaves derived membership authoritative for visual, nonvisual and document content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedMembershipOwnsObjectsAndFrameworkParentPointers()
    {
        var owner = new LogicalOwner();
        var element = new FrameworkElement();
        const string text = "actual nonvisual content";
        var content = new Run("actual document content");
        owner.AddLogical(element);
        owner.AddLogical(text);
        owner.AddLogical(content);
        var members = owner.ReadLogicalChildren();
        var memberOrder = members.Length == 3 && ReferenceEquals(members[0], element) && ReferenceEquals(members[1], text) && ReferenceEquals(members[2], content);
        var coherent = ReferenceEquals(element.Parent, owner) && ReferenceEquals(content.Parent, owner) &&
            element.VisualParent is null && owner.VisualChildren.Count == 0 && owner.BaseChildrenAreEmpty;
        owner.RemoveLogical(element);
        owner.RemoveLogical(text);
        owner.RemoveLogical(content);
        var detached = element.Parent is null && content.Parent is null && owner.ReadLogicalChildren().Length == 0;
        await Assert.That(memberOrder).IsTrue();
        await Assert.That(coherent).IsTrue();
        await Assert.That(detached).IsTrue();
    }

    /// <summary>Inherits values and resources from the logical owner while visual ownership stays independent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DistinctLogicalAndVisualOwnersSupplyActualContext()
    {
        var logical = new LogicalOwner { DataContext = LogicalContext };
        logical.Resources[ScopeResourceKey] = "logical resource";
        var visual = new LogicalOwner { DataContext = "visual" };
        visual.Resources[ScopeResourceKey] = "visual resource";
        var child = new FrameworkElement();
        visual.AddVisual(child);
        logical.AddLogical(child);
        var attached = ReferenceEquals(child.Parent, logical) && ReferenceEquals(VisualTreeHelper.GetParent(child), visual) &&
            Equals(child.DataContext, LogicalContext) && Equals(child.GetValue(FrameworkElement.DataContextProperty), LogicalContext) &&
            Equals(child.TryFindResource(ScopeResourceKey), "logical resource");
        logical.DataContext = "changed";
        var propagated = Equals(child.DataContext, "changed");
        logical.RemoveLogical(child);
        var fallback = child.Parent is null && ReferenceEquals(child.VisualParent, visual) && Equals(child.DataContext, "visual") &&
            Equals(child.TryFindResource(ScopeResourceKey), "visual resource");
        visual.RemoveVisual(child);
        var detached = child.DataContext is null && child.TryFindResource(ScopeResourceKey) is null;
        await Assert.That(attached).IsTrue();
        await Assert.That(propagated).IsTrue();
        await Assert.That(fallback).IsTrue();
        await Assert.That(detached).IsTrue();
    }

    /// <summary>Respects style/local precedence and clears hidden inherited assignments when detached.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StyledLocalAndClearedDataContextsUseEffectiveDependencyValues()
    {
        var owner = new LogicalOwner { DataContext = "inherited" };
        var child = new FrameworkElement();
        owner.AddLogical(child);
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.DataContextProperty, StyledContext));
        child.Style = style;
        var styled = Equals(child.DataContext, StyledContext) && Equals(child.GetValue(FrameworkElement.DataContextProperty), StyledContext);
        child.DataContext = "local";
        owner.DataContext = "latest inherited";
        var local = Equals(child.DataContext, "local");
        child.ClearValue(FrameworkElement.DataContextProperty);
        var cleared = Equals(child.DataContext, StyledContext);
        child.Style = null;
        var inherited = Equals(child.DataContext, "latest inherited");
        child.DataContext = "hidden";
        owner.RemoveLogical(child);
        child.ClearValue(FrameworkElement.DataContextProperty);
        var detached = child.DataContext is null;
        await Assert.That(styled).IsTrue();
        await Assert.That(local).IsTrue();
        await Assert.That(cleared).IsTrue();
        await Assert.That(inherited).IsTrue();
        await Assert.That(detached).IsTrue();
    }

    /// <summary>Updates owned logical descendants without following another logical owner's visual branch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextPropagationFollowsTheActualOwnerOnce()
    {
        var first = new LogicalOwner { DataContext = FirstContext };
        var second = new LogicalOwner { DataContext = SecondContext };
        var branch = new LogicalOwner();
        var leaf = new FrameworkElement();
        first.AddLogical(branch);
        branch.AddLogical(leaf);
        second.AddVisual(branch);
        var leafChanges = new List<object?>();
        leaf.DataContextChanged += (sender, _) => leafChanges.Add(sender);
        second.DataContext = "unrelated visual update";
        var ignored = Equals(leaf.DataContext, FirstContext) && leafChanges.Count == 0;
        first.DataContext = UpdatedInheritedContext;
        var inherited = Equals(branch.DataContext, UpdatedInheritedContext) && Equals(leaf.DataContext, UpdatedInheritedContext) && leafChanges.Count == 1;
        branch.RemoveLogical(leaf);
        first.RemoveLogical(branch);
        second.RemoveVisual(branch);
        await Assert.That(ignored).IsTrue();
        await Assert.That(inherited).IsTrue();
    }

    /// <summary>Keeps dynamic resource lookup on the independent logical scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicResourcesObserveLogicalScopeAndItsChanges()
    {
        var owner = new LogicalOwner();
        owner.Resources[WidthResourceKey] = InitialDimension;
        var child = new FrameworkElement();
        child.SetResourceReference(FrameworkElement.WidthProperty, WidthResourceKey);
        owner.AddLogical(child);
        var attached = child.Width;
        owner.Resources[WidthResourceKey] = ChangedDimension;
        var changed = child.Width;
        owner.RemoveLogical(child);
        var removed = double.IsNaN(child.Width);
        await Assert.That(attached).IsEqualTo((double)InitialDimensionNumber);
        await Assert.That(changed).IsEqualTo((double)ChangedDimensionNumber);
        await Assert.That(removed).IsTrue();
    }

    /// <summary>Publishes the committed parent before initialization and preserves a later real owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitializedReentryKeepsTheLatestLogicalOwner()
    {
        var first = new LogicalOwner { DataContext = FirstContext };
        var second = new LogicalOwner { DataContext = SecondContext };
        var child = new FrameworkElement();
        var coherentDuringCallback = false;
        child.Initialized += (_, _) =>
        {
            coherentDuringCallback = ReferenceEquals(child.Parent, first) && first.ReadLogicalChildren().Length == 1;
            first.RemoveLogical(child);
            second.AddLogical(child);
        };
        first.AddLogical(child);
        var coherent = child.IsInitialized && ReferenceEquals(child.Parent, second) && Equals(child.DataContext, SecondContext) &&
            first.ReadLogicalChildren().Length == 0 && second.ReadLogicalChildren().Length == 1;
        second.RemoveLogical(child);
        await Assert.That(coherentDuringCallback).IsTrue();
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Stops stale inherited phases after an actual context callback reparents the child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextReentryDoesNotRestoreAnOlderParent()
    {
        var first = new LogicalOwner { DataContext = FirstContext };
        first.Resources[ScopeResourceKey] = FirstResourceValue;
        var second = new LogicalOwner { DataContext = SecondContext };
        second.Resources[ScopeResourceKey] = SecondResourceValue;
        var child = new FrameworkElement();
        var reentered = false;
        child.DataContextChanged += (_, _) =>
        {
            if (reentered || !ReferenceEquals(child.Parent, first))
            {
                return;
            }

            reentered = true;
            first.RemoveLogical(child);
            second.AddLogical(child);
        };
        first.AddLogical(child);
        var coherent = reentered && ReferenceEquals(child.Parent, second) && Equals(child.DataContext, SecondContext) &&
            Equals(child.TryFindResource(ScopeResourceKey), SecondResourceValue) && child.IsInitialized && first.ReadLogicalChildren().Length == 0;
        second.RemoveLogical(child);
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Preserves committed ownership and leaves initialization pending when context publication fails.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingContextCallbackPreservesTheOriginalErrorAndCommittedParent()
    {
        var owner = new LogicalOwner { DataContext = ContextValue };
        var child = new FrameworkElement();
        var original = new InvalidOperationException("The original logical context callback failed.");
        child.DataContextChanged += (_, _) => throw original;
        var initialized = false;
        child.Initialized += (_, _) => initialized = true;
        var error = CaptureFailure(() => owner.AddLogical(child));
        var coherent = ReferenceEquals(child.Parent, owner) && owner.ReadLogicalChildren().Length == 1 && !initialized &&
            !child.IsInitialized && Equals(child.GetValue(FrameworkElement.DataContextProperty), ContextValue);
        var removalError = CaptureFailure(() => owner.RemoveLogical(child));
        var detached = child.Parent is null && owner.ReadLogicalChildren().Length == 0 && !child.IsInitialized;
        await Assert.That(ReferenceEquals(error, original)).IsTrue();
        await Assert.That(coherent).IsTrue();
        await Assert.That(ReferenceEquals(removalError, original)).IsTrue();
        await Assert.That(detached).IsTrue();
    }

    /// <summary>Continues independent child propagation after one child handler fails.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentContextErrorDoesNotLeaveAnotherLogicalChildStale()
    {
        var owner = new LogicalOwner { DataContext = FirstContext };
        var first = new FrameworkElement();
        var second = new FrameworkElement();
        owner.AddLogical(first);
        owner.AddLogical(second);
        var original = new InvalidOperationException("The first child callback failed.");
        first.DataContextChanged += (_, _) => throw original;
        var error = CaptureFailure(() => owner.DataContext = SecondContext);
        var updated = Equals(first.DataContext, SecondContext) && Equals(second.DataContext, SecondContext);
        _ = CaptureFailure(() => owner.RemoveLogical(first));
        owner.RemoveLogical(second);
        await Assert.That(ReferenceEquals(error, original)).IsTrue();
        await Assert.That(updated).IsTrue();
    }

    /// <summary>Rejects ownership conflicts and logical cycles before changing actual parent pointers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidLogicalOwnershipPreservesCurrentMembership()
    {
        var first = new LogicalOwner();
        var second = new LogicalOwner();
        var child = new LogicalOwner();
        first.AddLogical(child);
        var ownerError = CaptureFailure(() => second.AddLogical(child));
        var selfError = CaptureFailure(() => first.AddLogical(first));
        var cycleError = CaptureFailure(() => child.AddLogical(first));
        second.RemoveLogical(child);
        var coherent = ReferenceEquals(child.Parent, first) && first.Parent is null && second.ReadLogicalChildren().Length == 0 &&
            first.ReadLogicalChildren().Length == 1 && child.ReadLogicalChildren().Length == 0;
        first.RemoveLogical(child);
        await Assert.That(ownerError is InvalidOperationException).IsTrue();
        await Assert.That(selfError is InvalidOperationException).IsTrue();
        await Assert.That(cycleError is InvalidOperationException).IsTrue();
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Rejects a mixed cycle even when both visual insertion endpoints are plain Visual objects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MixedContextCyclesCannotEnterRetainedVisualStorage()
    {
        var outer = new VisualProbe();
        var first = new LogicalOwner();
        var second = new LogicalOwner();
        var inner = new VisualProbe();
        outer.Attach(first);
        first.AddLogical(second);
        second.AddVisual(inner);
        var error = CaptureFailure(() => inner.Attach(outer));
        var coherent = outer.VisualParent is null && inner.VisualChildren.Count == 0 && ReferenceEquals(inner.VisualParent, second) &&
            ReferenceEquals(first.VisualParent, outer) && ReferenceEquals(second.Parent, first);
        second.RemoveVisual(inner);
        first.RemoveLogical(second);
        outer.Detach(first);
        await Assert.That(error is InvalidOperationException).IsTrue();
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Uses existing document ownership and rejects stealing a live inline from its collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DocumentOwnershipIsSharedRatherThanDuplicated()
    {
        var paragraph = new Paragraph();
        var run = new Run("owned inline");
        paragraph.Inlines.Add(run);
        var owner = new LogicalOwner();
        var error = CaptureFailure(() => owner.AddLogical(run));
        var retained = ReferenceEquals(run.Parent, paragraph) && paragraph.Inlines.Count == 1 && owner.ReadLogicalChildren().Length == 0;
        paragraph.Inlines.RemoveAt(0);
        owner.AddLogical(run);
        var adopted = ReferenceEquals(run.Parent, owner);
        owner.RemoveLogical(run);
        var detached = run.Parent is null;
        await Assert.That(error is InvalidOperationException).IsTrue();
        await Assert.That(retained).IsTrue();
        await Assert.That(adopted).IsTrue();
        await Assert.That(detached).IsTrue();
    }

    /// <summary>Rejects both foreign owners and foreign dependency children before membership changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignAccessCannotChangeLogicalOwnership()
    {
        var owner = new LogicalOwner();
        var child = new CallbackChild();
        FrameworkElement? foreignChild = null;
        Exception? ownerError = null;
        Exception? inheritedError = null;
        var thread = new Thread(() =>
        {
            foreignChild = new();
            ownerError = CaptureFailure(() => owner.AddLogical(child));
            inheritedError = CaptureFailure(() => child.SetInheritedProbe(InheritedValue));
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("The rejected logical ownership call did not complete.");
        }

        var childError = CaptureFailure(() => owner.AddLogical(foreignChild));
        var coherent = owner.ReadLogicalChildren().Length == 0 && child.Parent is null && !child.IsInitialized;
        await Assert.That(ownerError is InvalidOperationException).IsTrue();
        await Assert.That(childError is InvalidOperationException).IsTrue();
        await Assert.That(inheritedError is InvalidOperationException).IsTrue();
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Preserves empty helper slots without allocating or creating a fabricated parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyLogicalAndVisualSlotsRemainEmpty()
    {
        var owner = new LogicalOwner();
        owner.AddLogical(null);
        owner.RemoveLogical(null);
        owner.AddVisual(null);
        owner.RemoveVisual(null);
        var empty = owner.Parent is null && owner.ReadLogicalChildren().Length == 0 && owner.VisualChildren.Count == 0 && owner.BaseChildrenAreEmpty;
        await Assert.That(empty).IsTrue();
    }

    /// <summary>Propagates framework values through real visual-only containers without creating logical parents.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransparentVisualContainersPreserveInheritedContextUpdates()
    {
        var owner = new LogicalOwner { DataContext = FirstContext };
        var visual = new VisualProbe();
        var child = new FrameworkElement();
        owner.AddVisual(visual);
        visual.Attach(child);
        var attached = child.Parent is null && Equals(child.DataContext, FirstContext);
        owner.DataContext = SecondContext;
        var updated = Equals(child.DataContext, SecondContext);
        visual.Detach(child);
        owner.RemoveVisual(visual);
        await Assert.That(attached).IsTrue();
        await Assert.That(updated).IsTrue();
    }

    /// <summary>Rejects a cycle hidden by a logical parent before removing that parent could expose it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaskedVisualFallbackCannotBecomeALatentContextCycle()
    {
        var first = new LogicalOwner();
        var second = new LogicalOwner();
        var mask = new LogicalOwner();
        second.AddVisual(first);
        mask.AddLogical(first);
        var error = CaptureFailure(() => first.AddLogical(second));
        if (error is not InvalidOperationException)
        {
            throw new InvalidOperationException("The masked cycle was admitted; do not execute the unsafe fallback transition.");
        }

        mask.RemoveLogical(first);
        var coherent = first.Parent is null && second.Parent is null && ReferenceEquals(first.VisualParent, second) &&
            first.TryFindResource("absent-cycle-check") is null && first.ReadLogicalChildren().Length == 0;
        second.RemoveVisual(first);
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Records inherited values even when a context callback installs a new local mask.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantLocalMaskDoesNotHideAnUnrecordedInheritedValue()
    {
        var owner = new LogicalOwner { DataContext = ContextValue };
        owner.SetValue(LogicalOwner.InheritedProbeProperty, InheritedValue);
        var child = new FrameworkElement();
        var masked = false;
        child.DataContextChanged += (_, _) =>
        {
            if (masked || !ReferenceEquals(child.Parent, owner))
            {
                return;
            }

            masked = true;
            child.SetValue(LogicalOwner.InheritedProbeProperty, LocalWinnerValue);
        };
        owner.AddLogical(child);
        var local = Equals(child.GetValue(LogicalOwner.InheritedProbeProperty), LocalWinnerValue);
        child.ClearValue(LogicalOwner.InheritedProbeProperty);
        var inherited = Equals(child.GetValue(LogicalOwner.InheritedProbeProperty), InheritedValue);
        owner.RemoveLogical(child);
        var cleared = Equals(child.GetValue(LogicalOwner.InheritedProbeProperty), 0);
        await Assert.That(local).IsTrue();
        await Assert.That(inherited).IsTrue();
        await Assert.That(cleared).IsTrue();
    }

    /// <summary>Refreshes a preassembled visual-only branch on ancestor attachment, movement and removal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreassembledVisualBridgeTracksItsActualAncestor()
    {
        var first = new LogicalOwner { DataContext = FirstContext };
        first.Resources[BridgeMarker] = FirstResourceValue;
        var second = new LogicalOwner { DataContext = SecondContext };
        second.Resources[BridgeMarker] = SecondResourceValue;
        var bridge = new VisualProbe();
        var child = new FrameworkElement();
        bridge.Attach(child);
        first.AddVisual(bridge);
        var attached = Equals(child.DataContext, FirstContext) && Equals(child.TryFindResource(BridgeMarker), FirstResourceValue);
        first.RemoveVisual(bridge);
        second.AddVisual(bridge);
        var moved = Equals(child.DataContext, SecondContext) && Equals(child.TryFindResource(BridgeMarker), SecondResourceValue) && child.Parent is null;
        second.RemoveVisual(bridge);
        var detached = child.DataContext is null && child.TryFindResource(BridgeMarker) is null;
        bridge.Detach(child);
        await Assert.That(attached && moved && detached).IsTrue();
    }

    /// <summary>Skips captured ancestor work after a descendant callback moves the entire visual bridge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisualBridgeCallbackMovementKeepsTheLatestContext()
    {
        var first = new LogicalOwner { DataContext = FirstContext };
        var second = new LogicalOwner { DataContext = SecondContext };
        var bridge = new VisualProbe();
        var child = new FrameworkElement();
        var sibling = new FrameworkElement();
        bridge.Attach(child);
        bridge.Attach(sibling);
        var moved = false;
        child.DataContextChanged += (_, _) =>
        {
            if (moved || !Equals(child.DataContext, FirstContext))
            {
                return;
            }

            moved = true;
            first.RemoveVisual(bridge);
            second.AddVisual(bridge);
        };
        first.AddVisual(bridge);
        var coherent = moved && ReferenceEquals(bridge.VisualParent, second) && Equals(child.DataContext, SecondContext) && Equals(sibling.DataContext, SecondContext);
        second.RemoveVisual(bridge);
        bridge.Detach(child);
        bridge.Detach(sibling);
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Rejects an inherited value returned by a source getter after it changes the actual owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceGetterReentryCannotOverwriteTheNewOwner()
    {
        var first = new ReadingOwner { DataContext = FirstContext };
        var second = new LogicalOwner { DataContext = SecondContext };
        var child = new FrameworkElement();
        first.ReadAction = () =>
        {
            first.RemoveLogical(child);
            second.AddLogical(child);
        };
        first.AddLogical(child);
        var coherent = ReferenceEquals(child.Parent, second) && Equals(child.DataContext, SecondContext);
        second.RemoveLogical(child);
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Preserves the latest owner and first callback error after an inherited coercer reparents content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritedCoercionReentryPreservesTheNewOwnerAndOriginalError()
    {
        var first = new LogicalOwner();
        first.SetValue(CallbackChild.CallbackProperty, OriginalInheritedValue);
        var second = new LogicalOwner();
        second.SetValue(CallbackChild.CallbackProperty, UpdatedInheritedValue);
        var child = new CallbackChild();
        var original = new InvalidOperationException("The original inherited coercion failed.");
        child.CoerceAction = () =>
        {
            first.RemoveLogical(child);
            second.AddLogical(child);
            throw original;
        };
        var error = CaptureFailure(() => first.AddLogical(child));
        var coherent = ReferenceEquals(child.Parent, second) && Equals(child.GetValue(CallbackChild.CallbackProperty), UpdatedInheritedValue) && child.IsInitialized;
        second.RemoveLogical(child);
        await Assert.That(ReferenceEquals(error, original) && coherent).IsTrue();
    }

    /// <summary>Allows a nested same-property parent assignment to replace an older inherited coercion request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SameOwnerNestedPropertyUpdateWinsOverOlderInheritedCoercion()
    {
        var owner = new LogicalOwner();
        owner.SetValue(CallbackChild.CallbackProperty, OriginalInheritedValue);
        var child = new CallbackChild();
        owner.AddLogical(child);
        child.CoerceAction = () => owner.SetValue(CallbackChild.CallbackProperty, NestedWinnerValue);
        owner.SetValue(CallbackChild.CallbackProperty, UpdatedInheritedValue);
        var coherent = ReferenceEquals(child.Parent, owner) && Equals(owner.GetValue(CallbackChild.CallbackProperty), NestedWinnerValue) &&
            Equals(child.GetValue(CallbackChild.CallbackProperty), NestedWinnerValue);
        owner.RemoveLogical(child);
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Cancels only the inherited identity superseded by a local edit during coercion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalAndUnrelatedCoercionEditsKeepTheirCorrectWinners()
    {
        var owner = new LogicalOwner();
        owner.SetValue(CallbackChild.CallbackProperty, OriginalInheritedValue);
        var child = new CallbackChild();
        owner.AddLogical(child);
        child.CoerceAction = () => child.SetValue(CallbackChild.CallbackProperty, LocalWinnerValue);
        owner.SetValue(CallbackChild.CallbackProperty, UpdatedInheritedValue);
        var local = Equals(child.GetValue(CallbackChild.CallbackProperty), LocalWinnerValue);
        child.ClearValue(CallbackChild.CallbackProperty);
        var cleared = Equals(child.GetValue(CallbackChild.CallbackProperty), UpdatedInheritedValue);
        child.CoerceAction = () => child.SetValue(LogicalOwner.InheritedProbeProperty, UnrelatedLocalValue);
        owner.SetValue(CallbackChild.CallbackProperty, NestedWinnerValue);
        var unrelated = Equals(child.GetValue(CallbackChild.CallbackProperty), NestedWinnerValue) && Equals(child.GetValue(LogicalOwner.InheritedProbeProperty), UnrelatedLocalValue);
        owner.RemoveLogical(child);
        await Assert.That(local && cleared && unrelated).IsTrue();
    }

    /// <summary>Fences the public validator callback before inherited layer publication.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritedValidationReentryCannotRestoreAnOldParent()
    {
        var first = new LogicalOwner();
        first.SetValue(CallbackChild.ValidatedProperty, OriginalInheritedValue);
        var second = new LogicalOwner();
        second.SetValue(CallbackChild.ValidatedProperty, UpdatedInheritedValue);
        var child = new FrameworkElement();
        CallbackChild.ValidationAction = () =>
        {
            first.RemoveLogical(child);
            second.AddLogical(child);
        };
        try
        {
            first.AddLogical(child);
        }
        finally
        {
            CallbackChild.ValidationAction = null;
        }

        var coherent = ReferenceEquals(child.Parent, second) && Equals(child.GetValue(CallbackChild.ValidatedProperty), UpdatedInheritedValue);
        second.RemoveLogical(child);
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Records hidden inheritance when the existing additive source getter installs a local mask.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritedSourceGetterLocalMaskKeepsTheHiddenParentValue()
    {
        var owner = new ReadingOwner { ReadProperty = LogicalOwner.InheritedProbeProperty };
        owner.SetValue(LogicalOwner.InheritedProbeProperty, InheritedValue);
        var child = new FrameworkElement();
        owner.ReadAction = () => child.SetValue(LogicalOwner.InheritedProbeProperty, LocalWinnerValue);
        owner.AddLogical(child);
        var local = Equals(child.GetValue(LogicalOwner.InheritedProbeProperty), LocalWinnerValue);
        child.ClearValue(LogicalOwner.InheritedProbeProperty);
        var inherited = Equals(child.GetValue(LogicalOwner.InheritedProbeProperty), InheritedValue);
        owner.RemoveLogical(child);
        await Assert.That(local && inherited).IsTrue();
    }

    /// <summary>Records an initial hidden ancestor value even when that value's own validator installs a local mask.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialInheritedValidationKeepsTheHiddenParentValue()
    {
        var owner = new LogicalOwner();
        owner.SetValue(CallbackChild.ValidatedProperty, InheritedValue);
        var child = new FrameworkElement();
        CallbackChild.ValidationAction = () => child.SetValue(CallbackChild.ValidatedProperty, LocalWinnerValue);
        try
        {
            owner.AddLogical(child);
        }
        finally
        {
            CallbackChild.ValidationAction = null;
        }

        var local = Equals(child.GetValue(CallbackChild.ValidatedProperty), LocalWinnerValue);
        child.ClearValue(CallbackChild.ValidatedProperty);
        var inherited = Equals(child.GetValue(CallbackChild.ValidatedProperty), InheritedValue);
        owner.RemoveLogical(child);
        await Assert.That(local && inherited).IsTrue();
    }

    /// <summary>Updates an older hidden ancestor assignment despite a validator's newer local value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LaterInheritedValidationReplacesTheOlderHiddenParentValue()
    {
        var owner = new ReadingOwner { ReadProperty = CallbackChild.ValidatedProperty };
        owner.SetValue(CallbackChild.ValidatedProperty, OriginalInheritedValue);
        var child = new FrameworkElement();
        owner.AddLogical(child);
        owner.ReadAction = () => CallbackChild.ValidationAction = () => child.SetValue(CallbackChild.ValidatedProperty, LocalWinnerValue);
        try
        {
            owner.SetValue(CallbackChild.ValidatedProperty, InheritedValue);
        }
        finally
        {
            CallbackChild.ValidationAction = null;
        }

        var local = Equals(child.GetValue(CallbackChild.ValidatedProperty), LocalWinnerValue);
        child.ClearValue(CallbackChild.ValidatedProperty);
        var inherited = Equals(child.GetValue(CallbackChild.ValidatedProperty), InheritedValue);
        owner.RemoveLogical(child);
        await Assert.That(local && inherited).IsTrue();
    }

    /// <summary>Reconciles current inheritance when its validator removes the last higher-precedence mask.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritedValidatorClearingALocalMaskPublishesTheCurrentParentValue()
    {
        var owner = new ReadingOwner { ReadProperty = CallbackChild.ValidatedProperty };
        owner.SetValue(CallbackChild.ValidatedProperty, OriginalInheritedValue);
        var child = new FrameworkElement();
        child.SetValue(CallbackChild.ValidatedProperty, LocalWinnerValue);
        owner.AddLogical(child);
        owner.ReadAction = () => CallbackChild.ValidationAction = () => child.ClearValue(CallbackChild.ValidatedProperty);
        try
        {
            owner.SetValue(CallbackChild.ValidatedProperty, InheritedValue);
        }
        finally
        {
            CallbackChild.ValidationAction = null;
        }

        var current = !child.HasLocalValue(CallbackChild.ValidatedProperty) && Equals(child.GetValue(CallbackChild.ValidatedProperty), InheritedValue);
        owner.RemoveLogical(child);
        await Assert.That(current).IsTrue();
    }

    /// <summary>Records a hidden ancestor value after initial storage coercion installs its first local mask.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialInheritedStorageCoercionKeepsTheHiddenParentValue()
    {
        var owner = new LogicalOwner();
        owner.SetValue(CallbackChild.CallbackProperty, InheritedValue);
        var child = new CallbackChild();
        child.CoerceAction = () => child.SetValue(CallbackChild.CallbackProperty, LocalWinnerValue);
        owner.AddLogical(child);
        var local = Equals(child.GetValue(CallbackChild.CallbackProperty), LocalWinnerValue);
        child.ClearValue(CallbackChild.CallbackProperty);
        var inherited = Equals(child.GetValue(CallbackChild.CallbackProperty), InheritedValue);
        owner.RemoveLogical(child);
        await Assert.That(local && inherited).IsTrue();
    }

    /// <summary>Checks request authority after user equality code updates the same parent property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritedEqualityReentryKeepsTheNestedSameOwnerValue()
    {
        var owner = new LogicalOwner();
        var previousState = new ReentrantEquality();
        object previous = new ReentrantValue(previousState);
        owner.SetValue(CallbackChild.EqualityProperty, previous);
        var child = new CallbackChild();
        owner.AddLogical(child);
        object winner = new ReentrantValue(new());
        child.CoerceAction = () => previousState.Action = () => owner.SetValue(CallbackChild.EqualityProperty, winner);
        object incoming = new ReentrantValue(new());
        owner.SetValue(CallbackChild.EqualityProperty, incoming);
        var coherent = ReferenceEquals(child.Parent, owner) && ReferenceEquals(owner.GetValue(CallbackChild.EqualityProperty), winner) &&
            ReferenceEquals(child.GetValue(CallbackChild.EqualityProperty), winner);
        owner.RemoveLogical(child);
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Refreshes real existing text formatting through its distinct framework logical parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkOwnedRunFormattingTracksParentLocalClearAndDetach()
    {
        var owner = new LogicalOwner();
        owner.SetValue(TextElement.ForegroundProperty, Brushes.Red);
        owner.SetValue(TextElement.FontSizeProperty, InitialDimension);
        var child = new Run("logical text");
        owner.AddLogical(child);
        var attachedSize = child.FontSize;
        var attached = ReferenceEquals(child.Foreground, Brushes.Red);
        owner.SetValue(TextElement.ForegroundProperty, Brushes.Blue);
        owner.SetValue(TextElement.FontSizeProperty, UpdatedTextSize);
        var changedSize = child.FontSize;
        var changed = ReferenceEquals(child.Foreground, Brushes.Blue);
        child.Foreground = Brushes.Green;
        owner.SetValue(TextElement.ForegroundProperty, Brushes.Red);
        var local = ReferenceEquals(child.Foreground, Brushes.Green);
        child.ClearValue(TextElement.ForegroundProperty);
        var cleared = ReferenceEquals(child.Foreground, Brushes.Red);
        owner.RemoveLogical(child);
        var detachedSize = child.FontSize;
        var detached = ReferenceEquals(child.Foreground, Brushes.Black) && child.Parent is null;
        await Assert.That(attached && changed && local && cleared && detached).IsTrue();
        await Assert.That(attachedSize).IsEqualTo((double)InitialDimensionNumber);
        await Assert.That(changedSize).IsEqualTo((double)UpdatedTextSizeNumber);
        await Assert.That(detachedSize).IsEqualTo((double)DefaultTextSizeNumber);
    }

    /// <summary>Stops descendant coercion after an owning coercer fails while native inherited aliases remain current.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LogicalTextSubtreeKeepsTheFirstFormattingFailure()
    {
        var owner = new LogicalOwner();
        owner.SetValue(FailureSpan.FailureProperty, OriginalInheritedValue);
        var span = new FailureSpan();
        var run = new FailureRun();
        span.Inlines.Add(run);
        owner.AddLogical(span);
        _ = span.ObserveChanges(FailureSpan.FailureProperty);
        _ = run.ObserveChanges(FailureSpan.FailureProperty);
        var first = new InvalidOperationException("The original owning text coercer failed.");
        var second = new InvalidOperationException("The later descendant coercer failed.");
        span.Failure = first;
        run.Failure = second;
        var childCoercionCount = run.CoercionCount;
        var changes = new List<ReactivePropertyChange<object?>>();
        using var subscription = run.ObserveChanges(FailureSpan.FailureProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(changes.Add));
        var error = CaptureFailure(() => owner.SetValue(FailureSpan.FailureProperty, UpdatedInheritedValue));
        await Assert.That(error).IsSameReferenceAs(first);
        await Assert.That(span.Failure).IsNull();
        await Assert.That(run.Failure).IsSameReferenceAs(second);
        await Assert.That(run.CoercionCount).IsEqualTo(childCoercionCount);
        await Assert.That(changes.Count).IsEqualTo(0);
        await Assert.That(span.GetValue(FailureSpan.FailureProperty)).IsEqualTo(UpdatedInheritedValue);
        await Assert.That(run.GetValue(FailureSpan.FailureProperty)).IsEqualTo(UpdatedInheritedValue);
        await Assert.That(span.Parent).IsSameReferenceAs(owner);
        await Assert.That(run.Parent).IsSameReferenceAs(span);
        run.Failure = null;
        owner.RemoveLogical(span);
    }

    /// <summary>Preserves a real binding transfer triggered while an older inherited value is being coerced.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingTransferDuringInheritedCoercionKeepsItsCurrentTargetValue()
    {
        var owner = new LogicalOwner();
        owner.SetValue(CallbackChild.CallbackProperty, OriginalInheritedValue);
        var source = new CallbackSource { Value = CoercedInheritedValue };
        var child = new CallbackChild();
        _ = BindingOperations.SetBinding(child, CallbackChild.CallbackProperty, new Binding(nameof(CallbackSource.Value))
        {
            Source = source,
            Mode = BindingMode.OneWay,
        });
        owner.AddLogical(child);
        child.CoerceAction = () => source.Value = LocalWinnerValue;
        owner.SetValue(CallbackChild.CallbackProperty, UpdatedInheritedValue);
        var transferredSource = source.Value;
        var transferred = Equals(child.GetValue(CallbackChild.CallbackProperty), LocalWinnerValue) && ReferenceEquals(child.Parent, owner);
        BindingOperations.ClearBinding(child, CallbackChild.CallbackProperty);
        var inherited = Equals(child.GetValue(CallbackChild.CallbackProperty), UpdatedInheritedValue);
        owner.RemoveLogical(child);
        await Assert.That(transferredSource).IsEqualTo(LocalWinnerValue);
        await Assert.That(transferred && inherited).IsTrue();
    }

    /// <summary>Captures the actual original exception without replacing it.</summary>
    /// <param name="operation">The real protected-helper consumer operation.</param>
    /// <returns>The original exception, or null.</returns>
    private static Exception? CaptureFailure(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Invokes inherited-property comparisons through declared value equality.</summary>
    /// <param name="state">The retained application callback state.</param>
    private readonly struct ReentrantValue(ReentrantEquality? state) : IEquatable<ReentrantValue>
    {
        /// <summary>The retained one-shot callback state.</summary>
        private readonly ReentrantEquality? _state = state;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is ReentrantValue other && Equals(other);

        /// <inheritdoc/>
        public bool Equals(ReentrantValue other) => _state is null ? other._state is null : _state.Equals(other._state);

        /// <inheritdoc/>
        public override int GetHashCode() => _state?.GetHashCode() ?? 0;
    }

    /// <summary>Exposes actual protected logical-child operations.</summary>
    private class LogicalOwner : FrameworkElement
    {
        /// <summary>Identifies the genuinely inheritable callback-reentry probe value.</summary>
        internal static readonly DependencyProperty InheritedProbeProperty = DependencyProperty.RegisterAttached(
            "LogicalOwnershipProbe",
            typeof(int),
            typeof(LogicalOwner),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>Stores the actual derived content-model membership.</summary>
        private readonly List<object> _children = [];

        /// <summary>Gets whether the framework base invents no content-model storage.</summary>
        internal bool BaseChildrenAreEmpty => base.LogicalChildren is null;

        /// <inheritdoc/>
        protected override IEnumerator LogicalChildren => _children.GetEnumerator();

        /// <summary>Publishes derived membership before framework parent callbacks.</summary>
        /// <param name="child">The actual logical child.</param>
        internal void AddLogical(object? child)
        {
            VerifyAccess();
            (child as DependencyObject)?.VerifyAccess();
            if (child is null)
            {
                AddLogicalChild(null);
                return;
            }

            _children.Add(child);
            try
            {
                AddLogicalChild(child);
            }
            catch
            {
                if (!(child is FrameworkElement element && ReferenceEquals(element.Parent, this)) &&
                    !(child is FrameworkContentElement content && ReferenceEquals(content.Parent, this)))
                {
                    RemoveIdentity(child);
                }

                throw;
            }
        }

        /// <summary>Removes derived membership before framework removal callbacks.</summary>
        /// <param name="child">The actual logical child.</param>
        internal void RemoveLogical(object? child)
        {
            VerifyAccess();
            (child as DependencyObject)?.VerifyAccess();
            if (child is not null)
            {
                RemoveIdentity(child);
            }

            RemoveLogicalChild(child);
        }

        /// <summary>Exercises the genuine protected visual insertion contract.</summary>
        /// <param name="child">The optional visual child.</param>
        internal void AddVisual(Visual? child) => AddVisualChild(child);

        /// <summary>Exercises the genuine protected visual removal contract.</summary>
        /// <param name="child">The optional visual child.</param>
        internal void RemoveVisual(Visual? child) => RemoveVisualChild(child);

        /// <summary>Observes the actual derived logical enumerator.</summary>
        /// <returns>The actual logical children.</returns>
        internal object[] ReadLogicalChildren()
        {
            var children = new List<object>();
            var iterator = LogicalChildren;
            while (iterator.MoveNext())
            {
                children.Add(iterator.Current);
            }

            return [.. children];
        }

        /// <summary>Removes only the exact stored identity after callback reentry.</summary>
        /// <param name="child">The actual logical child.</param>
        private void RemoveIdentity(object child)
        {
            for (var index = 0; index < _children.Count; index++)
            {
                if (ReferenceEquals(_children[index], child))
                {
                    _children.RemoveAt(index);
                    return;
                }
            }
        }
    }

    /// <summary>Exposes the existing additive virtual getter's supported reentry boundary.</summary>
    private sealed class ReadingOwner : LogicalOwner
    {
        /// <summary>Gets or sets the actual property whose source read triggers reentry.</summary>
        internal DependencyProperty ReadProperty { get; set; } = DataContextProperty;

        /// <summary>Gets or sets one source-read action without retaining it after invocation.</summary>
        internal Action? ReadAction { get; set; }

        /// <inheritdoc/>
        protected override object? GetValueCore(DependencyProperty dp)
        {
            var value = base.GetValueCore(dp);
            if (ReferenceEquals(dp, ReadProperty) && ReadAction is { } action)
            {
                ReadAction = null;
                action();
            }

            return value;
        }
    }

    /// <summary>Provides actual public validator/coercer callback boundaries without global retained graphs.</summary>
    private sealed class CallbackChild : FrameworkElement
    {
        /// <summary>Identifies an inheritable integer with a real coercion callback.</summary>
        internal static readonly DependencyProperty CallbackProperty = DependencyProperty.RegisterAttached(
            "LogicalCallback",
            typeof(int),
            typeof(CallbackChild),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits) { CoerceValueCallback = Coerce });

        /// <summary>Identifies an inheritable value type exercising user equality after coercion.</summary>
        internal static readonly DependencyProperty EqualityProperty = DependencyProperty.RegisterAttached(
            "LogicalEquality",
            typeof(ReentrantValue),
            typeof(CallbackChild),
            new FrameworkPropertyMetadata(default(ReentrantValue), FrameworkPropertyMetadataOptions.Inherits) { CoerceValueCallback = Coerce });

        /// <summary>Identifies an inheritable value with a real public validator.</summary>
        internal static readonly DependencyProperty ValidatedProperty = DependencyProperty.RegisterAttached(
            "LogicalValidated",
            typeof(int),
            typeof(CallbackChild),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits),
            Validate);

        /// <summary>Gets or sets the current synchronous test validator action.</summary>
        [field: ThreadStatic]
        internal static Action? ValidationAction { get; set; }

        /// <summary>Gets or sets one instance-specific coercion action.</summary>
        internal Action? CoerceAction { get; set; }

        /// <summary>Exercises the existing protected inherited-value extension from a foreign thread.</summary>
        /// <param name="value">The rejected foreign assignment.</param>
        internal void SetInheritedProbe(int value) => SetInheritedValue(CallbackProperty, value);

        /// <summary>Invokes an actual consumer coercer at most once.</summary>
        /// <param name="target">The real property target.</param>
        /// <param name="value">The requested effective value.</param>
        /// <returns>The unmodified requested value.</returns>
        private static object? Coerce(DependencyObject target, object? value)
        {
            if (target is CallbackChild child && child.CoerceAction is { } action)
            {
                child.CoerceAction = null;
                action();
            }

            return value;
        }

        /// <summary>Invokes one synchronous real value validator before accepting its value.</summary>
        /// <param name="value">The value being validated.</param>
        /// <returns>Whether the value is an integer.</returns>
        private static bool Validate(object? value)
        {
            var action = ValidationAction;
            ValidationAction = null;
            action?.Invoke();
            return value is int;
        }
    }

    /// <summary>Publishes actual source changes during inherited coercion.</summary>
    private sealed class CallbackSource : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the real observed source value.</summary>
        public int Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        }
    }

    /// <summary>Provides an owning text callback that fails independently of its descendant.</summary>
    private sealed class FailureSpan : Span
    {
        /// <summary>Identifies an actual inheritable formatting callback shared by the subtree.</summary>
        internal static readonly DependencyProperty FailureProperty = DependencyProperty.RegisterAttached(
            "LogicalTextFailure",
            typeof(int),
            typeof(FailureSpan),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits) { CoerceValueCallback = Coerce });

        /// <summary>Gets or sets the one original owning callback error.</summary>
        internal Exception? Failure { get; set; }

        /// <summary>Invokes independently armed real text coercion callbacks.</summary>
        /// <param name="target">The actual formatting target.</param>
        /// <param name="value">The inherited value.</param>
        /// <returns>The unchanged effective value.</returns>
        private static object? Coerce(DependencyObject target, object? value)
        {
            Exception? failure = null;
            if (target is FailureSpan span)
            {
                failure = span.Failure;
                span.Failure = null;
            }
            else if (target is FailureRun run)
            {
                run.CoercionCount++;
                failure = run.Failure;
                run.Failure = null;
            }

            if (failure is not null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
            }

            return value;
        }
    }

    /// <summary>Provides the independently failing descendant text callback.</summary>
    private sealed class FailureRun : Run
    {
        /// <summary>Gets or sets the one later descendant error.</summary>
        internal Exception? Failure { get; set; }

        /// <summary>Gets or sets the number of actual descendant coercion invocations.</summary>
        internal int CoercionCount { get; set; }
    }

    /// <summary>Invokes supported user code from the late equality comparison.</summary>
    private sealed class ReentrantEquality
    {
        /// <summary>Gets or sets the action armed by the child's real coercion callback.</summary>
        internal Action? Action { get; set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            var action = Action;
            Action = null;
            action?.Invoke();
            return ReferenceEquals(this, obj);
        }

        /// <inheritdoc/>
        public override int GetHashCode() => 0;
    }

    /// <summary>Exercises mixed ancestry through plain visuals with no framework base.</summary>
    private sealed class VisualProbe : Visual
    {
        /// <summary>Attaches the actual child through the canonical protected helper.</summary>
        /// <param name="child">The actual visual child.</param>
        internal void Attach(Visual child) => AddVisualChild(child);

        /// <summary>Detaches the actual child through the canonical protected helper.</summary>
        /// <param name="child">The actual visual child.</param>
        internal void Detach(Visual child) => RemoveVisualChild(child);
    }
}
