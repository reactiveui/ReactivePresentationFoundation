// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Exposes the selection over the displayed flow document.</summary>
public partial class FlowDocumentPageViewer
{
    /// <summary>Stores the document that the cached selection belongs to.</summary>
    private FlowDocument? _selectionDocument;

    /// <summary>Stores the selection over the displayed document.</summary>
    private TextSelection? _selection;

#nullable disable annotations
    /// <summary>Gets the selection over the displayed flow document, or null when no flow document is displayed.</summary>
    /// <remarks>The selection can be read and changed in code. It is not drawn and pointer input does not change it.</remarks>
    public TextSelection Selection
    {
        get
        {
            if (Document is not FlowDocument document)
            {
                _selectionDocument = null;
                _selection = null;
                return null;
            }

            if (!ReferenceEquals(document, _selectionDocument))
            {
                _selectionDocument = document;
                _selection = new(document.ContentStart, document.ContentStart);
            }

            return _selection;
        }
    }
#nullable restore annotations
}
