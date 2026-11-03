// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Annotations;

/// <summary>Anchors an annotation to a range of text by the positions of its start and end.</summary>
public sealed class TextAnchor
{
    /// <summary>Initializes a new instance of the <see cref="TextAnchor"/> class for a range of content.</summary>
    /// <param name="boundingStart">The position where the range starts.</param>
    /// <param name="boundingEnd">The position where the range ends.</param>
    internal TextAnchor(ContentPosition boundingStart, ContentPosition boundingEnd)
    {
        BoundingStart = boundingStart;
        BoundingEnd = boundingEnd;
    }

    /// <summary>Gets the position where the range ends.</summary>
    public ContentPosition BoundingEnd { get; }

    /// <summary>Gets the position where the range starts.</summary>
    public ContentPosition BoundingStart { get; }

    /// <summary>Determines whether another object is an anchor with the same start and end positions.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>True when the anchors have the same positions.</returns>
    public override bool Equals(object? obj) =>
        obj is TextAnchor other &&
        BoundingStart.Equals(other.BoundingStart) &&
        BoundingEnd.Equals(other.BoundingEnd);

    /// <summary>Gets a hash code for the anchor, based on its positions.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => HashCode.Combine(BoundingStart, BoundingEnd);
}
