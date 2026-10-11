// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using RPF.Platform.Input;
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the pasteboard items planned for a drag that starts in a window, which needs no AppKit APIs.</summary>
public sealed class MacDragPlanTests
{
    /// <summary>The name of a format the host carries under its own name.</summary>
    private const string CustomFormat = "com.example.item";

    /// <summary>The PNG signature followed by one byte, as hexadecimal digits.</summary>
    private const string PngHex = "89504E470D0A1A0A01";

    /// <summary>Bytes of a format that is not an image of any known encoding.</summary>
    private static readonly byte[] Sample = "abc"u8.ToArray();

    /// <summary>Gets bytes that start with the PNG signature.</summary>
    private static byte[] PngBytes => Convert.FromHexString(PngHex);

    /// <summary>Unicode text and plain text share one pasteboard type, and the first of them wins.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextFormatsShareOneType()
    {
        var plan = MacDragPlan.Build([(MacDragFormats.UnicodeTextFormat, "one"u8.ToArray()), (MacDragFormats.TextFormat, "two"u8.ToArray())]);

        using (Assert.Multiple())
        {
            await Assert.That(plan.Entries.FindAll(static entry => entry.Type == MacDragFormats.TextType).Count).IsEqualTo(1);
            await Assert.That(Encoding.UTF8.GetString(plan.Entries[0].Data)).IsEqualTo("one");
        }
    }

    /// <summary>Every plan ends with the packet of the host, which holds all records, so a drag between host windows loses nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacketHoldsEveryRecord()
    {
        List<(string Name, byte[] Data)> records = [(MacDragFormats.HtmlFormat, "<b/>"u8.ToArray()), (CustomFormat, Sample)];

        var plan = MacDragPlan.Build(records);
        var packet = ClipboardPacket.Decode(plan.Entries[^1].Data);

        using (Assert.Multiple())
        {
            await Assert.That(plan.Entries[^1].Type).IsEqualTo(MacDragFormats.PacketType);
            await Assert.That(packet).IsNotNull();
            await Assert.That(packet!.ConvertAll(static record => record.Name)).IsEquivalentTo([MacDragFormats.HtmlFormat, CustomFormat]);
        }
    }

    /// <summary>A format without a standard type is carried under its own name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomFormatKeepsItsName()
    {
        var plan = MacDragPlan.Build([(CustomFormat, Sample)]);

        await Assert.That(plan.Entries[0].Type).IsEqualTo(CustomFormat);
    }

    /// <summary>The absolute paths of a file list become files, and relative paths are dropped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FileListKeepsAbsolutePaths()
    {
        var absolute = Path.GetFullPath("dragged.txt");
        var plan = MacDragPlan.Build([(MacDragFormats.FileDropFormat, Encoding.UTF8.GetBytes($"{absolute}\nrelative.txt\n"))]);

        using (Assert.Multiple())
        {
            await Assert.That(plan.Files.Count).IsEqualTo(1);
            await Assert.That(plan.Files[0]).IsEqualTo(absolute);
            await Assert.That(plan.Entries.Exists(static entry => entry.Type == MacDragFormats.FileUrlType)).IsFalse();
        }
    }

    /// <summary>A PNG bitmap is published as PNG and a bitmap of another encoding is left to the packet.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyPngBitmapsGetATypeOfTheirOwn()
    {
        var png = MacDragPlan.Build([(MacDragFormats.BitmapFormat, PngBytes)]);
        var other = MacDragPlan.Build([(MacDragFormats.BitmapFormat, Sample)]);

        using (Assert.Multiple())
        {
            await Assert.That(png.Entries[0].Type).IsEqualTo(MacDragFormats.PngType);
            await Assert.That(other.Entries.Exists(static entry => entry.Type == MacDragFormats.PngType)).IsFalse();
        }
    }
}
