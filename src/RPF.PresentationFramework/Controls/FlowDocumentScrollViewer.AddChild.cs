// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;

namespace System.Windows.Controls;

/// <summary>Accepts the document supplied by markup.</summary>
[ContentProperty("Document")]
public partial class FlowDocumentScrollViewer : IAddChild
{
#nullable disable annotations
    /// <inheritdoc/>
    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        MarkupChildGuard.ThrowIfOccupied(this, Document, value);
        Document = MarkupChildGuard.Require<FlowDocument>(value);
    }

    /// <inheritdoc/>
    void IAddChild.AddText(string text) => MarkupChildGuard.ThrowIfNotWhiteSpace(this, text);
#nullable restore annotations
}
