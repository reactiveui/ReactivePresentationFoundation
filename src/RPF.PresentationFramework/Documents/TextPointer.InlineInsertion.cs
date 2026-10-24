// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Inserts inline elements at distinct document symbol boundaries.</summary>
public partial class TextPointer
{
    /// <summary>Inserts an inline while retaining the owner tree, formatting and live anchors.</summary>
    /// <param name="inline">The detached inline to insert.</param>
    internal void InsertInline(Inline inline)
    {
        ArgumentNullException.ThrowIfNull(inline);
        Document.VerifyAccess();
        inline.VerifyAccess();
        if (inline.Parent is not null)
        {
            throw new InvalidOperationException("A document element already has an owner.");
        }

        HyperlinkSchema.ValidateChild(Parent, inline);
        Document.BeginChange();
        try
        {
            var boundary = GetEditingBoundary(false);
            boundary.Inlines.Insert(boundary.Index, inline);
        }
        finally
        {
            Document.EndChange();
        }
    }
}
