// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Provides adjacent inline navigation.</summary>
public abstract partial class Inline
{
    /// <summary>Gets the next inline in the same collection, if any.</summary>
#nullable disable annotations
    public Inline NextInline => GetAdjacentInline(1);

    /// <summary>Gets the preceding inline in the same collection, if any.</summary>
    public Inline PreviousInline => GetAdjacentInline(-1);
#nullable restore annotations

    /// <summary>Finds an adjacent element by identity in the actual owning collection.</summary>
    /// <param name="offset">The direction within the collection.</param>
    /// <returns>The adjacent inline, or null at a boundary.</returns>
    private Inline? GetAdjacentInline(int offset)
    {
        VerifyAccess();
        var siblings = PhysicalParent switch
        {
            Paragraph paragraph => paragraph.Inlines,
            Span span => span.Inlines,
            TextBlock block => block.Inlines,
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
