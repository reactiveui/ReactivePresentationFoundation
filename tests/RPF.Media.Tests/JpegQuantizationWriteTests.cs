// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.BitmapMetadataTestImages;
using static RPF.Media.Tests.BitmapMetadataTestValues;

namespace RPF.Media.Tests;

/// <summary>Checks that JpegBitmapEncoder writes the quantization tables that the frame metadata holds at /luminance/TableEntry and /chrominance/TableEntry.</summary>
[NotInParallel]
public sealed class JpegQuantizationWriteTests
{
    /// <summary>The number of entries of a quantization table.</summary>
    private const int TableSize = 64;

    /// <summary>The offset of the luminance table entries in the luminance test.</summary>
    private const int LumaOffset = 2;

    /// <summary>The offset of the chrominance table entries in the two table test.</summary>
    private const int ChromaOffset = 3;

    /// <summary>The query of the luminance table.</summary>
    private const string LuminanceQuery = "/luminance/TableEntry";

    /// <summary>The query of the chrominance table.</summary>
    private const string ChrominanceQuery = "/chrominance/TableEntry";

    /// <summary>A luminance table in the metadata is written to the file, and the chrominance table keeps the one of the quality level.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LuminanceTableIsWritten()
    {
        var table = Table(LumaOffset);
        var metadata = new BitmapMetadata("jpg");
        metadata.SetQuery(LuminanceQuery, table);
        var written = FirstFrameMetadata(Encode(new JpegBitmapEncoder(), metadata));
        var standard = FirstFrameMetadata(Encode(new JpegBitmapEncoder(), null));

        await Assert.That(((byte[])written.GetQuery(LuminanceQuery)!).AsSpan().SequenceEqual(table)).IsTrue();
        await Assert.That(((byte[])written.GetQuery(ChrominanceQuery)!).AsSpan().SequenceEqual((byte[])standard.GetQuery(ChrominanceQuery)!)).IsTrue();
    }

    /// <summary>Both tables are written, and the written file still decodes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BothTablesAreWrittenAndTheFileDecodes()
    {
        var luma = Table(1);
        var chroma = Table(ChromaOffset);
        var metadata = new BitmapMetadata("jpg");
        metadata.SetQuery(LuminanceQuery, luma);
        metadata.SetQuery(ChrominanceQuery, chroma);
        var file = Encode(new JpegBitmapEncoder(), metadata);
        var written = FirstFrameMetadata(file);

        await Assert.That(((byte[])written.GetQuery(LuminanceQuery)!).AsSpan().SequenceEqual(luma)).IsTrue();
        await Assert.That(((byte[])written.GetQuery(ChrominanceQuery)!).AsSpan().SequenceEqual(chroma)).IsTrue();
        await Assert.That(file.Length > 0).IsTrue();
    }

    /// <summary>A table that does not have 64 entries makes the save fail.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShortTableIsRejected()
    {
        var metadata = new BitmapMetadata("jpg");
        metadata.SetQuery(LuminanceQuery, new byte[TableSize - 1]);

        await Assert.That(() => Encode(new JpegBitmapEncoder(), metadata)).Throws<ArgumentException>();
    }

    /// <summary>A table with a zero entry makes the save fail.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ZeroEntryIsRejected()
    {
        var metadata = new BitmapMetadata("jpg");
        metadata.SetQuery(ChrominanceQuery, new byte[TableSize]);

        await Assert.That(() => Encode(new JpegBitmapEncoder(), metadata)).Throws<ArgumentException>();
    }

    /// <summary>Builds a table whose entries are the position plus an offset.</summary>
    /// <param name="offset">The offset.</param>
    /// <returns>The 64 entries in zigzag order.</returns>
    private static byte[] Table(int offset)
    {
        var table = new byte[TableSize];
        for (var i = 0; i < table.Length; i++)
        {
            table[i] = (byte)(i + offset);
        }

        return table;
    }
}
