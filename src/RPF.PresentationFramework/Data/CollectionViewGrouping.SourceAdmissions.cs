// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Native move coordinates follow dotnet/wpf v10.0.0 CollectionViewGroupInternal.Move,
// licensed to the .NET Foundation under the MIT license.
// https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Data/CollectionViewGroupInternal.cs

namespace System.Windows.Data;

/// <summary>Retains native partial source admissions without synthesizing missing appearances.</summary>
#nullable disable annotations
internal sealed partial class CollectionViewGrouping
{
    /// <summary>Tracks groups attached before a source admission callback can interrupt leaf publication.</summary>
    /// <param name="plan">The prepared source admission.</param>
    /// <param name="incomplete">Whether the source admission still owes its leaf appearances.</param>
    internal static void SetSourceAdmissionState(LiveGroupingPlan plan, bool incomplete)
    {
        foreach (var placement in plan.NewNodes)
        {
            ((Node)placement.ChildToken).HasIncompleteSourceAdmission = incomplete;
        }
    }

    /// <summary>Resolves the actual leaf span of one current raw root slot.</summary>
    /// <param name="rootIndex">The raw root coordinate retained by the transaction.</param>
    /// <param name="flatIndex">Receives the first actual leaf coordinate.</param>
    /// <param name="leafCount">Receives the actual leaf population of the selected slot.</param>
    /// <returns>Whether the raw root slot currently exists.</returns>
    internal bool TryGetRetiredPendingRootRemovalIndices(int rootIndex, out int flatIndex, out int leafCount)
    {
        flatIndex = 0;
        leafCount = 0;
        if (rootIndex < 0 || rootIndex >= _groups.Count)
        {
            return false;
        }

        for (var index = 0; index < rootIndex; index++)
        {
            flatIndex += CountRetiredPendingRootLeaves(_groups[index]);
        }

        leafCount = CountRetiredPendingRootLeaves(_groups[rootIndex]);
        return true;
    }

    /// <summary>Retains physical root decorations independently of the active add transaction.</summary>
    /// <param name="ordinary">The staged ordinary leaf appearances to decorate.</param>
    /// <param name="previous">The previous flat occurrences that own the physical special slots.</param>
    internal void DecorateRetiredPendingEntries(List<CollectionViewProjection.Entry> ordinary, IReadOnlyList<CollectionViewProjection.Entry> previous)
    {
        List<CollectionViewProjection.Entry> leading = [];
        List<CollectionViewProjection.Entry> trailing = [];
        for (var index = 0; index < _groups.Count; index++)
        {
            var item = _groups[index];
            if (item is CollectionViewGroup)
            {
                continue;
            }

            var entry = FindRetiredPendingRootEntry(previous, item);
            if (entry is not null)
            {
                (index < _leadingSpecialCount ? leading : trailing).Add(entry);
            }
        }

        ordinary.InsertRange(0, leading);
        ordinary.AddRange(trailing);
    }

    /// <summary>Removes the native transaction root coordinate even after its special item has retired.</summary>
    /// <param name="rootIndex">The native special-item coordinate in the public root collection.</param>
    /// <param name="current">Checks the owning view's source and configuration generations.</param>
    /// <param name="stage">Synchronizes actual flat appearances before the observable root removal.</param>
    /// <returns>Whether publication remained authoritative through the root notification.</returns>
    internal bool RemoveRetiredPendingRootItem(int rootIndex, Func<bool> current, Action stage = null)
    {
        var root = _root;
        var generation = _generation;
        bool Current() => ReferenceEquals(root, _root) && generation == _generation && current()
            && ReferenceEquals(root, _root) && generation == _generation;
        if (root is null || !Current() || rootIndex < 0 || rootIndex >= _groups.Count)
        {
            return false;
        }

        generation = ++_generation;

        // CollectionViewGroupRoot.RemoveSpecialItem changes counts using the pending
        // payload, then removes the indexed slot without clearing a displaced group
        // or its native name-map entry.  The slot can already be an ordinary group.
        root.ItemCount--;
        root.Group.SetItemCount(root.ItemCount);
        if (!Current())
        {
            return false;
        }

        RemoveRetiredPendingRootSlot(root, rootIndex);

        stage?.Invoke();
        if (!Current())
        {
            return false;
        }

        _groups.RemoveAt(rootIndex);
        return Current();
    }

    /// <summary>Resolves abandoned membership removals by first equal item in each original reached leaf.</summary>
    /// <param name="previous">The dirty occurrence's original membership plan.</param>
    /// <param name="stillCurrent">Checks owner source and live generations.</param>
    /// <returns>The current removal-only proposal, or null after invalidation.</returns>
    internal LiveGroupingPlan PrepareAbandonedLiveGrouping(LiveGroupingPlan previous, Func<bool> stillCurrent)
    {
        var root = _root;
        var generation = _generation;
        bool Current() => ReferenceEquals(root, _root) && generation == _generation && stillCurrent();
        if (!ReferenceEquals(root, previous.RootToken) || !Current())
        {
            return null;
        }

        Dictionary<Node, HashSet<int>> consumed = [];
        List<LiveMembershipPath> paths = [];
        List<LiveMembershipChange> changes = [];
        foreach (var change in previous.Changes)
        {
            if (change.IsAddition)
            {
                continue;
            }

            var path = FindAbandonedSourcePath(change.Path, previous.Entry.Item, consumed, Current);
            if (path is null)
            {
                return null;
            }

            paths.Add(path);
            changes.Add(new(false, path));
        }

        return new(root, generation, previous.Entry, paths.AsReadOnly(), [], changes.AsReadOnly(), [], []);
    }

    /// <summary>Prepares native source removal by item equality rather than live occurrence identity.</summary>
    /// <param name="entry">The removed source payload and local-list identity.</param>
    /// <param name="current">Checks owner source and configuration generations.</param>
    /// <returns>The removal-only proposal, or null after a callback invalidates it.</returns>
    internal LiveGroupingPlan PrepareSourceRemoval(CollectionViewProjection.Entry entry, Func<bool> current)
    {
        var root = _root;
        var generation = _generation;
        List<LiveMembershipPath> previous = [];
        if (root?.Description is null || !CollectSourceRemovalPaths(CaptureLiveNode(root), entry.Item, [], previous, current)
            || !ReferenceEquals(root, _root) || generation != _generation)
        {
            return null;
        }

        List<LiveMembershipChange> changes = [];
        foreach (var path in previous)
        {
            changes.Add(new(false, path));
        }

        return new(root, generation, entry, previous.AsReadOnly(), [], changes.AsReadOnly(), [], []);
    }

    /// <summary>Transfers retained appearance ownership after a same-item source replacement moves its native slot.</summary>
    /// <param name="identity">The previous owner identity.</param>
    /// <param name="entry">The replacement owner occurrence.</param>
    internal void RebindSourceOccurrence(long identity, CollectionViewProjection.Entry entry)
    {
        RebindSourceGroupEntries(_root, identity, entry);
        _generation++;
    }

    /// <summary>Collects native exhaustive removal order, selecting the first equal item in each leaf.</summary>
    /// <param name="node">The retained hierarchy snapshot.</param>
    /// <param name="item">The removed source payload.</param>
    /// <param name="path">The ancestor tokens.</param>
    /// <param name="memberships">The selected old appearances.</param>
    /// <param name="current">Checks callback authority after item equality.</param>
    /// <returns>Whether every equality callback remained current.</returns>
    private static bool CollectSourceRemovalPaths(LiveNodeSnapshot node, object item, List<object> path, List<LiveMembershipPath> memberships, Func<bool> current)
    {
        path.Add(node.Token);
        var valid = node.Description is null
            ? CollectSourceLeafRemoval(node, item, path, memberships, current)
            : CollectSourceChildRemovals(node, item, path, memberships, current);
        path.RemoveAt(path.Count - 1);
        return valid;
    }

    /// <summary>Searches child groups in native reverse order without evaluating group names again.</summary>
    /// <param name="node">The parent snapshot.</param>
    /// <param name="item">The removed source payload.</param>
    /// <param name="path">The ancestor tokens.</param>
    /// <param name="memberships">The selected appearances.</param>
    /// <param name="current">Checks equality callback authority.</param>
    /// <returns>Whether every child search remained current.</returns>
    private static bool CollectSourceChildRemovals(LiveNodeSnapshot node, object item, List<object> path, List<LiveMembershipPath> memberships, Func<bool> current)
    {
        for (var index = node.Children.Count - 1; index >= 0; index--)
        {
            if (!CollectSourceRemovalPaths(node.Children[index], item, path, memberships, current))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds the first equal native leaf occurrence, independently of its source identity.</summary>
    /// <param name="node">The leaf snapshot.</param>
    /// <param name="item">The removed source payload.</param>
    /// <param name="path">The ancestor tokens.</param>
    /// <param name="memberships">The selected appearances.</param>
    /// <param name="current">Checks equality callback authority.</param>
    /// <returns>Whether the equality search remained current.</returns>
    private static bool CollectSourceLeafRemoval(LiveNodeSnapshot node, object item, List<object> path, List<LiveMembershipPath> memberships, Func<bool> current)
    {
        for (var index = 0; index < node.Entries.Length; index++)
        {
            var equal = ReferenceEquals(node.Entries[index].Item, item) || Equals(node.Entries[index].Item, item);
            if (!current())
            {
                return false;
            }

            if (equal)
            {
                memberships.Add(new(path.ToArray(), index, -1));
                return true;
            }
        }

        return true;
    }

    /// <summary>Finds an unconsumed equal leaf item using the original membership's parent-group path.</summary>
    /// <param name="previous">The original abandoned membership.</param>
    /// <param name="item">The dirty source item.</param>
    /// <param name="consumed">Already selected old slots within this plan.</param>
    /// <param name="current">Checks equality callback authority.</param>
    /// <returns>The selected current leaf slot, or null after invalidation or a missing item.</returns>
    private static LiveMembershipPath FindAbandonedSourcePath(LiveMembershipPath previous, object item, Dictionary<Node, HashSet<int>> consumed, Func<bool> current)
    {
        var leaf = (Node)previous.LeafToken;
        var occupied = GetSourceRemovalSlots(consumed, leaf);
        for (var index = 0; index < leaf.Entries.Count; index++)
        {
            if (occupied.Contains(index))
            {
                continue;
            }

            var equal = ReferenceEquals(leaf.Entries[index].Item, item) || Equals(leaf.Entries[index].Item, item);
            if (!current())
            {
                return null;
            }

            if (equal)
            {
                _ = occupied.Add(index);
                return new([.. previous.Nodes], index, -1);
            }
        }

        return null;
    }

    /// <summary>Resolves selected old slots without retaining dictionary references across equality callbacks.</summary>
    /// <param name="consumed">The slots selected for earlier memberships.</param>
    /// <param name="leaf">The reached leaf.</param>
    /// <returns>The retained selection set.</returns>
    private static HashSet<int> GetSourceRemovalSlots(Dictionary<Node, HashSet<int>> consumed, Node leaf)
    {
        ref var selected = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(consumed, leaf, out _);
        selected ??= [];
        return selected;
    }

    /// <summary>Counts actual public leaf slots without consulting native count metadata.</summary>
    /// <param name="item">The root special item or named group.</param>
    /// <returns>The recursively published leaf population.</returns>
    private static int CountRetiredPendingRootLeaves(object item)
    {
        if (item is not CollectionViewGroup group)
        {
            return 1;
        }

        var count = 0;
        foreach (var child in group.Items)
        {
            count += CountRetiredPendingRootLeaves(child);
        }

        return count;
    }

    /// <summary>Resolves a physical special slot without invoking application equality callbacks.</summary>
    /// <param name="previous">The previous decorated leaf appearances.</param>
    /// <param name="item">The exact published special payload.</param>
    /// <returns>The retained occurrence, or null if it has not been staged.</returns>
    private static CollectionViewProjection.Entry FindRetiredPendingRootEntry(IReadOnlyList<CollectionViewProjection.Entry> previous, object item)
    {
        foreach (var entry in previous)
        {
            if (ReferenceEquals(entry.Item, item))
            {
                return entry;
            }
        }

        return null;
    }

    /// <summary>Checks whether a prepared source membership reaches a detached group.</summary>
    /// <param name="path">The membership's ancestor nodes.</param>
    /// <param name="child">The candidate detached group.</param>
    /// <returns>Whether the membership reaches this group.</returns>
    private static bool SourceMembershipReaches(LiveMembershipPath path, Node child)
    {
        foreach (var node in path.Nodes)
        {
            if (ReferenceEquals(node, child))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Synchronizes final flat membership after replacing a completely rebuilt root.</summary>
    /// <param name="fullRebuild">Whether native full-refresh callbacks are active.</param>
    /// <param name="sourceStage">The owning view's flat membership callback.</param>
    private static void SynchronizeSourceRootStage(bool fullRebuild, Action sourceStage)
    {
        if (!fullRebuild)
        {
            return;
        }

        sourceStage?.Invoke();
    }

    /// <summary>Finds the native sorted source boundary within an existing leaf.</summary>
    /// <param name="leaf">The destination leaf.</param>
    /// <param name="entry">The inserted occurrence.</param>
    /// <param name="comparison">The guarded native sorted comparer.</param>
    /// <returns>The first strictly greater leaf boundary.</returns>
    private static int FindSourceLeafInsertion(Node leaf, CollectionViewProjection.Entry entry, Comparison<CollectionViewProjection.Entry> comparison)
    {
        for (var index = 0; index < leaf.Entries.Count; index++)
        {
            if (comparison(entry, leaf.Entries[index]) < 0)
            {
                return index;
            }
        }

        return leaf.Entries.Count;
    }

    /// <summary>Finds a native sorted group boundary using the first actual leaf item as its seed.</summary>
    /// <param name="children">The retained and proposed child groups.</param>
    /// <param name="entry">The new source occurrence.</param>
    /// <param name="comparison">The guarded native sorted comparison.</param>
    /// <param name="proposed">The groups prepared for this insertion.</param>
    /// <param name="low">The native lower search boundary, including phantom transaction slots.</param>
    /// <param name="high">The native upper search boundary.</param>
    /// <returns>The detached child insertion boundary.</returns>
    private static int FindSourceSeedInsertion(
        List<Node> children,
        CollectionViewProjection.Entry entry,
        Comparison<CollectionViewProjection.Entry> comparison,
        HashSet<Node> proposed,
        int low,
        int high)
    {
        for (var index = low; index < high; index++)
        {
            var child = children[index];
            var seed = proposed.Contains(child) ? entry : FindSourceSeedEntry(child);
            if (!child.IsExplicit && seed is not null && comparison(entry, seed) < 0)
            {
                return index;
            }
        }

        return Math.Max(low, high);
    }

    /// <summary>Resets native source comparison and applies flag-based root search bounds independently of actual appearances.</summary>
    /// <param name="parent">The reached parent group.</param>
    /// <param name="children">The proposed named children.</param>
    /// <param name="plan">The admission's native source comparison and root bounds.</param>
    /// <param name="proposed">Groups created earlier in this admission.</param>
    /// <returns>The native named-child insertion coordinate.</returns>
    private static int FindSourceGroupInsertion(Node parent, List<Node> children, LiveGroupingPlan plan, HashSet<Node> proposed)
    {
        plan.SourceComparisonReset?.Invoke();
        var root = ReferenceEquals(parent, plan.RootToken);
        var low = parent.Description.GroupNames.Count + (root ? plan.SourceRootLowSkip : 0);
        var high = children.Count - (root ? plan.SourceRootHighSkip : 0);
        return FindSourceSeedInsertion(children, plan.Entry, plan.SourceComparison, proposed, low, high);
    }

    /// <summary>Resolves a native seed while skipping empty or explicitly seeded subtrees.</summary>
    /// <param name="node">The candidate group.</param>
    /// <returns>The first ordinary leaf entry, or null when the native seed is unset.</returns>
    private static CollectionViewProjection.Entry FindSourceSeedEntry(Node node)
    {
        if (node.Description is null)
        {
            return node.Entries.Count == 0 ? null : node.Entries[0];
        }

        if (node.Description.GroupNames.Count != 0)
        {
            return null;
        }

        foreach (var child in node.Children)
        {
            var seed = FindSourceSeedEntry(child);
            if (seed is not null)
            {
                return seed;
            }
        }

        return null;
    }

    /// <summary>Matches the native sequential group scan against the already moved accepted list.</summary>
    /// <param name="leaf">The existing leaf.</param>
    /// <param name="backbone">The post-move native local list.</param>
    /// <param name="localIndex">The current leaf scan coordinate.</param>
    /// <param name="fullIndex">The current native local-list coordinate.</param>
    /// <param name="current">Checks application equality callback authority.</param>
    /// <returns>The match, or null after a callback invalidates the scan.</returns>
    private static bool? MatchesSourceLeafMove(Node leaf, IReadOnlyList<CollectionViewProjection.Entry> backbone, int localIndex, int fullIndex, Func<bool> current)
    {
        if (!current())
        {
            return null;
        }

        var equal = localIndex < leaf.Entries.Count &&
            (ReferenceEquals(leaf.Entries[localIndex].Item, backbone[fullIndex].Item) || Equals(leaf.Entries[localIndex].Item, backbone[fullIndex].Item));
        return current() ? equal : null;
    }

    /// <summary>Translates native full-list coordinates without assuming the leaf follows accepted identity order.</summary>
    /// <param name="leaf">The retained pre-move leaf.</param>
    /// <param name="backbone">The post-move native local list.</param>
    /// <param name="oldIndex">The original full-list rank.</param>
    /// <param name="newIndex">The destination full-list rank.</param>
    /// <param name="current">Checks application equality callback authority.</param>
    /// <returns>The original and destination leaf coordinates, or negative coordinates after invalidation.</returns>
    private static (int OldIndex, int NewIndex) TranslateSourceLeafMove(
        Node leaf,
        IReadOnlyList<CollectionViewProjection.Entry> backbone,
        int oldIndex,
        int newIndex,
        Func<bool> current)
    {
        var oldLocal = -1;
        var newLocal = -1;
        var localIndex = 0;
        for (var fullIndex = 0; fullIndex <= backbone.Count; fullIndex++)
        {
            if (fullIndex == oldIndex)
            {
                oldLocal = localIndex;
                if (newLocal >= 0)
                {
                    return (oldLocal, newLocal);
                }

                localIndex++;
            }

            if (fullIndex == newIndex)
            {
                newLocal = localIndex;
                if (oldLocal >= 0)
                {
                    return (oldLocal, newLocal - 1);
                }

                fullIndex++;
                oldIndex++;
            }

            var matches = MatchesSourceLeafMove(leaf, backbone, localIndex, fullIndex, current);
            if (matches is null)
            {
                return (-1, -1);
            }

            if (matches.Value)
            {
                localIndex++;
            }
        }

        return (-1, -1);
    }

    /// <summary>Changes internal appearance identity while retaining the same native item and public slot.</summary>
    /// <param name="node">The retained group.</param>
    /// <param name="identity">The old owner occurrence identity.</param>
    /// <param name="entry">The rebound owner occurrence.</param>
    private static void RebindSourceGroupEntries(Node node, long identity, CollectionViewProjection.Entry entry)
    {
        for (var index = 0; index < node.Entries.Count; index++)
        {
            if (node.Entries[index].Identity == identity)
            {
                node.Entries[index] = entry;
            }
        }

        foreach (var child in node.Children)
        {
            RebindSourceGroupEntries(child, identity, entry);
        }
    }

    /// <summary>Clears the old published hierarchy before replacing groups during a complete native rebuild.</summary>
    /// <param name="node">The old hierarchy root, when present.</param>
    /// <param name="sourceStage">Synchronizes the owner's flat membership before observable group reset.</param>
    private static void ClearPublishedSourceGroups(Node node, Action sourceStage)
    {
        if (node is null)
        {
            return;
        }

        node.ItemCount = 0;
        node.Group.SetItemCount(0);
        foreach (var child in node.Children)
        {
            ClearPublishedSourceGroups(child, sourceStage);
        }

        node.Entries.Clear();
        sourceStage?.Invoke();
        node.Group.ClearItems();
    }

    /// <summary>Snapshots the leaf paths already published for one accepted source occurrence.</summary>
    /// <param name="node">The retained hierarchy node.</param>
    /// <param name="identity">The accepted source occurrence.</param>
    /// <param name="path">The current ancestor path.</param>
    /// <param name="paths">Receives one path per published appearance, including repeated memberships.</param>
    private static void CollectPublishedSourcePaths(Node node, long identity, List<Node> path, List<Node[]> paths)
    {
        path.Add(node);
        if (node.Description is null)
        {
            foreach (var entry in node.Entries)
            {
                if (entry.Identity == identity)
                {
                    paths.Add(path.ToArray());
                }
            }
        }
        else
        {
            foreach (var child in node.Children)
            {
                CollectPublishedSourcePaths(child, identity, path, paths);
            }
        }

        path.RemoveAt(path.Count - 1);
    }

    /// <summary>Recreates retained group metadata without invoking item converters or description selectors.</summary>
    /// <param name="previous">The previously published node.</param>
    /// <param name="descriptions">The descriptors retained by the rebuilt hierarchy.</param>
    /// <returns>The detached node with its explicit descendants.</returns>
    private static Node CopyPublishedSourceNode(Node previous, HashSet<GroupDescription> descriptions)
    {
        var node = new Node(new(previous.Group.Name))
        {
            Description = previous.Description,
            IsExplicit = previous.IsExplicit,
            HasIncompleteSourceAdmission = previous.HasIncompleteSourceAdmission,
        };
        if (previous.Description is not null)
        {
            _ = descriptions.Add(previous.Description);
        }

        foreach (var child in previous.Children)
        {
            if (child.IsExplicit)
            {
                node.Children.Add(CopyPublishedSourceNode(child, descriptions));
            }
        }

        return node;
    }

    /// <summary>Snapshots empty groups attached before an interrupted source admission reached its leaf.</summary>
    /// <param name="node">The published hierarchy node.</param>
    /// <param name="path">The current ancestor path.</param>
    /// <param name="paths">Receives the attached empty group paths.</param>
    private static void CollectEmptySourceGroupPaths(Node node, List<Node> path, List<Node[]> paths)
    {
        path.Add(node);
        if (node.HasIncompleteSourceAdmission && node.ItemCount == 0)
        {
            paths.Add(path.ToArray());
        }

        foreach (var child in node.Children)
        {
            CollectEmptySourceGroupPaths(child, path, paths);
        }

        path.RemoveAt(path.Count - 1);
    }

    /// <summary>Finds or recreates a single published leaf path in the proposed hierarchy.</summary>
    /// <param name="root">The proposed hidden root.</param>
    /// <param name="path">The original published ancestor path.</param>
    /// <param name="descriptions">The descriptors retained by the rebuilt hierarchy.</param>
    /// <returns>The proposed leaf that corresponds to the published appearance.</returns>
    private static Node FindPublishedSourceLeaf(Node root, Node[] path, HashSet<GroupDescription> descriptions)
    {
        var node = root;
        for (var index = 1; index < path.Length; index++)
        {
            var previous = path[index];
            var target = FindMatchingNode(node.Description, previous, node.Children);
            if (target is null)
            {
                target = CopyPublishedSourceNode(previous, descriptions);
                node.Children.Add(target);
            }

            node = target;
        }

        return node;
    }

    /// <summary>Attaches native source groups only when their corresponding membership is reached.</summary>
    /// <param name="context">The accepted guarded source publication.</param>
    /// <param name="change">The next source membership.</param>
    /// <param name="placements">The prepared detached group placements.</param>
    /// <returns>Whether all reached group callbacks remained authoritative.</returns>
    private bool AttachSourceMembershipGroups(LiveGroupingApplication context, LiveMembershipChange change, List<(Node Parent, Node Child, int Index)> placements)
    {
        if (context.Plan.SourceComparison is null || !change.IsAddition)
        {
            return true;
        }

        List<(Node Parent, Node Child, int Index)> reached = [];
        foreach (var placement in placements)
        {
            if (!placement.Parent.Children.Contains(placement.Child) && SourceMembershipReaches(change.Path, placement.Child))
            {
                reached.Add(placement);
            }
        }

        return AttachLiveGroups(context, reached);
    }

    /// <summary>Replays only appearances published before a source admission callback failed.</summary>
    /// <param name="root">The proposed hierarchy root.</param>
    /// <param name="entry">The privately accepted source occurrence.</param>
    /// <param name="descriptions">The descriptors retained by the rebuilt hierarchy.</param>
    private void RetainPublishedSourceEntry(Node root, CollectionViewProjection.Entry entry, HashSet<GroupDescription> descriptions)
    {
        if (_root is null)
        {
            return;
        }

        List<Node[]> paths = [];
        CollectPublishedSourcePaths(_root, entry.Identity, [], paths);
        foreach (var path in paths)
        {
            var leaf = FindPublishedSourceLeaf(root, path, descriptions);
            leaf.Entries.Add(entry);
        }
    }

    /// <summary>Retains attached empty implicit groups until a full local-list rebuild or normal populated removal.</summary>
    /// <param name="root">The proposed hierarchy root.</param>
    /// <param name="descriptions">The descriptors retained by the rebuilt hierarchy.</param>
    private void RetainPublishedEmptySourceGroups(Node root, HashSet<GroupDescription> descriptions)
    {
        if (_root is null)
        {
            return;
        }

        List<Node[]> paths = [];
        CollectEmptySourceGroupPaths(_root, [], paths);
        foreach (var path in paths)
        {
            _ = FindPublishedSourceLeaf(root, path, descriptions);
        }
    }

    /// <summary>Publishes native complete root rebuilds or reconciles incremental surviving group identities.</summary>
    /// <param name="roots">The prepared named groups and special root items.</param>
    /// <param name="fullRebuild">Whether the entire local grouping hierarchy was rebuilt.</param>
    private void PublishSourceRootGroups(List<object> roots, bool fullRebuild)
    {
        if (!fullRebuild)
        {
            CollectionViewGroupNode.Synchronize(_groups, roots);
            return;
        }

        _groups.Clear();
        foreach (var item in roots)
        {
            _groups.Add(item);
        }
    }

    /// <summary>Detaches the actual root slot without clearing a displaced group's retained state.</summary>
    /// <param name="root">The authoritative hidden root.</param>
    /// <param name="rootIndex">The native special-item coordinate.</param>
    private void RemoveRetiredPendingRootSlot(Node root, int rootIndex)
    {
        if (_streamRootOwned)
        {
            var slot = _streamRootSlots[rootIndex];
            _streamRootSlots.RemoveAt(rootIndex);
            if (slot is Node child)
            {
                _ = root.Children.Remove(child);
            }
            else
            {
                _ = root.Entries.Remove((CollectionViewProjection.Entry)slot);
            }
        }
        else if (rootIndex >= _leadingSpecialCount && rootIndex < _leadingSpecialCount + root.Children.Count)
        {
            root.Children.RemoveAt(rootIndex - _leadingSpecialCount);
        }

        if (rootIndex >= _leadingSpecialCount)
        {
            return;
        }

        _leadingSpecialCount--;
    }
}
#nullable restore annotations
