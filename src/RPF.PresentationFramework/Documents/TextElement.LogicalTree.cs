// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Documents;

/// <summary>Provides logical traversal for flow content.</summary>
public abstract partial class TextElement
{
    /// <summary>Gets the existing document children or a run's nonempty text.</summary>
    /// <remarks>This collection bridge does not implement document range generation invalidation.</remarks>
    protected internal override IEnumerator LogicalChildren => GetLogicalChildrenCursor();

    /// <summary>Captures the logical cursor supplied by this content model.</summary>
    /// <returns>The current logical child cursor.</returns>
    internal virtual IEnumerator GetLogicalChildrenCursor() => Children.GetEnumerator();
}
