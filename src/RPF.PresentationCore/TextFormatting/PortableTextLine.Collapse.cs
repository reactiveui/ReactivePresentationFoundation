// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Collapsing of a portable line.</summary>
internal sealed partial class PortableTextLine
{
    /// <inheritdoc/>
    public override bool HasCollapsed => false;

    /// <inheritdoc/>
    public override TextLine Collapse(params TextCollapsingProperties[] collapsingPropertiesList)
    {
        ThrowIfDisposed();
        if (!HasOverflowed)
        {
            return this;
        }

        throw new NotSupportedException("The portable TextFormatter does not collapse overflowing lines.");
    }

    /// <inheritdoc/>
    public override IList<TextCollapsedRange> GetTextCollapsedRanges()
    {
        ThrowIfDisposed();
        return null!;
    }
}
