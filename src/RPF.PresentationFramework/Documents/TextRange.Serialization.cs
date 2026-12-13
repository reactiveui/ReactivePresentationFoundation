// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Reads, replaces, and formats a document text range.</summary>
public partial class TextRange
{
    /// <summary>Checks whether a stream format can represent document content.</summary>
    /// <param name="dataFormat">The format name.</param>
    /// <returns>Whether the codec is available.</returns>
    public bool CanSave(string dataFormat) => RichDocumentFormats.IsSupported(dataFormat);

    /// <summary>Checks whether a stream format can be read.</summary>
    /// <param name="dataFormat">The format name.</param>
    /// <returns>Whether the codec is available.</returns>
    public bool CanLoad(string dataFormat) => CanSave(dataFormat);

    /// <summary>Writes the selected fragment without closing the caller's stream.</summary>
    /// <param name="stream">The writable destination.</param>
    /// <param name="dataFormat">The format name.</param>
    public void Save(Stream stream, string dataFormat) => RichDocumentFormats.Save(this, stream, dataFormat);

    /// <summary>Writes the selected fragment while preserving supported typed elements.</summary>
    /// <param name="stream">The writable destination.</param>
    /// <param name="dataFormat">The format name.</param>
    /// <param name="preserveTextElements">Whether typed elements should be preserved.</param>
    public void Save(Stream stream, string dataFormat, bool preserveTextElements) => RichDocumentFormats.Save(this, stream, dataFormat, preserveTextElements);

    /// <summary>Replaces the selection with a parsed fragment without closing the caller's stream.</summary>
    /// <param name="stream">The readable source.</param>
    /// <param name="dataFormat">The format name.</param>
    public void Load(Stream stream, string dataFormat) => RichDocumentFormats.Load(this, stream, dataFormat);

    /// <summary>Replaces the selection with a formatted document fragment.</summary>
    /// <param name="fragment">The parsed content.</param>
    internal void ReplaceFragment(FlowDocument fragment)
    {
        var start = Start.Utf16Offset;
        var end = End.Utf16Offset;
        var document = Start.Document;
        document.NormalizeAnchoredRange(ref start, ref end);
        var inserted = document.ReplaceDocument(start, end - start, fragment);
        _start = TextPointer.FromTextOffset(document, start);
        _end = TextPointer.FromTextOffset(document, start + inserted);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
