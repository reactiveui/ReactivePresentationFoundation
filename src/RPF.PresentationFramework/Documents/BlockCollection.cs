// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Maintains block ownership.</summary>
public sealed class BlockCollection : TextElementCollection<Block>
{
    /// <summary>Initializes a new instance of the <see cref = "BlockCollection"/> class.</summary>
    /// <param name = "owner">The owner value.</param>
    internal BlockCollection(TextElement owner)
        : base(owner)
    {
    }
}
