// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedNode.cs.
namespace System.Windows.Documents;

/// <summary>Identifies an element of a fixed document by its page and the index path from the page to the element.</summary>
internal readonly struct FixedNode : IComparable, IComparable<FixedNode>, IEquatable<FixedNode>
{
    /// <summary>The multiplier of the hash code.</summary>
    private const int HashMultiplier = 43;

    /// <summary>The path to the leaf node, including the page index.</summary>
    private readonly int[] _path;

    /// <summary>Initializes a new instance of the <see cref="FixedNode"/> struct.</summary>
    /// <param name="path">The path that starts with the page index and has at least one element index.</param>
    private FixedNode(int[] path) => _path = path;

    /// <summary>Gets the page index.</summary>
    internal int Page => _path[0];

    /// <summary>Gets the number of levels below the page.</summary>
    internal int ChildLevels => _path.Length - 1;

    /// <summary>Gets the element index at a level.</summary>
    /// <param name="level">The level, where one is the child of the page.</param>
    /// <returns>The element index.</returns>
    internal int this[int level] => _path[level];

    /// <summary>Compares two nodes for order.</summary>
    /// <param name="first">The first node.</param>
    /// <param name="second">The second node.</param>
    /// <returns>True when the first node is before the second.</returns>
    public static bool operator <(FixedNode first, FixedNode second) => first.CompareTo(second) < 0;

    /// <summary>Compares two nodes for order.</summary>
    /// <param name="first">The first node.</param>
    /// <param name="second">The second node.</param>
    /// <returns>True when the first node is before or equal to the second.</returns>
    public static bool operator <=(FixedNode first, FixedNode second) => first.CompareTo(second) <= 0;

    /// <summary>Compares two nodes for order.</summary>
    /// <param name="first">The first node.</param>
    /// <param name="second">The second node.</param>
    /// <returns>True when the first node is after the second.</returns>
    public static bool operator >(FixedNode first, FixedNode second) => first.CompareTo(second) > 0;

    /// <summary>Compares two nodes for order.</summary>
    /// <param name="first">The first node.</param>
    /// <param name="second">The second node.</param>
    /// <returns>True when the first node is after or equal to the second.</returns>
    public static bool operator >=(FixedNode first, FixedNode second) => first.CompareTo(second) >= 0;

    /// <summary>Compares two nodes for equality.</summary>
    /// <param name="first">The first node.</param>
    /// <param name="second">The second node.</param>
    /// <returns>True when the nodes are equal.</returns>
    public static bool operator ==(FixedNode first, FixedNode second) => first.Equals(second);

    /// <summary>Compares two nodes for inequality.</summary>
    /// <param name="first">The first node.</param>
    /// <param name="second">The second node.</param>
    /// <returns>True when the nodes differ.</returns>
    public static bool operator !=(FixedNode first, FixedNode second) => !first.Equals(second);

    /// <inheritdoc/>
    public int CompareTo(object? obj)
    {
        var value = obj ?? throw new ArgumentNullException(nameof(obj));
        return value is FixedNode other
            ? CompareTo(other)
            : throw new ArgumentException($"Unexpected parameter type {value.GetType()}, expected {typeof(FixedNode)}.", nameof(obj));
    }

    /// <inheritdoc/>
    public int CompareTo(FixedNode other)
    {
        var comparison = Page.CompareTo(other.Page);
        if (comparison != 0)
        {
            return comparison;
        }

        for (var level = 1; level <= ChildLevels && level <= other.ChildLevels; level++)
        {
            if (this[level] != other[level])
            {
                return this[level].CompareTo(other[level]);
            }
        }

        return 0;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is FixedNode other && Equals(other);

    /// <inheritdoc/>
    public bool Equals(FixedNode other) => CompareTo(other) == 0;

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = 0;
        foreach (var index in _path)
        {
            hash = (HashMultiplier * hash) + index;
        }

        return hash;
    }

    /// <summary>Creates a node from a page and the index path below it.</summary>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="childPath">The index of each level below the page.</param>
    /// <returns>The node.</returns>
    internal static FixedNode Create(int pageIndex, int[] childPath)
    {
        ArgumentNullException.ThrowIfNull(childPath);
        var completePath = new int[childPath.Length + 1];
        completePath[0] = pageIndex;
        childPath.CopyTo(completePath, 1);
        return new(completePath);
    }
}
