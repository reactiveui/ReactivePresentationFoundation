// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Media.Decoder.Tests;

/// <summary>Checks the managed reader of the Script Command Object of an ASF header and the timeline that reports its commands.</summary>
public sealed class AsfScriptCommandTests
{
    /// <summary>The number of bytes of a GUID.</summary>
    private const int GuidLength = 16;

    /// <summary>The number of bytes of the fixed part of an ASF header object.</summary>
    private const int HeaderLength = 30;

    /// <summary>The number of bytes of the GUID and size that start every ASF object.</summary>
    private const int ObjectHeaderLength = GuidLength + sizeof(ulong);

    /// <summary>The first reserved byte of the header object.</summary>
    private const byte ReservedOne = 1;

    /// <summary>The second reserved byte of the header object.</summary>
    private const byte ReservedTwo = 2;

    /// <summary>The time of the first command in milliseconds.</summary>
    private const uint FirstTime = 500;

    /// <summary>The time of the last command in milliseconds.</summary>
    private const uint LastTime = 2500;

    /// <summary>The time of the caption command in milliseconds.</summary>
    private const uint CaptionTime = 1000;

    /// <summary>The time of the local command in milliseconds.</summary>
    private const uint LocalTime = 300;

    /// <summary>The time of the early command in milliseconds.</summary>
    private const uint EarlyTime = 10;

    /// <summary>The time of the late command in milliseconds.</summary>
    private const uint LateTime = 20;

    /// <summary>A type index that no type has.</summary>
    private const ushort MissingType = 5;

    /// <summary>The number of commands of the ordering test.</summary>
    private const int CommandCount = 3;

    /// <summary>The number of commands that are due once the position reaches two seconds.</summary>
    private const int DueByTwoSeconds = 2;

    /// <summary>The number of bytes cut from the end of a header.</summary>
    private const int TruncatedBytes = 4;

    /// <summary>The number of bytes of a buffer that is too short for a header.</summary>
    private const int JunkLength = 3;

    /// <summary>The number of bytes after the header in the stream test.</summary>
    private const int PaddingLength = 64;

    /// <summary>The number of bytes of the file properties object data.</summary>
    private const int PropertiesLength = 8;

    /// <summary>The ticks of one second.</summary>
    private const long OneSecond = TimeSpan.TicksPerSecond;

    /// <summary>The ticks of two seconds.</summary>
    private const long TwoSeconds = OneSecond * 2;

    /// <summary>The ticks of three seconds.</summary>
    private const long ThreeSeconds = OneSecond * 3;

    /// <summary>The ticks of five seconds.</summary>
    private const long FiveSeconds = OneSecond * 5;

    /// <summary>The ticks of six seconds.</summary>
    private const long SixSeconds = OneSecond * 6;

    /// <summary>The ticks of half a second.</summary>
    private const long HalfSecond = OneSecond / 2;

    /// <summary>The traversal after the first seek.</summary>
    private const ulong SecondTraversal = 2;

    /// <summary>The traversal after the second seek.</summary>
    private const ulong ThirdTraversal = 3;

    /// <summary>The ticks of a millisecond.</summary>
    private const long Millisecond = TimeSpan.TicksPerMillisecond;

    /// <summary>The ASF Header Object GUID.</summary>
    private static readonly Guid HeaderGuid = new("75B22630-668E-11CF-A6D9-00AA0062CE6C");

    /// <summary>The Script Command Object GUID.</summary>
    private static readonly Guid ScriptGuid = new("1EFB1A30-0B62-11D0-A39B-00A0C90348F6");

    /// <summary>The reserved GUID inside the Script Command Object.</summary>
    private static readonly Guid ReservedGuid = new("4B1ACBE3-100B-11D0-A39B-00A0C90348F6");

    /// <summary>The GUID of an unrelated header object, the File Properties Object.</summary>
    private static readonly Guid FilePropertiesGuid = new("8CABDCA1-A947-11CF-8EE4-00C00C205365");

    /// <summary>A header with two types and three commands in file order yields the commands in time order with their type names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParseReturnsCommandsInTimeOrder()
    {
        var header = BuildHeader(true, ["TEXT", "URL"], [(LastTime, 0, "second"), (FirstTime, 1, "http://example.test/"), (FirstTime, 0, "first")]);

        var commands = AsfScriptCommandReader.Parse(header);

        await Assert.That(commands.Length).IsEqualTo(CommandCount);
        await Assert.That(commands[0]).IsEqualTo(new(Millisecond * FirstTime, "URL", "http://example.test/"));
        await Assert.That(commands[1]).IsEqualTo(new(Millisecond * FirstTime, "TEXT", "first"));
        await Assert.That(commands[2]).IsEqualTo(new(Millisecond * LastTime, "TEXT", "second"));
    }

    /// <summary>A header without a Script Command Object, a command with a type index out of range, and a truncated object yield no or fewer commands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParseIgnoresMissingAndMalformedObjects()
    {
        var without = BuildHeader(false, [], []);
        var badIndex = BuildHeader(true, ["TEXT"], [(EarlyTime, MissingType, "lost"), (LateTime, 0, "kept")]);
        var truncated = BuildHeader(true, ["TEXT"], [(EarlyTime, 0, "cut")]);
        var cut = truncated.AsSpan(0, truncated.Length - TruncatedBytes).ToArray();
        BinaryPrimitives.WriteUInt64LittleEndian(cut.AsSpan(GuidLength), (ulong)cut.Length);

        await Assert.That(AsfScriptCommandReader.Parse(without).Length).IsEqualTo(0);
        await Assert.That(AsfScriptCommandReader.Parse(badIndex).Length).IsEqualTo(1);
        await Assert.That(AsfScriptCommandReader.Parse(cut).Length).IsEqualTo(0);
        await Assert.That(AsfScriptCommandReader.Parse(new byte[JunkLength]).Length).IsEqualTo(0);
    }

    /// <summary>A stream that is not ASF yields no commands, and an ASF stream is read from its header through the stream reader.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StreamReaderReadsOnlyAsfHeaders()
    {
        var header = BuildHeader(true, ["TEXT"], [(CaptionTime, 0, "caption")]);
        var padded = new byte[header.Length + PaddingLength];
        header.CopyTo(padded, 0);
        await using var asf = new MemoryStream(padded);
        await using var other = new MemoryStream(new byte[padded.Length]);

        var found = await AsfScriptCommandReader.ReadAsync(asf, CancellationToken.None);
        var none = await AsfScriptCommandReader.ReadAsync(other, CancellationToken.None);

        await Assert.That(found.Length).IsEqualTo(1);
        await Assert.That(found[0].Parameter).IsEqualTo("caption");
        await Assert.That(none.Length).IsEqualTo(0);
    }

    /// <summary>A local file is read through the path loader, and a missing file yields no commands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LoaderReadsLocalFiles()
    {
        var path = Path.Combine(Path.GetTempPath(), $"asf-script-{Guid.NewGuid():N}.asf");
        await File.WriteAllBytesAsync(path, BuildHeader(true, ["TEXT"], [(LocalTime, 0, "local")]));
        try
        {
            var found = await AsfScriptCommandReader.LoadAsync(path, CancellationToken.None);
            var missing = await AsfScriptCommandReader.LoadAsync($"{path}.missing", CancellationToken.None);

            await Assert.That(found.Length).IsEqualTo(1);
            await Assert.That(found[0].Type).IsEqualTo("TEXT");
            await Assert.That(missing.Length).IsEqualTo(0);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>The timeline reports a command once when the playing position reaches it, skips commands passed by a seek, and reports nothing while paused.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TimelineReportsCommandsAsThePositionPassesThem()
    {
        var commands = new[]
        {
            new AsfScriptCommand(OneSecond, "TEXT", "one"),
            new AsfScriptCommand(TwoSeconds, "TEXT", "two"),
            new AsfScriptCommand(ThreeSeconds, "TEXT", "three"),
        };
        var timeline = new AsfScriptCommandTimeline(commands);
        var due = new List<AsfScriptCommand>();

        timeline.Advance(1, 0, true, due);
        timeline.Advance(1, HalfSecond, true, due);
        await Assert.That(due.Count).IsEqualTo(0);

        timeline.Advance(1, TwoSeconds, false, due);
        await Assert.That(due.Count).IsEqualTo(0);

        timeline.Advance(1, TwoSeconds, true, due);
        await Assert.That(due.Count).IsEqualTo(DueByTwoSeconds);
        await Assert.That(due[1].Parameter).IsEqualTo("two");

        due.Clear();
        timeline.Advance(SecondTraversal, 0, true, due);
        timeline.Advance(SecondTraversal, ThreeSeconds, true, due);
        await Assert.That(due.Count).IsEqualTo(CommandCount);

        due.Clear();
        timeline.Advance(ThirdTraversal, FiveSeconds, true, due);
        timeline.Advance(ThirdTraversal, SixSeconds, true, due);
        await Assert.That(due.Count).IsEqualTo(0);
    }

    /// <summary>Appends a script object to a generated ASF header while preserving its media packets.</summary>
    /// <param name="path">The generated ASF file with file properties as its first child.</param>
    /// <returns>Completion of the file update.</returns>
    internal static async Task AddCaptionAsync(string path)
    {
        var original = await File.ReadAllBytesAsync(path);
        await Assert.That(new Guid(original.AsSpan(0, GuidLength))).IsEqualTo(HeaderGuid);
        await Assert.That(new Guid(original.AsSpan(HeaderLength, GuidLength))).IsEqualTo(FilePropertiesGuid);
        var script = Object(ScriptGuid, ScriptData(["TEXT"], [(FirstTime, 0, "video caption")]));
        int headerSize = checked((int)BinaryPrimitives.ReadUInt64LittleEndian(original.AsSpan(GuidLength)));
        var updated = new byte[original.Length + script.Length];
        original.AsSpan(0, headerSize).CopyTo(updated);
        script.CopyTo(updated, headerSize);
        original.AsSpan(headerSize).CopyTo(updated.AsSpan(headerSize + script.Length));
        var count = BinaryPrimitives.ReadUInt32LittleEndian(original.AsSpan(ObjectHeaderLength));
        BinaryPrimitives.WriteUInt32LittleEndian(updated.AsSpan(ObjectHeaderLength), count + 1);
        BinaryPrimitives.WriteUInt64LittleEndian(updated.AsSpan(GuidLength), (ulong)(headerSize + script.Length));

        // The first File Properties field after the file identifier is the complete file size.
        const int FileSizeOffset = HeaderLength + ObjectHeaderLength + GuidLength;
        BinaryPrimitives.WriteUInt64LittleEndian(updated.AsSpan(FileSizeOffset), (ulong)updated.Length);
        await File.WriteAllBytesAsync(path, updated);
    }

    /// <summary>Builds an ASF Header Object, optionally with a Script Command Object after a File Properties Object.</summary>
    /// <param name="withScript">Whether to add the Script Command Object.</param>
    /// <param name="types">The command type names.</param>
    /// <param name="commands">The commands as time in milliseconds, type index and name.</param>
    /// <returns>The header bytes.</returns>
    private static byte[] BuildHeader(bool withScript, string[] types, (uint Milliseconds, ushort Type, string Name)[] commands)
    {
        var children = new List<byte[]> { Object(FilePropertiesGuid, new byte[PropertiesLength]) };
        if (withScript)
        {
            children.Add(Object(ScriptGuid, ScriptData(types, commands)));
        }

        var childLength = 0;
        foreach (var child in children)
        {
            childLength += child.Length;
        }

        var header = new byte[HeaderLength + childLength];
        HeaderGuid.ToByteArray().CopyTo(header, 0);
        BinaryPrimitives.WriteUInt64LittleEndian(header.AsSpan(GuidLength), (ulong)header.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(ObjectHeaderLength), (uint)children.Count);
        header[HeaderLength - sizeof(ushort)] = ReservedOne;
        header[HeaderLength - 1] = ReservedTwo;
        var offset = HeaderLength;
        foreach (var child in children)
        {
            child.CopyTo(header, offset);
            offset += child.Length;
        }

        return header;
    }

    /// <summary>Wraps data in an ASF object.</summary>
    /// <param name="id">The object GUID.</param>
    /// <param name="data">The object data.</param>
    /// <returns>The object bytes.</returns>
    private static byte[] Object(Guid id, byte[] data)
    {
        var bytes = new byte[ObjectHeaderLength + data.Length];
        id.ToByteArray().CopyTo(bytes, 0);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes.AsSpan(GuidLength), (ulong)bytes.Length);
        data.CopyTo(bytes, ObjectHeaderLength);
        return bytes;
    }

    /// <summary>Builds the data of a Script Command Object.</summary>
    /// <param name="types">The command type names.</param>
    /// <param name="commands">The commands.</param>
    /// <returns>The object data.</returns>
    private static byte[] ScriptData(string[] types, (uint Milliseconds, ushort Type, string Name)[] commands)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, System.Text.Encoding.Unicode);
        writer.Write(ReservedGuid.ToByteArray());
        writer.Write((ushort)commands.Length);
        writer.Write((ushort)types.Length);
        foreach (var type in types)
        {
            WriteName(writer, type);
        }

        foreach (var (milliseconds, type, name) in commands)
        {
            writer.Write(milliseconds);
            writer.Write(type);
            WriteName(writer, name);
        }

        writer.Flush();
        return stream.ToArray();
    }

    /// <summary>Writes a length-prefixed UTF-16 name with its terminating null.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="name">The name.</param>
    private static void WriteName(BinaryWriter writer, string name)
    {
        writer.Write((ushort)(name.Length + 1));
        writer.Write(System.Text.Encoding.Unicode.GetBytes(name));
        writer.Write((ushort)0);
    }
}
