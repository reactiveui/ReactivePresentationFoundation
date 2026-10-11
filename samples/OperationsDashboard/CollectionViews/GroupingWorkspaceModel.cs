// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;

namespace CollectionViewWorkspaceSample;

/// <summary>Owns the source composed into independent owner, nested, membership and default views.</summary>
public sealed class GroupingWorkspaceModel
{
    /// <summary>The first seeded row identity.</summary>
    private const int DesignId = 1;

    /// <summary>The second seeded row identity.</summary>
    private const int ImplementId = DesignId + 1;

    /// <summary>The third seeded row identity.</summary>
    private const int ReviewId = ImplementId + 1;

    /// <summary>The ordinary priority used by Design and Review.</summary>
    private const int StandardPriority = 2;

    /// <summary>The elevated priority used by Implementation.</summary>
    private const int ElevatedPriority = StandardPriority + 1;

    /// <summary>Initializes a new instance of the <see cref="GroupingWorkspaceModel"/> class.</summary>
    public GroupingWorkspaceModel() => Reset();

    /// <summary>Gets the source shared by every grouping example.</summary>
    public ObservableCollection<WorkItem> Source { get; } = [];

    /// <summary>Creates an ordered structural group receipt, including repeated leaf occurrences.</summary>
    /// <param name="view">The grouped view.</param>
    /// <returns>The recursively ordered group structure.</returns>
    public static string Describe(ICollectionView view)
    {
        var groups = new List<string>();
        if (view.Groups is not null)
        {
            foreach (var value in view.Groups)
            {
                if (value is CollectionViewGroup group)
                {
                    groups.Add(DescribeGroup(group));
                }
            }
        }

        return string.Join("|", groups);
    }

    /// <summary>Restores a deterministic source without replacing the collection.</summary>
    public void Reset()
    {
        Source.Clear();
        Source.Add(new(DesignId, "Design", "Engineering", StandardPriority, "Planning", "Shared"));
        Source.Add(new(ImplementId, "Implement", "Engineering", ElevatedPriority, "Delivery", "Shared"));
        Source.Add(new(ReviewId, "Review", "Quality", StandardPriority, "Delivery"));
    }

    /// <summary>Serializes a group without confusing group headers with source items.</summary>
    /// <param name="group">The group node.</param>
    /// <returns>The node and ordered descendants.</returns>
    private static string DescribeGroup(CollectionViewGroup group)
    {
        var children = new List<string>();
        foreach (var child in group.Items)
        {
            if (child is CollectionViewGroup nested)
            {
                children.Add(DescribeGroup(nested));
            }
            else if (child is WorkItem item)
            {
                children.Add(item.Title);
            }
        }

        return $"{group.Name}[{string.Join(",", children)}]";
    }
}
