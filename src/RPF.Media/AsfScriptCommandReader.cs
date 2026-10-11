// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Net.Http;

namespace RPF.Media;

/// <summary>Reads the Script Command Object of the header of an ASF file or download in managed code.</summary>
internal static class AsfScriptCommandReader
{
    /// <summary>The size of the GUID and size fields that start every ASF object.</summary>
    private const int ObjectHeaderBytes = 24;

    /// <summary>The size of the ASF Header Object up to its first child object: GUID, size, object count and two reserved bytes.</summary>
    private const int HeaderObjectBytes = 30;

    /// <summary>The size of a GUID.</summary>
    private const int GuidBytes = 16;

    /// <summary>The largest header the reader accepts, in bytes.</summary>
    private const int MaximumHeaderBytes = Kibi * Kibi * HeaderMebibytes;

    /// <summary>The ticks of one millisecond.</summary>
    private const long TicksPerMillisecond = TimeSpan.TicksPerMillisecond;

    /// <summary>The size of the fixed fields of the Script Command Object after its reserved GUID: two counts.</summary>
    private const int ScriptCountsBytes = 4;

    /// <summary>The size of the fixed fields of one command: presentation time, type index and name length.</summary>
    private const int CommandFixedBytes = 8;

    /// <summary>The offset of the type index inside the fixed fields of a command.</summary>
    private const int TypeIndexOffset = 4;

    /// <summary>The offset of the name length inside the fixed fields of a command.</summary>
    private const int NameLengthOffset = 6;

    /// <summary>The number of mebibytes of the largest header.</summary>
    private const int HeaderMebibytes = 16;

    /// <summary>The number of kibibytes of a mebibyte.</summary>
    private const int Kibi = 1024;

    /// <summary>The redirects a download follows.</summary>
    private const int MaximumRedirects = 5;

    /// <summary>The bytes of one UTF-16 code unit.</summary>
    private const int CharBytes = 2;

    /// <summary>The seconds an HTTP header download may take.</summary>
    private const int DownloadSeconds = 30;

    /// <summary>The ASF Header Object GUID, 75B22630-668E-11CF-A6D9-00AA0062CE6C.</summary>
    private static readonly Guid HeaderObject = new("75B22630-668E-11CF-A6D9-00AA0062CE6C");

    /// <summary>The Script Command Object GUID, 1EFB1A30-0B62-11D0-A39B-00A0C90348F6.</summary>
    private static readonly Guid ScriptCommandObject = new("1EFB1A30-0B62-11D0-A39B-00A0C90348F6");

    /// <summary>The client of header downloads; it sends no default credentials and keeps no cookies.</summary>
    private static readonly HttpClient Client = new(new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = true, MaxAutomaticRedirections = MaximumRedirects });

    /// <summary>Reads the commands of a local file or an http or https address; every other container, and every failure, yields no commands.</summary>
    /// <param name="source">The absolute local path or the http or https address.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The commands in presentation order; empty when the source has none.</returns>
    internal static async Task<AsfScriptCommand[]> LoadAsync(string source, CancellationToken cancellationToken)
    {
        try
        {
            if (source.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || source.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return await LoadHttpAsync(source, cancellationToken).ConfigureAwait(false);
            }

            var stream = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.Asynchronous | FileOptions.SequentialScan);
            await using (stream.ConfigureAwait(false))
            {
                return await ReadAsync(stream, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or HttpRequestException or OperationCanceledException or NotSupportedException
            or ArgumentException or InvalidOperationException)
        {
            return [];
        }
    }

    /// <summary>Reads the commands from the start of a stream.</summary>
    /// <param name="stream">The stream positioned at the start of the file.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The commands in presentation order; empty when the stream is not an ASF file or has no commands.</returns>
    internal static async Task<AsfScriptCommand[]> ReadAsync(Stream stream, CancellationToken cancellationToken)
    {
        var fixedPart = new byte[HeaderObjectBytes];
        if (!await TryFillAsync(stream, fixedPart, cancellationToken).ConfigureAwait(false) || new Guid(fixedPart.AsSpan(0, GuidBytes)) != HeaderObject)
        {
            return [];
        }

        var size = BinaryPrimitives.ReadUInt64LittleEndian(fixedPart.AsSpan(GuidBytes));
        if (size is < HeaderObjectBytes or > MaximumHeaderBytes)
        {
            return [];
        }

        var header = new byte[(int)size];
        fixedPart.CopyTo(header, 0);
        var rest = header.AsMemory(HeaderObjectBytes);
        return await TryFillAsync(stream, rest, cancellationToken).ConfigureAwait(false) ? Parse(header) : [];
    }

    /// <summary>Parses a complete ASF Header Object.</summary>
    /// <param name="header">The header bytes, starting with the header GUID.</param>
    /// <returns>The commands in presentation order; empty when the header is not an ASF header, has no script command object, or is malformed.</returns>
    internal static AsfScriptCommand[] Parse(ReadOnlySpan<byte> header)
    {
        if (header.Length < HeaderObjectBytes || new Guid(header[..GuidBytes]) != HeaderObject)
        {
            return [];
        }

        var size = 0;
        for (var offset = HeaderObjectBytes; header.Length - offset >= ObjectHeaderBytes; offset += size)
        {
            var declared = BinaryPrimitives.ReadUInt64LittleEndian(header[(offset + GuidBytes)..]);
            if (declared < ObjectHeaderBytes || declared > (ulong)(header.Length - offset))
            {
                return [];
            }

            size = (int)declared;
            if (new Guid(header.Slice(offset, GuidBytes)) == ScriptCommandObject)
            {
                return ParseScriptObject(header.Slice(offset + ObjectHeaderBytes, size - ObjectHeaderBytes));
            }
        }

        return [];
    }

    /// <summary>Downloads the start of an http or https source and reads its header.</summary>
    /// <param name="source">The address.</param>
    /// <param name="cancellationToken">Cancels the download.</param>
    /// <returns>The commands in presentation order.</returns>
    private static async Task<AsfScriptCommand[]> LoadHttpAsync(string source, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(DownloadSeconds));
        using var request = new HttpRequestMessage(HttpMethod.Get, source);
        using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return [];
        }

        var body = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
        await using (body.ConfigureAwait(false))
        {
            return await ReadAsync(body, timeout.Token).ConfigureAwait(false);
        }
    }

    /// <summary>Fills a buffer from a stream.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="buffer">The buffer to fill completely.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>Whether the stream held enough bytes.</returns>
    private static async Task<bool> TryFillAsync(Stream stream, Memory<byte> buffer, CancellationToken cancellationToken)
    {
        var read = 0;
        for (var filled = 0; filled < buffer.Length; filled += read)
        {
            read = await stream.ReadAsync(buffer[filled..], cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Parses the data of a Script Command Object.</summary>
    /// <param name="data">The object data after its GUID and size.</param>
    /// <returns>The commands in presentation order; empty when the object is malformed.</returns>
    private static AsfScriptCommand[] ParseScriptObject(ReadOnlySpan<byte> data)
    {
        if (data.Length < GuidBytes + ScriptCountsBytes)
        {
            return [];
        }

        int commandCount = BinaryPrimitives.ReadUInt16LittleEndian(data[GuidBytes..]);
        int typeCount = BinaryPrimitives.ReadUInt16LittleEndian(data[(GuidBytes + CharBytes)..]);
        var offset = GuidBytes + ScriptCountsBytes;
        var types = new string[typeCount];
        for (var index = 0; index < typeCount; index++)
        {
            if (!TryReadName(data, ref offset, out types[index]!))
            {
                return [];
            }
        }

        var commands = new AsfScriptCommand[commandCount];
        var count = 0;
        for (var index = 0; index < commandCount; index++)
        {
            if (data.Length - offset < CommandFixedBytes)
            {
                return [];
            }

            var milliseconds = BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]);
            int typeIndex = BinaryPrimitives.ReadUInt16LittleEndian(data[(offset + TypeIndexOffset)..]);
            offset += NameLengthOffset;
            if (!TryReadName(data, ref offset, out var name))
            {
                return [];
            }

            if (typeIndex < typeCount)
            {
                commands[count] = new(milliseconds * TicksPerMillisecond, types[typeIndex], name);
                count++;
            }
        }

        if (count < commands.Length)
        {
            Array.Resize(ref commands, count);
        }

        SortByTime(commands);
        return commands;
    }

    /// <summary>Reads a length-prefixed UTF-16 name; the length counts the UTF-16 units including the terminating null.</summary>
    /// <param name="data">The object data.</param>
    /// <param name="offset">The position of the length, advanced past the name.</param>
    /// <param name="name">The name without its terminator.</param>
    /// <returns>Whether the name lies within the data.</returns>
    private static bool TryReadName(ReadOnlySpan<byte> data, ref int offset, out string name)
    {
        name = string.Empty;
        var lengthAt = offset;
        if (data.Length - lengthAt < CharBytes)
        {
            return false;
        }

        int units = BinaryPrimitives.ReadUInt16LittleEndian(data[lengthAt..]);
        var bytes = units * CharBytes;
        if (data.Length - lengthAt - CharBytes < bytes)
        {
            return false;
        }

        var text = data.Slice(lengthAt + CharBytes, bytes);
        var end = units;
        while (end > 0 && BinaryPrimitives.ReadUInt16LittleEndian(text[((end - 1) * CharBytes)..]) == 0)
        {
            end--;
        }

        name = string.Create(end, text, static (span, source) =>
        {
            for (var index = 0; index < span.Length; index++)
            {
                span[index] = (char)BinaryPrimitives.ReadUInt16LittleEndian(source[(index * CharBytes)..]);
            }
        });
        offset = lengthAt + CharBytes + bytes;
        return true;
    }

    /// <summary>Sorts commands by time, keeping the file order of commands with the same time.</summary>
    /// <param name="commands">The commands, sorted in place.</param>
    private static void SortByTime(AsfScriptCommand[] commands)
    {
        for (var index = 1; index < commands.Length; index++)
        {
            var current = commands[index];
            var target = index - 1;
            while (target >= 0 && commands[target].Ticks > current.Ticks)
            {
                commands[target + 1] = commands[target];
                target--;
            }

            commands[target + 1] = current;
        }
    }
}
