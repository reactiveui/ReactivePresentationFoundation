// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Provides the sibling collection of a block.</summary>
public abstract partial class Block
{
    /// <summary>Gets a live view of this block's sibling collection, or null when detached.</summary>
#nullable disable annotations
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2306", Justification = "WPF returns null when a block has no parent.")]
    public BlockCollection SiblingBlocks
    {
        get
        {
            VerifyAccess();
            return PhysicalParent switch
            {
                FlowDocument document => document.Blocks,
                Section section => section.Blocks,
                ListItem item => item.Blocks,
                TableCell cell => cell.Blocks,
                AnchoredBlock anchored => anchored.Blocks,
                _ => null,
            };
        }
    }
#nullable restore annotations

    /// <summary>Excludes the derived sibling view from document content serialization.</summary>
    /// <returns>Always false because siblings are serialized by their owner.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1440", Justification = "The XAML serializer discovers this convention by reflection.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1493", Justification = "The XAML serializer requires a ShouldSerialize method, and a sibling view is never independent content.")]
    private static bool ShouldSerializeSiblingBlocks() => false;
}
