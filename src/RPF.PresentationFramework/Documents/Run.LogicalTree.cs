// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Documents;

/// <summary>Provides logical traversal for a run of text.</summary>
public partial class Run
{
    /// <inheritdoc/>
    internal override IEnumerator GetLogicalChildrenCursor()
    {
        var text = Text;
        return (text.Length == 0 ? Array.Empty<string>() : new[] { text }).GetEnumerator();
    }
}
