// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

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

    /// <summary>Clears the old published hierarchy before replacing groups during a complete native rebuild.</summary>
    /// <param name="node">The old hierarchy root, when present.</param>
    private static void ClearPublishedSourceGroups(Node node)
    {
        if (node is null)
        {
            return;
        }

        node.ItemCount = 0;
        node.Group.SetItemCount(0);
        foreach (var child in node.Children)
        {
            ClearPublishedSourceGroups(child);
        }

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
}
#nullable restore annotations
