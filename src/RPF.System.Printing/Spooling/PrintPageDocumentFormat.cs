// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling;

/// <summary>The kind of document a print queue wants its pages in when a page writer is available.</summary>
internal enum PrintPageDocumentFormat
{
    /// <summary>The queue takes the XPS package the print system writes itself.</summary>
    None,

    /// <summary>The queue takes a PDF document, as a CUPS server does.</summary>
    Pdf,

    /// <summary>The queue takes an XPS document and prefers one the platform writes, as the Windows spooler does.</summary>
    Xps,
}
