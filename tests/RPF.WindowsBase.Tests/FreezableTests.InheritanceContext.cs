// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks inheritance contexts and the lifetime of graph ownership.</summary>
public sealed partial class FreezableTests
{
    /// <summary>A singleton context retains its owner until detachment or immutable publication.</summary>
    /// <param name="freeze">Whether freezing releases the singleton instead of explicit detachment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LiveChildRetainsSingletonOwnerUntilReleased(bool freeze)
    {
        // WPF v10.0.0 Freezable.cs:1244-1267 stores the singleton context strongly.
        var child = new GraphNode();
        var owner = AttachAbandonedOwner(child);
        CollectOwners();
        var retained = IsOwnerAlive(owner);
        var contextMatches = ContextMatchesOwner(child, owner);
        var released = ReleaseOwner(child, owner, freeze);
        CollectOwners();
        var collected = !IsOwnerAlive(owner);
        var context = GetContext(child);
        GC.KeepAlive(child);
        await Assert.That(retained).IsTrue();
        await Assert.That(contextMatches).IsTrue();
        await Assert.That(released).IsTrue();
        await Assert.That(collected).IsTrue();
        await Assert.That(context).IsNull();
    }

    /// <summary>Converting to a list makes even one remaining owner's context weak.</summary>
    /// <param name="removeFirst">Whether one of the owner's two edges is removed before collection.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ContextListDoesNotRetainSameOwner(bool removeFirst)
    {
        // WPF v10.0.0 Freezable.cs:1220-1221 converts strong singleton storage to weak entries.
        // RemoveContextInformation:1048-1084 never promotes a one-entry list to a singleton.
        var child = new GraphNode();
        var owner = AttachAbandonedOwnerWithTwoEdges(child, removeFirst);
        CollectOwners();
        var collected = !IsOwnerAlive(owner);
        child.Value = 1;
        var context = GetContext(child);
        GC.KeepAlive(child);
        await Assert.That(collected).IsTrue();
        await Assert.That(context).IsNull();
    }

    /// <summary>Pruning every dead context resets list storage so the next singleton retains its owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutationPruningEmptyContextListRestoresStrongSingletonStorage()
    {
        // WPF v10.0.0 Freezable.cs:587 prunes contexts on mutation.
        // PruneContexts:1332-1339 removes an empty list, clearing its flag at :1129.
        var child = new GraphNode();
        var previous = AttachAbandonedOwnerWithTwoEdges(child, false);
        CollectOwners();
        var previousCollected = !IsOwnerAlive(previous);
        child.Value = 1;
        var replacement = AttachAbandonedOwner(child);
        CollectOwners();
        var replacementRetained = IsOwnerAlive(replacement);
        var contextMatches = ContextMatchesOwner(child, replacement);
        var released = ReleaseOwner(child, replacement, false);
        CollectOwners();
        var replacementCollected = !IsOwnerAlive(replacement);
        GC.KeepAlive(child);
        await Assert.That(previousCollected).IsTrue();
        await Assert.That(replacementRetained).IsTrue();
        await Assert.That(contextMatches).IsTrue();
        await Assert.That(released).IsTrue();
        await Assert.That(replacementCollected).IsTrue();
    }

    /// <summary>Reading or adding to a dead context list preserves weak storage until mutation empties it.</summary>
    /// <param name="readContext">Whether to inspect the empty inheritance context before adding an owner.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AddingToDeadContextListKeepsNewOwnerWeak(bool readContext)
    {
        // WPF v10.0.0 Freezable.cs:1326-1328 inserts before pruning, keeping the list nonempty.
        // InheritanceContext:1735-1751 only reads weak entries and does not reset list storage.
        var child = new GraphNode();
        var previous = AttachAbandonedOwnerWithTwoEdges(child, false);
        CollectOwners();
        var previousCollected = !IsOwnerAlive(previous);
        var context = readContext ? GetContext(child) : null;
        var replacement = AttachAbandonedOwner(child);
        CollectOwners();
        var replacementCollected = !IsOwnerAlive(replacement);
        GC.KeepAlive(child);
        await Assert.That(previousCollected).IsTrue();
        await Assert.That(context).IsNull();
        await Assert.That(replacementCollected).IsTrue();
    }

    /// <summary>Dead weak links are pruned, while multiple-context ambiguity survives detachment and reattachment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatedAbandonedOwnersArePrunedOnMutation()
    {
        const int OwnerCount = 64;
        var child = new GraphNode();
        var abandoned = new List<WeakReference<GraphNode>>();
        for (var index = 0; index < OwnerCount; index++)
        {
            abandoned.Add(AttachAbandonedOwner(child));
        }

        CollectOwners();
        var collected = abandoned.TrueForAll(static owner => !IsOwnerAlive(owner));
        var live = new GraphNode { First = child };
        var notifications = 0;
        live.Changed += (_, _) => notifications++;
        child.Value = 1;
        var mutationNotifications = notifications;
        var links = typeof(Freezable).GetField("_owners", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(child);
        var retained = ((System.Collections.ICollection)links!).Count;
        var context = GetContext(child);
        live.First = null;
        var detachNotifications = notifications;
        child.Value = DistinctChildValue;
        var afterDetach = ((System.Collections.ICollection)links).Count;
        var detachedContext = GetContext(child);
        var replacement = AttachAbandonedOwner(child);
        CollectOwners();
        var replacementRetained = IsOwnerAlive(replacement);
        var replacementContext = GetContext(child);
        var released = ReleaseOwner(child, replacement, false);
        CollectOwners();
        var replacementCollected = !IsOwnerAlive(replacement);
        GC.KeepAlive(child);
        GC.KeepAlive(live);
        await Assert.That(collected).IsTrue();
        await Assert.That(retained).IsEqualTo(1);
        await Assert.That(mutationNotifications).IsEqualTo(1);
        await Assert.That(notifications).IsEqualTo(detachNotifications);

        // WPF v10.0.0 Freezable.cs:1287: "We can never leave this state once there".
        await Assert.That(context).IsNull();
        await Assert.That(afterDetach).IsEqualTo(0);
        await Assert.That(detachedContext).IsNull();
        await Assert.That(replacementRetained).IsTrue();
        await Assert.That(replacementContext).IsNull();
        await Assert.That(released).IsTrue();
        await Assert.That(replacementCollected).IsTrue();
    }

    /// <summary>Multiple properties on one owner share a context; multiple owners make the context ambiguous.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritanceContextTracksOwnerIdentityAndDetachment()
    {
        var child = new GraphNode();
        var first = new GraphNode { First = child, Second = child };
        var unique = GetContext(child);
        var second = new GraphNode { First = child };
        var ambiguous = GetContext(child);
        first.First = null;
        first.Second = null;
        var remaining = GetContext(child);
        second.First = null;
        var detached = GetContext(child);
        await Assert.That(unique).IsSameReferenceAs(first);
        await Assert.That(ambiguous).IsNull();

        // WPF v10.0.0 Freezable.AddContextToList permanently records multiple inheritance contexts.
        await Assert.That(remaining).IsNull();
        await Assert.That(detached).IsNull();
    }

    /// <summary>Freezing clears inactive Changed subscriptions that could otherwise retain an abandoned owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenGraphReleasesInactiveChangedHandlerTargets()
    {
        var root = new GraphNode();
        var captured = AttachCapturedOwner(root);
        root.Freeze();
        CollectOwners();
        var collected = !captured.TryGetTarget(out _);
        GC.KeepAlive(root);
        await Assert.That(collected).IsTrue();
    }

    /// <summary>A shareable frozen object does not retain its terminated creator dispatcher.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenGraphReleasesCreatorDispatcher()
    {
        var observation = RunOnNewThread(CreateDetachedGraph);
        CollectOwners();
        var collected = !observation.Dispatcher.TryGetTarget(out _);
        var detached = observation.Node.Dispatcher is null;
        var frozenValue = observation.Node.Value;
        GC.KeepAlive(observation.Node);
        await Assert.That(collected).IsTrue();
        await Assert.That(detached).IsTrue();
        await Assert.That(frozenValue).IsEqualTo(1);
    }

    /// <summary>Reads the internal inheritance context without exposing a new public API.</summary>
    /// <param name="node">The child object.</param>
    /// <returns>The unique context owner.</returns>
    private static DependencyObject? GetContext(GraphNode node) =>
        (DependencyObject?)typeof(Freezable).GetProperty("InheritanceContext", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(node);

    /// <summary>Allocates a parent outside the collecting method's local lifetimes.</summary>
    /// <param name="child">The live shared child.</param>
    /// <returns>The weak abandoned owner.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<GraphNode> AttachAbandonedOwner(GraphNode child)
    {
        var parent = new GraphNode { First = child };
        return new(parent);
    }

    /// <summary>Converts a singleton to a context list without leaving strong owner references on the collecting stack.</summary>
    /// <param name="child">The live shared child.</param>
    /// <param name="removeFirst">Whether to leave only the second weak context entry.</param>
    /// <returns>The weak abandoned owner.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<GraphNode> AttachAbandonedOwnerWithTwoEdges(GraphNode child, bool removeFirst)
    {
        var parent = new GraphNode { First = child, Second = child };
        if (removeFirst)
        {
            parent.First = null;
        }

        return new(parent);
    }

    /// <summary>Observes retention without extending an owner's lifetime in the collecting method.</summary>
    /// <param name="owner">The weak owner identity.</param>
    /// <returns>Whether the owner is still alive.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsOwnerAlive(WeakReference<GraphNode> owner) => owner.TryGetTarget(out _);

    /// <summary>Checks singleton context identity without retaining it across a later collection.</summary>
    /// <param name="child">The child object.</param>
    /// <param name="owner">The weak owner identity.</param>
    /// <returns>Whether the child's inheritance context is the live owner.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool ContextMatchesOwner(GraphNode child, WeakReference<GraphNode> owner) =>
        owner.TryGetTarget(out var target) && ReferenceEquals(GetContext(child), target);

    /// <summary>Releases singleton ownership outside the collecting method's local lifetimes.</summary>
    /// <param name="child">The child object.</param>
    /// <param name="owner">The weak owner identity.</param>
    /// <param name="freeze">Whether to release ownership by freezing the child.</param>
    /// <returns>Whether a live owner was found and released.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool ReleaseOwner(GraphNode child, WeakReference<GraphNode> owner, bool freeze)
    {
        if (!owner.TryGetTarget(out var target))
        {
            return false;
        }

        if (freeze)
        {
            child.Freeze();
        }
        else
        {
            target.First = null;
        }

        return true;
    }

    /// <summary>Attaches a strong event capture outside the collecting method's local lifetimes.</summary>
    /// <param name="root">The live mutable event source.</param>
    /// <returns>The weak captured object.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<object> AttachCapturedOwner(GraphNode root)
    {
        var owner = new object();
        root.Changed += (_, _) => GC.KeepAlive(owner);
        return new(owner);
    }

    /// <summary>Captures creator affinity before freezing on a dedicated thread.</summary>
    /// <returns>The retained graph and weak creator dispatcher.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (GraphNode Node, WeakReference<Dispatcher> Dispatcher) CreateDetachedGraph()
    {
        var node = new GraphNode { Value = 1 };
        var dispatcher = new WeakReference<Dispatcher>(node.Dispatcher);
        node.Freeze();
        return (node, dispatcher);
    }

    /// <summary>Collects after allocation helpers returned while a shared child remains alive.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1021", Justification = "Forced collection verifies weak reverse ownership releases abandoned parents of a live child.")]
    private static void CollectOwners()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }
}
