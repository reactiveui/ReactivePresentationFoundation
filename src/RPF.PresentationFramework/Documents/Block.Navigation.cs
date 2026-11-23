// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Provides adjacent block navigation.</summary>
public abstract partial class Block
{
    /// <summary>Gets the next block in the same collection, if any.</summary>
#nullable disable annotations
    public Block NextBlock => GetAdjacentBlock(1);

    /// <summary>Gets the preceding block in the same collection, if any.</summary>
    public Block PreviousBlock => GetAdjacentBlock(-1);
#nullable restore annotations

    /// <summary>Finds an adjacent block by identity in its physical owner's collection.</summary>
    /// <param name="offset">The direction within the collection.</param>
    /// <returns>The adjacent block, or null at a boundary.</returns>
    private Block? GetAdjacentBlock(int offset)
    {
        VerifyAccess();
        var siblings = PhysicalParent switch
        {
            FlowDocument document => document.Blocks,
            Section section => section.Blocks,
            ListItem item => item.Blocks,
            TableCell cell => cell.Blocks,
            AnchoredBlock anchored => anchored.Blocks,
            _ => null,
        };
        if (siblings is null)
        {
            return null;
        }

        for (var index = 0; index < siblings.Count; index++)
        {
            if (!ReferenceEquals(siblings[index], this))
            {
                continue;
            }

            var adjacent = index + offset;
            return adjacent >= 0 && adjacent < siblings.Count ? siblings[adjacent] : null;
        }

        return null;
    }
}
