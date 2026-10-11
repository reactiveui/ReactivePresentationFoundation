// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Provides adjacent inline navigation.</summary>
public abstract partial class Inline
{
    /// <summary>Gets a live view of this inline's sibling collection, or null when detached.</summary>
#nullable disable annotations
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2306", Justification = "WPF returns null when an inline has no parent.")]
    public InlineCollection SiblingInlines
    {
        get
        {
            VerifyAccess();
            return GetSiblingCollection() is null ? null : InlineCollection.CreateSiblingView(this);
        }
    }
#nullable restore annotations

    /// <summary>Gets the next inline in the same collection, if any.</summary>
#nullable disable annotations
    public Inline NextInline => GetAdjacentInline(1);

    /// <summary>Gets the preceding inline in the same collection, if any.</summary>
    public Inline PreviousInline => GetAdjacentInline(-1);
#nullable restore annotations

    /// <summary>Resolves the current physical inline collection.</summary>
    /// <returns>The owning collection, or null when detached.</returns>
    internal InlineCollection? GetSiblingCollection() => PhysicalParent switch
    {
        Paragraph paragraph => paragraph.Inlines,
        Span span => span.Inlines,
        TextBlock block => block.Inlines,
        _ => null,
    };

    /// <summary>Excludes the derived sibling view from document content serialization.</summary>
    /// <returns>Always false because siblings are serialized by their owner.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1440", Justification = "The XAML serializer discovers this convention by reflection.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1493", Justification = "The XAML serializer requires a ShouldSerialize method, and a sibling view is never independent content.")]
    private static bool ShouldSerializeSiblingInlines() => false;

    /// <summary>Finds an adjacent element by identity in the actual owning collection.</summary>
    /// <param name="offset">The direction within the collection.</param>
    /// <returns>The adjacent inline, or null at a boundary.</returns>
    private Inline? GetAdjacentInline(int offset)
    {
        VerifyAccess();
        var siblings = GetSiblingCollection();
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
