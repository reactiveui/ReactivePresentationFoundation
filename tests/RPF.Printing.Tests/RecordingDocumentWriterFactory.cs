// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace RPF.Printing.Tests;

/// <summary>Creates document writers that write a line for each page instead of drawing it, so a test can read what was printed.</summary>
internal sealed class RecordingDocumentWriterFactory : IVisualDocumentWriterFactory
{
    /// <summary>The first line of a document, which makes a print system take it for PDF.</summary>
    internal const string Header = "%PDF-1.7";

    /// <summary>The last line of a completed document.</summary>
    internal const string Trailer = "%%EOF";

    /// <summary>Gets the number of writers that were disposed.</summary>
    internal int Disposed { get; private set; }

    /// <inheritdoc/>
    public IVisualDocumentWriter CreatePdf(Stream output) => new Writer(this, output);

    /// <summary>Describes a page the way a writer records it.</summary>
    /// <param name="content">The name of the type of the content; "empty" for a page without content.</param>
    /// <param name="width">The width of the page.</param>
    /// <param name="height">The height of the page.</param>
    /// <returns>The line.</returns>
    internal static string Page(string content, double width, double height) => string.Create(CultureInfo.InvariantCulture, $"page {content} {width:0.#} {height:0.#}");

    /// <summary>Records the pages of one document.</summary>
    /// <param name="owner">The factory that counts the disposed writers.</param>
    /// <param name="output">The stream of the document.</param>
    private sealed class Writer(RecordingDocumentWriterFactory owner, Stream output) : IVisualDocumentWriter
    {
        /// <summary>Stores whether the first line was written.</summary>
        private bool _isStarted;

        /// <inheritdoc/>
        public void AddPage(Visual? visual, Size pageSize) => WriteLine(Page(visual?.GetType().Name ?? "empty", pageSize.Width, pageSize.Height));

        /// <inheritdoc/>
        public void Close() => WriteLine(Trailer);

        /// <inheritdoc/>
        public void Dispose() => owner.Disposed++;

        /// <summary>Writes a line, after the first line of the document when nothing was written yet.</summary>
        /// <param name="line">The line.</param>
        private void WriteLine(string line)
        {
            var text = _isStarted ? $"{line}\n" : $"{Header}\n{line}\n";
            _isStarted = true;
            output.Write(Encoding.ASCII.GetBytes(text));
        }
    }
}
