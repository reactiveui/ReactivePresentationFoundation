// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Compression;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Parses and builds the <c>iTXt</c> and <c>iCCP</c> chunks, whose fields the Windows Imaging Component exposes one block per chunk.</summary>
internal static class PngTextChunks
{
    /// <summary>The keyword of the iTXt chunk that carries an XMP packet.</summary>
    internal const string XmpKeyword = "XML:com.adobe.xmp";

    /// <summary>The name of the keyword field of an iTXt block.</summary>
    internal const string KeywordField = "Keyword";

    /// <summary>The name of the compression flag field of an iTXt block.</summary>
    internal const string CompressionField = "CompressionFlag";

    /// <summary>The name of the language tag field of an iTXt block.</summary>
    internal const string LanguageField = "LanguageTag";

    /// <summary>The name of the translated keyword field of an iTXt block.</summary>
    internal const string TranslatedField = "TranslatedKeyword";

    /// <summary>The name of the text field of an iTXt block.</summary>
    internal const string TextField = "TextEntry";

    /// <summary>The name of the profile name field of an iCCP block.</summary>
    internal const string ProfileNameField = "ProfileName";

    /// <summary>The name of the profile data field of an iCCP block.</summary>
    internal const string ProfileDataField = "ProfileData";

    /// <summary>The offset of the compression method byte from the keyword terminator of an iTXt chunk.</summary>
    private const int MethodOffset = 2;

    /// <summary>The number of flag bytes after the keyword of an iTXt chunk.</summary>
    private const int FlagsSize = 2;

    /// <summary>The largest inflated size accepted for a text or a profile.</summary>
    private const int MaxInflatedBytes = 32 * 1024 * 1024;

    /// <summary>The size of the buffer used to inflate.</summary>
    private const int BufferSize = 16 * 1024;

    /// <summary>Parses the fields of an iTXt chunk.</summary>
    /// <param name="data">The chunk data.</param>
    /// <param name="block">The block with the five documented fields.</param>
    /// <returns>Whether the chunk is well formed and its text could be read.</returns>
    internal static bool TryReadInternational(ReadOnlySpan<byte> data, out MetadataNode block)
    {
        block = new MetadataNode { Format = "iTXt" };
        var separator = data.IndexOf((byte)0);
        if (separator <= 0 || data.Length < separator + 1 + FlagsSize)
        {
            return false;
        }

        var compression = data[separator + 1];
        var rest = data[(separator + 1 + FlagsSize)..];
        var languageEnd = rest.IndexOf((byte)0);
        if (languageEnd < 0)
        {
            return false;
        }

        var language = rest[..languageEnd];
        rest = rest[(languageEnd + 1)..];
        var translatedEnd = rest.IndexOf((byte)0);
        if (translatedEnd < 0)
        {
            return false;
        }

        var translated = rest[..translatedEnd];
        var text = rest[(translatedEnd + 1)..];
        if (compression != 0 && (compression != 1 || data[separator + MethodOffset] != 0 || !TryInflate(text, out text)))
        {
            return false;
        }

        block.Values.Add(KeywordField, Encoding.UTF8.GetString(data[..separator]));
        block.Values.Add(CompressionField, compression);
        block.Values.Add(LanguageField, Encoding.ASCII.GetString(language));
        block.Values.Add(TranslatedField, Encoding.UTF8.GetString(translated));
        block.Values.Add(TextField, Encoding.UTF8.GetString(text));
        return true;
    }

    /// <summary>Parses the fields of an iCCP chunk.</summary>
    /// <param name="data">The chunk data: a profile name, a compression method and a zlib stream.</param>
    /// <returns>The block, or null when the chunk is malformed.</returns>
    internal static MetadataNode? ReadProfile(ReadOnlySpan<byte> data)
    {
        var separator = data.IndexOf((byte)0);
        if (separator <= 0 || data.Length < separator + FlagsSize || data[separator + 1] != 0 || !TryInflate(data[(separator + FlagsSize)..], out var profile))
        {
            return null;
        }

        var block = new MetadataNode { Format = "iCCP" };
        block.Values.Add(ProfileNameField, Encoding.Latin1.GetString(data[..separator]));
        block.Values.Add(ProfileDataField, profile.ToArray());
        return block;
    }

    /// <summary>Builds the data of an iTXt chunk from a block.</summary>
    /// <param name="block">The block with the documented fields.</param>
    /// <returns>The chunk data, or null when the block has no keyword or no text.</returns>
    internal static byte[]? BuildInternational(MetadataNode block)
    {
        if (block.Values.GetValueOrDefault(KeywordField) is not string { Length: > 0 } keyword || block.Values.GetValueOrDefault(TextField) is not string text)
        {
            return null;
        }

        var language = block.Values.GetValueOrDefault(LanguageField) as string ?? string.Empty;
        var translated = block.Values.GetValueOrDefault(TranslatedField) as string ?? string.Empty;
        var compressed = block.Values.GetValueOrDefault(CompressionField) is byte flag && flag != 0;
        var body = Encoding.UTF8.GetBytes(text);
        return
        [
            .. Encoding.UTF8.GetBytes(keyword),
            0x00,
            compressed ? (byte)1 : (byte)0,
            0x00,
            .. Encoding.ASCII.GetBytes(language),
            0x00,
            .. Encoding.UTF8.GetBytes(translated),
            0x00,
            .. compressed ? Deflate(body) : body,
        ];
    }

    /// <summary>Builds the data of an iCCP chunk from a block.</summary>
    /// <param name="block">The block with the profile name and data.</param>
    /// <returns>The chunk data, or null when a field is missing.</returns>
    internal static byte[]? BuildProfile(MetadataNode block)
    {
        return block.Values.GetValueOrDefault(ProfileNameField) is string { Length: > 0 } name && block.Values.GetValueOrDefault(ProfileDataField) is byte[] profile
            ? [.. Encoding.Latin1.GetBytes(name), 0x00, 0x00, .. Deflate(profile)]
            : null;
    }

    /// <summary>Compresses data to a zlib stream.</summary>
    /// <param name="data">The data.</param>
    /// <returns>The zlib stream.</returns>
    internal static byte[] Deflate(byte[] data)
    {
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionLevel.Optimal, true))
        {
            zlib.Write(data);
        }

        return output.ToArray();
    }

    /// <summary>Inflates a zlib stream with a size limit.</summary>
    /// <param name="compressed">The zlib stream.</param>
    /// <param name="inflated">The inflated bytes.</param>
    /// <returns>Whether the stream is valid and not larger than the limit.</returns>
    internal static bool TryInflate(ReadOnlySpan<byte> compressed, out ReadOnlySpan<byte> inflated)
    {
        inflated = default;
        try
        {
            using var input = new MemoryStream(compressed.ToArray());
            using var zlib = new ZLibStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            var buffer = new byte[BufferSize];
            int read;
            while ((read = zlib.Read(buffer)) > 0)
            {
                if (output.Length + read > MaxInflatedBytes)
                {
                    return false;
                }

                output.Write(buffer, 0, read);
            }

            inflated = output.ToArray();
            return true;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }
}
