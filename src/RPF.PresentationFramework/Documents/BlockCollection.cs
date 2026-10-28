// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Maintains block ownership.</summary>
public class BlockCollection : TextElementCollection<Block>
{
    /// <summary>Initializes a new instance of the <see cref = "BlockCollection"/> class.</summary>
    /// <param name = "owner">The owner value.</param>
    internal BlockCollection(TextElement owner)
        : base(owner)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BlockCollection"/> class sharing an owner's physical content.</summary>
    /// <param name="owner">The logical document owner.</param>
    /// <param name="items">The owner's live physical content.</param>
    private BlockCollection(TextElement owner, IList<Block> items)
        : base(owner, items)
    {
    }

    /// <summary>Gets the first block, or null when the collection is empty.</summary>
#nullable disable annotations
    public Block FirstBlock => FirstElement;

    /// <summary>Gets the last block, or null when the collection is empty.</summary>
    public Block LastBlock => LastElement;
#nullable restore annotations

    /// <summary>Creates a distinct collection view over the same physical document content.</summary>
    /// <param name="owner">The logical document owner.</param>
    /// <returns>A live collection view.</returns>
    internal BlockCollection CreateView(TextElement owner) => new(owner, Items);
}
