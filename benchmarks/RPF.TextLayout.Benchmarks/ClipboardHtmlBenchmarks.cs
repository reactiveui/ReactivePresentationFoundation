// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using AngleSharp.Html.Parser;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Separates HTML parsing from complete rich text loading and saving.</summary>
public class ClipboardHtmlBenchmarks
{
    /// <summary>Represents markup with optional end tags and named entities.</summary>
    private const string Fragment = "<p>A <b>formatted</b> word &amp; caf&eacute;<br>next line<p>More text";

    /// <summary>The encoded document submitted through the public codec.</summary>
    private byte[] _encoded = [];

    /// <summary>The same input for the parser-only benchmark.</summary>
    private string _html = string.Empty;

    /// <summary>The source document for export.</summary>
    private TextRange? _source;

    /// <summary>Gets or sets the number of repeated fragments.</summary>
    [Params(16, 256)]
    public int Fragments { get; set; }

    /// <summary>Prepares matching input for all operations.</summary>
    [GlobalSetup]
    public void Setup()
    {
        Clipboard.Backend = new BenchmarkClipboard();
        var builder = new StringBuilder(Fragment.Length * Fragments);
        for (var index = 0; index < Fragments; index++)
        {
            _ = builder.Append(Fragment);
        }

        _html = builder.ToString();
        _encoded = Encoding.UTF8.GetBytes(_html);
        var source = new FlowDocument();
        ReadHtml(source);
        _source = new(source.ContentStart, source.ContentEnd);
    }

    /// <summary>Builds and disposes the AngleSharp document without invoking rich text conversion.</summary>
    /// <returns>The number of top-level HTML elements.</returns>
    [Benchmark]
    public int ParseHtml()
    {
        using var document = new HtmlParser().ParseDocument(_html);
        return document.Body!.ChildElementCount;
    }

    /// <summary>Loads the encoded markup through the public rich text codec.</summary>
    /// <returns>The number of materialized blocks.</returns>
    [Benchmark]
    public int LoadHtml()
    {
        var document = new FlowDocument();
        ReadHtml(document);
        return document.Blocks.Count;
    }

    /// <summary>Pastes the formatted HTML through the editor's tolerant clipboard path.</summary>
    /// <returns>The number of materialized blocks.</returns>
    [Benchmark]
    public int PasteClipboardHtml()
    {
        var editor = new RichTextBox { IsUndoEnabled = false };
        Clipboard.SetDataObject(new DataObject(DataFormats.Html, _html));
        editor.Paste();
        return editor.Document.Blocks.Count;
    }

    /// <summary>Saves the prepared rich text through the public codec.</summary>
    /// <returns>The number of bytes serialized.</returns>
    [Benchmark]
    public long SaveHtml()
    {
        using var stream = new MemoryStream();
        (_source ?? throw new InvalidOperationException("The workload has not been set up.")).Save(stream, DataFormats.Html);
        return stream.Length;
    }

    /// <summary>Loads one document from the prepared markup.</summary>
    /// <param name="document">The destination document.</param>
    private void ReadHtml(FlowDocument document)
    {
        using var stream = new MemoryStream(_encoded, writable: false);
        new TextRange(document.ContentStart, document.ContentEnd).Load(stream, DataFormats.Html);
    }

    /// <summary>Supplies the clipboard payload without desktop or clipboard-manager overhead.</summary>
    private sealed class BenchmarkClipboard : IClipboardBackend
    {
        /// <summary>The currently published payload.</summary>
        private IDataObject _data = new DataObject();

        /// <inheritdoc/>
        public IDataObject GetDataObject() => _data;

        /// <inheritdoc/>
        public void SetDataObject(IDataObject data, bool copy) => _data = data;

        /// <inheritdoc/>
        public void Clear() => _data = new DataObject();
    }
}
