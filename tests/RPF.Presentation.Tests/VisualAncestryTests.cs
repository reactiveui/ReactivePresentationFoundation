// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises physical visual ancestry without changing ownership or retaining queried graphs.</summary>
[NotInParallel]
public sealed class VisualAncestryTests
{
    /// <summary>Exercises a deep iterative query without requiring a recursive query stack.</summary>
    private const int ChainDepth = 512;

    /// <summary>Bounds foreign-thread observations.</summary>
    private const int ThreadTimeoutSeconds = 5;

    /// <summary>Bounds collection attempts for weak-lifetime observations.</summary>
    private const int CollectionAttempts = 6;

    /// <summary>Queries transitive, reverse, sibling and unrelated physical relationships.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelatedAndDisconnectedQueriesUseActualParents()
    {
        OwnedVisual root = new();
        OwnedVisual left = new();
        OwnedVisual right = new();
        OwnedVisual leaf = new();
        OwnedVisual unrelated = new();
        root.Append(left);
        root.Append(right);
        left.Append(leaf);
        var forward = root.IsAncestorOf(leaf) && leaf.IsDescendantOf(root);
        var reverse = leaf.IsAncestorOf(root) || root.IsDescendantOf(leaf);
        var siblings = ReferenceEquals(left.FindCommonVisualAncestor(right), root);
        var parent = ReferenceEquals(leaf.FindCommonVisualAncestor(left), left);
        var disconnected = leaf.FindCommonVisualAncestor(unrelated) is null && !root.IsAncestorOf(unrelated);
        await Assert.That(forward).IsTrue();
        await Assert.That(reverse).IsFalse();
        await Assert.That(siblings && parent && disconnected).IsTrue();
    }

    /// <summary>The explicit provisional RPF policy includes the receiver itself, pending a native WPF oracle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProvisionalSelfPolicyIncludesReceiver()
    {
        OwnedVisual visual = new();
        var ancestor = visual.IsAncestorOf(visual);
        var descendant = visual.IsDescendantOf(visual);
        var common = ReferenceEquals(visual.FindCommonVisualAncestor(visual), visual);
        await Assert.That(ancestor && descendant && common).IsTrue();
    }

    /// <summary>Queries follow physical ownership even when custom declared children are hidden.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenDeclaredChildrenDoNotHidePhysicalAncestry()
    {
        OwnedVisual root = new() { HideChildren = true };
        OwnedVisual child = new();
        root.Append(child);
        var hidden = VisualTreeHelper.GetChildrenCount(root) == 0;
        var physical = root.IsAncestorOf(child) && child.IsDescendantOf(root);
        root.Remove(child);
        var detached = !root.IsAncestorOf(child) && root.FindCommonVisualAncestor(child) is null;
        await Assert.That(hidden && physical && detached).IsTrue();
    }

    /// <summary>Logical ownership does not replace the physical ancestry route.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LogicalAndPhysicalParentsRemainDistinct()
    {
        LogicalOwner logical = new();
        OwnedVisual physical = new();
        FrameworkElement child = new();
        logical.Add(child);
        physical.Append(child);
        var logicalParent = ReferenceEquals(child.Parent, logical);
        var physicalParent = ReferenceEquals(VisualTreeHelper.GetParent(child), physical);
        var queries = physical.IsAncestorOf(child) && child.IsDescendantOf(physical) && !logical.IsAncestorOf(child);
        await Assert.That(logicalParent && physicalParent && queries).IsTrue();
    }

    /// <summary>The existing 3D ownership bridge participates in the actual 2D ancestry queries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ViewportBridgeParticipatesInCommonAncestry()
    {
        OwnedVisual root = new();
        OwnedVisual sibling = new();
        Viewport3DVisual viewport = new();
        ModelVisual3D model = new();
        ModelVisual3D leaf = new();
        root.Append(viewport);
        root.Append(sibling);
        viewport.Children.Add(model);
        model.Children.Add(leaf);
        var ancestor = root.IsAncestorOf(leaf) && viewport.IsAncestorOf(leaf);
        var common = ReferenceEquals(sibling.FindCommonVisualAncestor(leaf), root) && ReferenceEquals(viewport.FindCommonVisualAncestor(leaf), viewport);
        var reverse = root.IsDescendantOf(leaf);
        await Assert.That(ancestor && common).IsTrue();
        await Assert.That(reverse).IsFalse();
    }

    /// <summary>A reentrant reparent callback observes the latest committed physical graph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantReparentQueriesObserveLatestOwner()
    {
        OwnedVisual first = new();
        OwnedVisual second = new();
        OwnedVisual child = new();
        var observed = false;
        child.ParentChanged = () =>
        {
            if (!ReferenceEquals(VisualTreeHelper.GetParent(child), first))
            {
                return;
            }

            first.Remove(child);
            second.Append(child);
            observed = second.IsAncestorOf(child) && !first.IsAncestorOf(child) && ReferenceEquals(child.FindCommonVisualAncestor(second), second);
        };
        first.Append(child);
        var final = ReferenceEquals(VisualTreeHelper.GetParent(child), second) && second.IsAncestorOf(child) && !first.IsAncestorOf(child);
        await Assert.That(observed && final).IsTrue();
    }

    /// <summary>Depth alignment handles either endpoint being deeper without recursive traversal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeepQueriesAlignBothDirections()
    {
        OwnedVisual root = new();
        var leaf = root;
        for (var index = 0; index < ChainDepth; index++)
        {
            OwnedVisual next = new();
            leaf.Append(next);
            leaf = next;
        }

        var queries = root.IsAncestorOf(leaf) && leaf.IsDescendantOf(root) &&
            ReferenceEquals(root.FindCommonVisualAncestor(leaf), root) && ReferenceEquals(leaf.FindCommonVisualAncestor(root), root);
        await Assert.That(queries).IsTrue();
    }

    /// <summary>Provisional null/type validation preserves canonical parameter names for all three methods.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProvisionalArgumentPolicyRejectsNullAndNonvisualValues()
    {
        OwnedVisual root = new();
        DependencyObject invalid = new();
        var nulls = new[]
        {
            Capture(() => root.IsAncestorOf(null)),
            Capture(() => root.IsDescendantOf(null)),
            Capture(() => root.FindCommonVisualAncestor(null)),
        };
        var types = new[]
        {
            Capture(() => root.IsAncestorOf(invalid)),
            Capture(() => root.IsDescendantOf(invalid)),
            Capture(() => root.FindCommonVisualAncestor(invalid)),
        };
        var valid = MatchesArgumentFailures(nulls, types);
        await Assert.That(valid).IsTrue();
    }

    /// <summary>Receiver access is checked before null validation and self fast paths under the provisional policy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProvisionalReceiverAccessPrecedesNullAndIdentity()
    {
        OwnedVisual root = new();
        var errors = OnForeignThread(() => new[]
        {
            Capture(() => root.IsAncestorOf(root)),
            Capture(() => root.IsDescendantOf(root)),
            Capture(() => root.FindCommonVisualAncestor(root)),
            Capture(() => root.IsAncestorOf(null)),
        });
        await Assert.That(Array.TrueForAll(errors, static error => error is InvalidOperationException)).IsTrue();
    }

    /// <summary>Foreign admitted visual arguments are checked before traversal while invalid types are rejected first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProvisionalArgumentAccessIsCheckedBeforeTraversal()
    {
        OwnedVisual root = new();
        var foreign = OnForeignThread(static () => new OwnedVisual());
        var invalid = OnForeignThread(static () => new DependencyObject());
        var errors = new[]
        {
            Capture(() => root.IsAncestorOf(foreign)),
            Capture(() => root.IsDescendantOf(foreign)),
            Capture(() => root.FindCommonVisualAncestor(foreign)),
        };
        var invalidError = Capture(() => root.IsAncestorOf(invalid));
        await Assert.That(Array.TrueForAll(errors, static error => error is InvalidOperationException)).IsTrue();
        await Assert.That(invalidError?.GetType() == typeof(ArgumentException)).IsTrue();
    }

    /// <summary>Query-only calls and detachment do not create retained ancestry caches.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueriesDoNotRetainCollectedGraphsOrDetachedOwners()
    {
        var graph = CreateWeakGraph();
        var detached = CreateDetachedGraph();
        object positive = new();
        WeakReference positiveReference = new(positive);
        for (var attempt = 0; attempt < CollectionAttempts; attempt++)
        {
            CollectGraphReferences();
        }

        var collected = !graph.Parent.IsAlive && !graph.Child.IsAlive && !detached.Parent.IsAlive;
        var positiveAlive = positiveReference.IsAlive;
        GC.KeepAlive(positive);
        GC.KeepAlive(detached.Child);
        await Assert.That(collected && positiveAlive).IsTrue();
    }

    /// <summary>Builds and queries a graph whose only remaining references are weak.</summary>
    /// <returns>The weak parent and child references.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Parent, WeakReference Child) CreateWeakGraph()
    {
        OwnedVisual parent = new();
        OwnedVisual child = new();
        parent.Append(child);
        _ = parent.IsAncestorOf(child);
        _ = child.IsDescendantOf(parent);
        _ = child.FindCommonVisualAncestor(parent);
        return (new(parent), new(child));
    }

    /// <summary>Retains a detached child after querying its former owner.</summary>
    /// <returns>The retained child and weak previous owner.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (OwnedVisual Child, WeakReference Parent) CreateDetachedGraph()
    {
        OwnedVisual parent = new();
        OwnedVisual child = new();
        parent.Append(child);
        parent.Remove(child);
        _ = child.FindCommonVisualAncestor(parent);
        return (child, new(parent));
    }

    /// <summary>Captures an expected query failure without changing the graph.</summary>
    /// <param name="operation">The query operation.</param>
    /// <returns>The original failure, or null.</returns>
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

    /// <summary>Checks exact provisional exception types and canonical argument names.</summary>
    /// <param name="nulls">The null-argument failures.</param>
    /// <param name="types">The nonvisual-argument failures.</param>
    /// <returns>Whether every failure preserves its policy and argument identity.</returns>
    private static bool MatchesArgumentFailures(Exception?[] nulls, Exception?[] types)
    {
        var names = new[] { "descendant", "ancestor", "otherVisual" };
        for (var index = 0; index < names.Length; index++)
        {
            if (nulls[index] is not ArgumentNullException nullArgument || nullArgument.ParamName != names[index])
            {
                return false;
            }

            if (types[index] is not ArgumentException typeArgument || typeArgument.GetType() != typeof(ArgumentException) || typeArgument.ParamName != names[index])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Forces deterministic collection for the weak query-cache lifetime regression.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1021", Justification = "Forced collection is required to prove that ancestry queries retain no graph or detached owner.")]
    private static void CollectGraphReferences()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Runs a bounded observation on a guaranteed different thread.</summary>
    /// <typeparam name="T">The observation result type.</typeparam>
    /// <param name="operation">The foreign-thread observation.</param>
    /// <returns>The completed observation.</returns>
    private static T OnForeignThread<T>(Func<T> operation)
    {
        T? result = default;
        Exception? failure = null;
        Thread thread = new(() =>
        {
            try
            {
                result = operation();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(ThreadTimeoutSeconds)))
        {
            throw new TimeoutException("The foreign-thread ancestry observation timed out.");
        }

        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result!;
    }

    /// <summary>Owns a canonical custom visual storage slot for actual graph tests.</summary>
    private sealed class OwnedVisual : Visual
    {
        /// <summary>Stores declared children independently from RPF's retained parent bookkeeping.</summary>
        private readonly List<Visual> _children = [];

        /// <summary>Gets whether enumeration deliberately hides retained physical children.</summary>
        public bool HideChildren { get; init; }

        /// <summary>Gets or sets the synchronous parent callback.</summary>
        public Action? ParentChanged { get; set; }

        /// <inheritdoc/>
        protected override int VisualChildrenCount => HideChildren ? 0 : _children.Count;

        /// <summary>Publishes a valid custom child and establishes physical ownership.</summary>
        /// <param name="child">The unparented child.</param>
        public void Append(Visual child)
        {
            _children.Add(child);
            AddVisualChild(child);
        }

        /// <summary>Removes physical ownership and the declared custom child slot.</summary>
        /// <param name="child">The current child.</param>
        public void Remove(Visual child)
        {
            RemoveVisualChild(child);
            _ = _children.Remove(child);
        }

        /// <inheritdoc/>
        protected override Visual GetVisualChild(int index) => _children[index];

        /// <inheritdoc/>
        protected override void OnVisualParentChanged(DependencyObject oldParent)
        {
            base.OnVisualParentChanged(oldParent);
            ParentChanged?.Invoke();
        }
    }

    /// <summary>Publishes logical-only ownership for physical-route regression coverage.</summary>
    private sealed class LogicalOwner : FrameworkElement
    {
        /// <summary>Establishes a logical relationship without adding a visual child.</summary>
        /// <param name="child">The logical child.</param>
        public void Add(object child) => AddLogicalChild(child);
    }
}
