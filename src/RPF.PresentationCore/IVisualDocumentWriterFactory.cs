// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace System.Windows.Media;

/// <summary>Creates the writers that turn visuals into documents a printer takes. RPF adds this type; WPF has none like it.</summary>
public interface IVisualDocumentWriterFactory
{
    /// <summary>Creates a writer of a PDF document.</summary>
    /// <param name="output">The stream the document is written to. It needs no seeking, and the writer does not close it.</param>
    /// <returns>The writer.</returns>
    IVisualDocumentWriter CreatePdf(Stream output);

    /// <summary>Creates a writer of an XPS document, where the platform can write one.</summary>
    /// <param name="output">The stream the document is written to. It needs no seeking, and the writer does not close it.</param>
    /// <returns>The writer; null where no XPS document can be written, which is everywhere but on Windows.</returns>
    IVisualDocumentWriter? CreateXps(Stream output) => null;
}
