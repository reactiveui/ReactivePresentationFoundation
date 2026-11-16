// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wayland.Tests;

/// <summary>Checks the mapping of the MIME types of a drag to the data formats of the application.</summary>
public sealed class DragMimeMapTests
{
    /// <summary>The name of the data format of Unicode text.</summary>
    private const string UnicodeText = "UnicodeText";

    /// <summary>The number of distinct formats of the offered MIME types.</summary>
    private const int DistinctFormats = 3;

    /// <summary>The MIME type of UTF-8 text.</summary>
    private const string Utf8Text = "text/plain;charset=utf-8";

    /// <summary>The MIME type of a list of URIs.</summary>
    private const string UriList = "text/uri-list";

    /// <summary>A URI list maps to the file format and text to the Unicode text format.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task MapsMimeTypesToFormats()
    {
        await Assert.That(DragMimeMap.CanonicalName(UriList)).IsEqualTo(DragMimeMap.FileDropFormat);
        await Assert.That(DragMimeMap.CanonicalName("TEXT/URI-LIST")).IsEqualTo(DragMimeMap.FileDropFormat);
        await Assert.That(DragMimeMap.CanonicalName(Utf8Text)).IsEqualTo(UnicodeText);
        await Assert.That(DragMimeMap.ExternalMimes(DragMimeMap.FileDropFormat, [])[0]).IsEqualTo(UriList);
    }

    /// <summary>The formats of an offer have no repeats and start with the best representation, and a format is read in its best MIME type.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ListsFormatsBestFirst()
    {
        string[] mimes = ["text/plain", UriList, Utf8Text, "text/html"];
        var formats = DragMimeMap.Formats(mimes);
        await Assert.That(formats.Count).IsEqualTo(DistinctFormats);
        await Assert.That(formats[0]).IsEqualTo(UnicodeText);
        await Assert.That(DragMimeMap.MimeFor(UnicodeText, mimes)).IsEqualTo(Utf8Text);
        await Assert.That(DragMimeMap.MimeFor("Rich Text Format", mimes)).IsNull();
    }

    /// <summary>A URI list round-trips the paths of files and skips comments and entries that are not local files.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task RoundTripsUriLists()
    {
        var path = Path.Combine(Path.GetTempPath(), "a b.txt");
        var encoded = DragMimeMap.EncodeUriList([path]);
        await Assert.That(System.Text.Encoding.UTF8.GetString(encoded)).Contains("%20");
        var decoded = DragMimeMap.DecodeUriList(encoded);
        await Assert.That(decoded.Length).IsEqualTo(1);
        await Assert.That(decoded[0]).IsEqualTo(path);
        var mixed = "# comment\r\nhttps://example.com/x\r\nfile:///tmp/y.txt\r\n\r\n"u8.ToArray();
        await Assert.That(DragMimeMap.DecodeUriList(mixed)[0]).IsEqualTo("/tmp/y.txt");
    }
}
