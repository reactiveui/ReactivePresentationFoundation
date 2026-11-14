// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Windows.Media;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;

namespace System.Windows.Xps;

#nullable disable annotations

/// <summary>Draws the pages of a print job into the document its queue takes, and reports each page to the job.</summary>
/// <param name="stream">The stream of the job.</param>
/// <param name="writer">The writer of the document, which writes into the stream.</param>
internal sealed class PrintQueuePageSink(PrintQueueStream stream, IVisualDocumentWriter writer) : IPrintPageSink
{
    /// <inheritdoc/>
    public void AddPage(Visual visual, Size size)
    {
        writer.AddPage(visual, size);
        stream.HandlePackagingProgressEvent(this, new(PackagingAction.FixedPageCompleted, 1));
    }
}
