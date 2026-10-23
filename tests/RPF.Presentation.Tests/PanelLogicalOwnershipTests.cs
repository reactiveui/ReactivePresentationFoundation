// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks actual panel storage and both parent routes during joint transactions.</summary>
[NotInParallel]
public sealed class PanelLogicalOwnershipTests
{
    /// <summary>The child count added while replacement callbacks grow the collection.</summary>
    private const int ReplacementGrowthCount = 16;

    /// <summary>The empty collection count and initial event count.</summary>
    private const int EmptyCount = 0;

    /// <summary>The first child index.</summary>
    private const int FirstChildIndex = 0;

    /// <summary>The count of one retained child or callback.</summary>
    private const int SingleChildCount = 1;

    /// <summary>The number of context and physical callbacks from the full mutation sequence.</summary>
    private const int MutationCallbackCount = 6;

    /// <summary>The number of children initialized by the full mutation sequence.</summary>
    private const int MutationInitializedCount = 3;

    /// <summary>The number of physical callbacks from replacement completion.</summary>
    private const int ReplacementCallbackCount = 2;

    /// <summary>The expected parameter name for markup argument validation.</summary>
    private const string ValueParameterName = "value";

    /// <summary>Markup additions use the actual normal panel logical content model.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkupChildOwnsBothParentsAndAppearsInLogicalTree()
    {
        var panel = new Grid();
        var child = new Border { Name = "actualChild" };
        var receiver = (IAddChild)panel;
        receiver.AddChild(child);
        receiver.AddText(null!);
        receiver.AddText(string.Empty);
        receiver.AddText(" \t\r\n\u2003");
        var coherent = Owns(panel, child) && ReferenceEquals(LogicalTreeHelper.GetParent(child), panel) &&
            ReferenceEquals(LogicalTreeHelper.FindLogicalNode(panel, child.Name), child);
        var nullError = Capture(() => receiver.AddChild(null!));
        var typeError = Capture(() => receiver.AddChild(new()));
        var textError = Capture(() => receiver.AddText("content"));
        await Assert.That(coherent).IsTrue();
        await Assert.That(nullError is ArgumentNullException { ParamName: ValueParameterName }).IsTrue();
        await Assert.That(typeError is ArgumentException { ParamName: ValueParameterName }).IsTrue();
        await Assert.That(textError is ArgumentException { ParamName: null }).IsTrue();
    }

    /// <summary>Insertion, replacement, removal and clear publish only complete joint ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryMutationCommitsAllPointersBeforeCallbacks()
    {
        var panel = new Grid { DataContext = new() };
        var first = new CallbackChild();
        var second = new CallbackChild();
        var third = new CallbackChild();
        var coherent = true;
        var context = EmptyCount;
        var physical = EmptyCount;
        var initialized = EmptyCount;
        foreach (var child in new[] { first, second, third })
        {
            child.DataContextChanged += (_, _) =>
            {
                context++;
                coherent &= IsCoherent(panel, child);
            };
            child.ParentAction = () =>
            {
                physical++;
                coherent &= IsCoherent(panel, child);
            };
            child.Initialized += (_, _) =>
            {
                initialized++;
                coherent &= Owns(panel, child);
            };
        }

        _ = panel.Children.Add(first);
        panel.Children.Insert(FirstChildIndex, second);
        first.ParentAction = () =>
        {
            physical++;
            coherent &= Detached(first) && Owns(panel, third) && panel.Children.Count == ReplacementCallbackCount;
        };
        panel.Children[SingleChildCount] = third;
        panel.Children.RemoveAt(FirstChildIndex);
        panel.Children.Clear();
        await Assert.That(coherent && Detached(first) && Detached(second) && Detached(third)).IsTrue();
        await Assert.That(context).IsEqualTo(MutationCallbackCount);
        await Assert.That(physical).IsEqualTo(MutationCallbackCount);
        await Assert.That(initialized).IsEqualTo(MutationInitializedCount);
    }

    /// <summary>Context reentry removes and reparents an inserted child before its old physical publication.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextReparentingCannotRestoreAGhostLogicalOwner()
    {
        var first = new Grid { DataContext = new() };
        var second = new Grid();
        var child = new CallbackChild();
        var moved = false;
        child.DataContextChanged += (_, _) =>
        {
            if (moved)
            {
                return;
            }

            moved = true;
            _ = first.Children.Remove(child);
            _ = second.Children.Add(child);
        };
        var initialized = EmptyCount;
        child.Initialized += (_, _) => initialized++;
        _ = first.Children.Add(child);
        await Assert.That(first.Children.Count == EmptyCount && first.VisualChildren.Count == EmptyCount &&
            Owns(second, child)).IsTrue();
        await Assert.That(initialized).IsEqualTo(SingleChildCount);
    }

    /// <summary>A replacement callback can remove the proposed child and grow storage without stale attachment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementRemovalAndGrowthKeepTheCallbackWinner()
    {
        var panel = new Grid { DataContext = new() };
        var previous = new CallbackChild();
        var proposed = new CallbackChild();
        var winner = new CallbackChild();
        _ = panel.Children.Add(previous);
        var initialized = EmptyCount;
        var initializedDuringRemoval = false;
        var initializedAfterRemoval = EmptyCount;
        var lateDescendant = new FrameworkElement();
        proposed.Initialized += (_, _) =>
        {
            initialized++;
            initializedDuringRemoval = Detached(proposed) && Owns(panel, winner);
        };
        previous.DataContextChanged += (_, _) =>
        {
            panel.Children[FirstChildIndex] = winner;
            initializedAfterRemoval = initialized;

            // Logical detachment is its own initialization boundary. A descendant added
            // afterward must not be completed by the abandoned outer attachment.
            proposed.AttachRaw(lateDescendant);
            for (var index = EmptyCount; index < ReplacementGrowthCount; index++)
            {
                _ = panel.Children.Add(new Border());
            }
        };
        panel.Children[FirstChildIndex] = proposed;
        await Assert.That(panel.Children.Count == ReplacementGrowthCount + SingleChildCount && Owns(panel, winner) &&
            Detached(previous) && Detached(proposed)).IsTrue();
        await Assert.That(initializedDuringRemoval &&
            !lateDescendant.IsInitialized && ReferenceEquals(lateDescendant.VisualParent, proposed)).IsTrue();
        await Assert.That(initializedAfterRemoval).IsEqualTo(SingleChildCount);
        await Assert.That(initialized).IsEqualTo(initializedAfterRemoval);
    }

    /// <summary>Clear detaches every snapshot child before callbacks and retains reentrant additions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearSnapshotDoesNotDetachNewCallbackChildren()
    {
        var panel = new Grid { DataContext = new() };
        var first = new CallbackChild();
        var second = new CallbackChild();
        var added = new CallbackChild();
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        var coherent = false;
        first.DataContextChanged += (_, _) =>
        {
            coherent = panel.Children.Count == EmptyCount && panel.VisualChildren.Count == EmptyCount && Detached(first) && Detached(second);
            _ = panel.Children.Add(added);
        };
        panel.Children.Clear();
        await Assert.That(coherent && panel.Children.Count == SingleChildCount && Owns(panel, added) &&
            Detached(first) && Detached(second)).IsTrue();
    }

    /// <summary>Pending clear notifications cannot clear a snapshot child's newer actual owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearCallbackReparentsPendingSnapshotChild()
    {
        var panel = new Grid { DataContext = new() };
        var destination = new Grid { DataContext = new() };
        var first = new CallbackChild();
        var second = new CallbackChild();
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        var moved = false;
        first.DataContextChanged += (_, _) =>
        {
            moved = Detached(second);
            _ = destination.Children.Add(second);
        };
        var physical = EmptyCount;
        second.ParentAction = () => physical++;
        panel.Children.Clear();
        await Assert.That(moved && panel.Children.Count == EmptyCount && panel.VisualChildren.Count == EmptyCount &&
            Detached(first) && Owns(destination, second)).IsTrue();
        await Assert.That(physical).IsEqualTo(SingleChildCount);
    }

    /// <summary>The first exact failure survives while replacement notifications and initialization continue.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstFailureDoesNotAbandonReplacementPhases()
    {
        var panel = new Grid { DataContext = new() };
        var previous = new CallbackChild();
        var next = new CallbackChild();
        _ = panel.Children.Add(previous);
        var first = new InvalidOperationException("logical-first");
        var second = new InvalidOperationException("physical-second");
        var physical = EmptyCount;
        var initialized = EmptyCount;
        previous.DataContextChanged += (_, _) => throw first;
        previous.ParentAction = () =>
        {
            physical++;
            throw second;
        };
        next.ParentAction = () => physical++;
        next.Initialized += (_, _) => initialized++;
        var error = Capture(() => panel.Children[FirstChildIndex] = next);
        await Assert.That(ReferenceEquals(error, first) && Detached(previous) && Owns(panel, next)).IsTrue();
        await Assert.That(physical).IsEqualTo(ReplacementCallbackCount);
        await Assert.That(initialized).IsEqualTo(SingleChildCount);
    }

    /// <summary>A clear failure cannot abandon later snapshot notifications.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearFailurePreservesExactErrorAndProgressesOtherChildren()
    {
        var panel = new Grid { DataContext = new() };
        var first = new CallbackChild();
        var second = new CallbackChild();
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        var failure = new InvalidOperationException("clear-first");
        var physical = EmptyCount;
        first.DataContextChanged += (_, _) => throw failure;
        first.ParentAction = () => physical++;
        second.ParentAction = () => physical++;
        var error = Capture(panel.Children.Clear);
        await Assert.That(ReferenceEquals(error, failure) && Detached(first) && Detached(second) &&
            panel.Children.Count == EmptyCount).IsTrue();
        await Assert.That(physical).IsEqualTo(ReplacementCallbackCount);
    }

    /// <summary>Physical callback reentry cannot leave the old panel as logical owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PhysicalReparentingKeepsTheLatestJointOwner()
    {
        var first = new Grid();
        var second = new Grid();
        var child = new CallbackChild();
        var moved = false;
        var initialized = EmptyCount;
        child.Initialized += (_, _) => initialized++;
        child.ParentAction = () =>
        {
            if (moved || !ReferenceEquals(child.VisualParent, first))
            {
                return;
            }

            moved = true;
            _ = first.Children.Remove(child);
            _ = second.Children.Add(child);
        };
        _ = first.Children.Add(child);
        await Assert.That(first.Children.Count == EmptyCount && first.VisualChildren.Count == EmptyCount &&
            Owns(second, child)).IsTrue();
        await Assert.That(initialized).IsEqualTo(SingleChildCount);
    }

    /// <summary>A same-owner logical child acquires visual membership without repeated initialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MatchingPreownedLogicalChildCanAcquireVisualMembership()
    {
        var panel = new LogicalPanel();
        var child = new CallbackChild();
        var initialized = EmptyCount;
        child.Initialized += (_, _) => initialized++;
        panel.Adopt(child);
        var preowned = ReferenceEquals(child.Parent, panel) && child.VisualParent is null;
        var error = Capture(() => panel.Children.Add(child));
        await Assert.That(preowned && error is null && Owns(panel, child)).IsTrue();
        await Assert.That(initialized).IsEqualTo(SingleChildCount);
    }

    /// <summary>Logical preownership must match the actual target panel before any collection mutation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignLogicalParentRejectsWithoutChangingCurrentChildren()
    {
        var logical = new LogicalOwner();
        var child = new CallbackChild();
        logical.Adopt(child);
        var target = new Grid();
        var previous = new Border();
        _ = target.Children.Add(previous);
        var addError = Capture(() => target.Children.Add(child));
        var replaceError = Capture(() => target.Children[FirstChildIndex] = child);
        await Assert.That(addError is InvalidOperationException && replaceError is InvalidOperationException &&
            Owns(target, previous) && target.Children.Count == SingleChildCount && ReferenceEquals(child.Parent, logical) && child.VisualParent is null).IsTrue();
    }

    /// <summary>Checks retained collections by reference and both parent pointers.</summary>
    /// <param name="panel">The expected actual owner.</param>
    /// <param name="child">The child whose complete ownership is inspected.</param>
    /// <returns>Whether all retained structures identify the expected owner.</returns>
    private static bool Owns(Panel panel, FrameworkElement child) => ReferenceEquals(child.Parent, panel) &&
        ReferenceEquals(child.VisualParent, panel) && ContainsReference(panel.Children, child) &&
        ContainsReference(panel.VisualChildren, child) && ContainsReference(LogicalTreeHelper.GetChildren(panel), child);

    /// <summary>Checks the complete detached state.</summary>
    /// <param name="child">The child whose parent routes are inspected.</param>
    /// <returns>Whether both actual parents are absent.</returns>
    private static bool Detached(FrameworkElement child) => child.Parent is null && child.VisualParent is null;

    /// <summary>Accepts only completely attached or completely detached states.</summary>
    /// <param name="panel">The owner whose collection is inspected.</param>
    /// <param name="child">The changed child.</param>
    /// <returns>Whether pointers and actual collections agree.</returns>
    private static bool IsCoherent(Panel panel, FrameworkElement child) => Detached(child)
        ? !ContainsReference(panel.Children, child) && !ContainsReference(panel.VisualChildren, child)
        : Owns(panel, child);

    /// <summary>Finds an identity without calling application equality or using LINQ.</summary>
    /// <param name="children">The actual retained children.</param>
    /// <param name="child">The identity to locate.</param>
    /// <returns>Whether the exact child appears in the retained route.</returns>
    private static bool ContainsReference(IEnumerable children, object child)
    {
        foreach (var entry in children)
        {
            if (ReferenceEquals(entry, child))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Captures the exact thrown exception.</summary>
    /// <param name="operation">The real mutation to invoke.</param>
    /// <returns>The exact failure, or null after success.</returns>
    private static Exception? Capture(Action operation)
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

    /// <summary>Exposes the physical callback without mocking actual ownership.</summary>
    private sealed class CallbackChild : FrameworkElement
    {
        /// <summary>Gets or sets the callback invoked after the actual framework parent phases.</summary>
        internal Action? ParentAction { get; set; }

        /// <summary>Adds an actual descendant without an automatic initialization boundary.</summary>
        /// <param name="child">The fresh retained descendant.</param>
        internal void AttachRaw(Visual child) => AddVisualChild(child);

        /// <summary>Observes the committed actual ownership.</summary>
        protected override void OnVisualParentChanged()
        {
            base.OnVisualParentChanged();
            ParentAction?.Invoke();
        }
    }

    /// <summary>Permits matching logical ownership to precede normal visual membership.</summary>
    private sealed class LogicalPanel : Panel
    {
        /// <summary>Establishes actual protected logical ownership.</summary>
        /// <param name="child">The logical child to adopt.</param>
        internal void Adopt(FrameworkElement child) => AddLogicalChild(child);
    }

    /// <summary>Exposes real logical ownership for preflight rejection.</summary>
    private sealed class LogicalOwner : FrameworkElement
    {
        /// <summary>Establishes actual protected logical ownership.</summary>
        /// <param name="child">The logical child to adopt.</param>
        internal void Adopt(FrameworkElement child) => AddLogicalChild(child);
    }
}
