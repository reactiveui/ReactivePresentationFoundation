// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Media.Imaging;

/// <summary>Compares metadata values and blocks by content.</summary>
internal static class MetadataEquality
{
    /// <summary>Compares two stored values or blocks.</summary>
    /// <param name="left">The first value, or null.</param>
    /// <param name="right">The second value, or null.</param>
    /// <returns>Whether both hold the same content.</returns>
    internal static bool AreEqual(object? left, object? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left is null || right is null)
        {
            return false;
        }

        return left switch
        {
            MetadataNode node => right is MetadataNode other && NodesEqual(node, other),
            BitmapMetadataBlob blob => right is BitmapMetadataBlob otherBlob && blob.InternalGetBlobValue().AsSpan().SequenceEqual(otherBlob.InternalGetBlobValue()),
            Array array => right is Array otherArray && array.GetType() == otherArray.GetType() && StructuralComparisons.StructuralEqualityComparer.Equals(array, otherArray),
            _ => left.Equals(right),
        };
    }

    /// <summary>Compares the entries of two blocks, ignoring the order and the format name.</summary>
    /// <param name="left">The first block.</param>
    /// <param name="right">The second block.</param>
    /// <returns>Whether both blocks hold the same entries.</returns>
    internal static bool NodesEqual(MetadataNode left, MetadataNode right)
    {
        if (left.Values.Count != right.Values.Count)
        {
            return false;
        }

        foreach (var (key, value) in left.Values)
        {
            if (!right.Values.TryGetValue(key, out var other) || !AreEqual(value, other))
            {
                return false;
            }
        }

        return true;
    }
}
