// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using SafeSign.Signing;

namespace RPF.Signing;

/// <summary>Implements JetBrains marketplace-zip-signer signature scheme version 1.</summary>
internal static class JetBrainsZipSignature
{
    /// <summary>FirstField for the JetBrains signature format.</summary>
    private const int FirstField = 1;

    /// <summary>SecondField for the JetBrains signature format.</summary>
    private const int SecondField = 2;

    /// <summary>DigestSha384 for the JetBrains signature format.</summary>
    private const int DigestSha384 = 2;

    /// <summary>SignatureRsa512 for the JetBrains signature format.</summary>
    private const int SignatureRsa512 = 2;

    /// <summary>SignatureDsa for the JetBrains signature format.</summary>
    private const int SignatureDsa = 3;

    /// <summary>SignatureEcdsa for the JetBrains signature format.</summary>
    private const int SignatureEcdsa = 4;

    /// <summary>BytesWireType for the JetBrains signature format.</summary>
    private const int BytesWireType = 2;

    /// <summary>TagShift for the JetBrains signature format.</summary>
    private const int TagShift = 3;

    /// <summary>DiskOffset for the JetBrains signature format.</summary>
    private const int DiskOffset = 4;

    /// <summary>ChunkPrefixSize for the JetBrains signature format.</summary>
    private const int ChunkPrefixSize = 5;

    /// <summary>VarintBits for the JetBrains signature format.</summary>
    private const int VarintBits = 7;

    /// <summary>BlockHeaderSize for the JetBrains signature format.</summary>
    private const int BlockHeaderSize = 8;

    /// <summary>TotalEntriesOffset for the JetBrains signature format.</summary>
    private const int TotalEntriesOffset = 10;

    /// <summary>DirectorySizeOffset for the JetBrains signature format.</summary>
    private const int DirectorySizeOffset = 12;

    /// <summary>DirectoryOffset for the JetBrains signature format.</summary>
    private const int DirectoryOffset = 16;

    /// <summary>CommentLengthOffset for the JetBrains signature format.</summary>
    private const int CommentLengthOffset = 20;

    /// <summary>EocdSize for the JetBrains signature format.</summary>
    private const int EocdSize = 22;

    /// <summary>BlockFooterSize for the JetBrains signature format.</summary>
    private const int BlockFooterSize = 24;

    /// <summary>BlockOverhead for the JetBrains signature format.</summary>
    private const int BlockOverhead = 32;

    /// <summary>LastVarintShift for the JetBrains signature format.</summary>
    private const int LastVarintShift = 63;

    /// <summary>VarintWidth for the JetBrains signature format.</summary>
    private const int VarintWidth = 64;

    /// <summary>VarintMask for the JetBrains signature format.</summary>
    private const int VarintMask = 127;

    /// <summary>VarintContinuation for the JetBrains signature format.</summary>
    private const int VarintContinuation = 128;

    /// <summary>MaxEocdSize for the JetBrains signature format.</summary>
    private const int MaxEocdSize = 65_557;

    /// <summary>EocdMagic for the JetBrains signature format.</summary>
    private const uint EocdMagic = 0x06054b50;

    /// <summary>ChunkMarker for the JetBrains signature format.</summary>
    private const int ChunkMarker = 0x5a;

    /// <summary>ChunkSize for the JetBrains signature format.</summary>
    private const int ChunkSize = 1024 * 1024;

    /// <summary>Gets the signing block magic for the JetBrains signature format.</summary>
    private static ReadOnlySpan<byte> Magic => "@PK Sig Block 42"u8;

    /// <summary>SignAsync for the JetBrains signature format.</summary>
    /// <param name="input">The input.</param>
    /// <param name="output">The output.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="certificate">The certificate.</param>
    /// <returns>The operation result.</returns>
    internal static async Task SignAsync(string input, string output, ISigningProvider provider, SigningCertificate certificate)
    {
        var archive = await File.ReadAllBytesAsync(input).ConfigureAwait(false);
        var layout = ReadLayout(archive);
        var digests = new List<byte[]>();
        var signers = new List<byte[]>();
        if (layout.Metadata.Length != 0)
        {
            Check(archive, layout, null);
            var content = ReadContent(layout.Metadata);
            digests.AddRange(SelectData(content, 1));
            signers.AddRange(SelectData(content, SecondField));
        }

        using var rsa = certificate.Certificate.GetRSAPublicKey();
        using var ec = certificate.Certificate.GetECDsaPublicKey();
        if (rsa is null && ec is null)
        {
            throw new CryptographicException("JetBrains signing requires an RSA or ECDSA certificate.");
        }

        var algorithm = rsa is null ? DigestSha384 : 0;
        var signatureAlgorithm = rsa is null ? SignatureEcdsa : 0;
        var hash = HashName(algorithm);
        var digest = ComputeDigest(archive, layout, hash);
        if (!digests.Exists(d => Algorithm(Parse(d)) == algorithm))
        {
            digests.Add(Message(Scalar(FirstField, algorithm), Bytes(SecondField, digest)));
        }

        var signature = await provider.SignDigestAsync(new(HashData(digest, hash), hash), CancellationToken.None).ConfigureAwait(false);
        var signerFields = new List<byte[]> { Bytes(FirstField, certificate.Certificate.RawData) };
        foreach (var chainCertificate in certificate.Chain)
        {
            signerFields.Add(Bytes(FirstField, chainCertificate.RawData));
        }

        signerFields.Add(Bytes(SecondField, Message(Scalar(FirstField, signatureAlgorithm), Bytes(SecondField, signature))));
        signers.Add(Message(signerFields.ToArray()));
        var contentFields = new List<byte[]>();
        foreach (var item in digests)
        {
            contentFields.Add(Bytes(FirstField, item));
        }

        foreach (var item in signers)
        {
            contentFields.Add(Bytes(SecondField, item));
        }

        var metadata = Message(Scalar(FirstField, 1), Bytes(SecondField, Message(contentFields.ToArray())));
        var block = new byte[checked(metadata.Length + BlockOverhead)];
        BinaryPrimitives.WriteInt64LittleEndian(block, block.Length - BlockHeaderSize);
        metadata.CopyTo(block, BlockHeaderSize);
        BinaryPrimitives.WriteInt64LittleEndian(block.AsSpan(block.Length - BlockFooterSize), block.Length - BlockHeaderSize);
        Magic.CopyTo(block.AsSpan(block.Length - DirectoryOffset));
        var result = new byte[checked(layout.Start + block.Length + archive.Length - layout.Central)];
        archive.AsSpan(0, layout.Start).CopyTo(result);
        block.CopyTo(result, layout.Start);
        archive.AsSpan(layout.Central).CopyTo(result.AsSpan(layout.Start + block.Length));
        var eocd = layout.Start + block.Length + layout.End - layout.Central;
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(eocd + DirectoryOffset), checked((uint)(layout.Start + block.Length)));
        Check(result, ReadLayout(result), certificate.Certificate);
        await File.WriteAllBytesAsync(output, result).ConfigureAwait(false);
    }

    /// <summary>Verify for the JetBrains signature format.</summary>
    /// <param name="zip">The zip.</param>
    /// <param name="expected">The expected.</param>
    internal static void Verify(string zip, X509Certificate2 expected)
    {
        var archive = File.ReadAllBytes(zip);
        Check(archive, ReadLayout(archive), expected);
    }

    /// <summary>Check for the JetBrains signature format.</summary>
    /// <param name="archive">The archive.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="expected">The expected.</param>
    private static void Check(byte[] archive, Layout layout, X509Certificate2? expected)
    {
        var content = ReadContent(layout.Metadata);
        var digests = CheckDigests(archive, layout, content);

        var matched = expected is null;
        var signerCount = 0;
        foreach (var field in SelectFields(content, SecondField))
        {
            signerCount++;
            var fields = Parse(field.Data);
            var certificates = SelectFields(fields, 1);
            if (certificates.Count == 0)
            {
                throw new CryptographicException("JetBrains signer has no certificate.");
            }

            using var certificate = X509CertificateLoader.LoadCertificate(certificates[0].Data);
            var signatures = SelectFields(fields, SecondField);
            if (signatures.Count == 0)
            {
                throw new CryptographicException("JetBrains signer has no signature.");
            }

            foreach (var signature in signatures)
            {
                CheckSignature(certificate, signature.Data, digests);
            }

            matched |= expected is not null && certificate.RawData.AsSpan().SequenceEqual(expected.RawData);
        }

        if (signerCount != 0 && digests.Count != 0 && matched)
        {
            return;
        }

        throw new CryptographicException("Missing JetBrains signature or expected signing certificate.");
    }

    /// <summary>Checks every declared content digest.</summary>
    /// <param name="archive">The archive bytes.</param>
    /// <param name="layout">The ZIP sections.</param>
    /// <param name="content">The metadata fields.</param>
    /// <returns>The validated digest map.</returns>
    private static Dictionary<int, byte[]> CheckDigests(byte[] archive, Layout layout, List<Field> content)
    {
        var digests = new Dictionary<int, byte[]>();
        foreach (var field in SelectFields(content, 1))
        {
            var fields = Parse(field.Data);
            var id = Algorithm(fields);
            var digest = SingleData(fields, SecondField);
            if (!digests.TryAdd(id, digest) || !CryptographicOperations.FixedTimeEquals(digest, ComputeDigest(archive, layout, HashName(id))))
            {
                throw new CryptographicException("JetBrains archive digest mismatch or duplicate algorithm.");
            }
        }

        return digests;
    }

    /// <summary>CheckSignature for the JetBrains signature format.</summary>
    /// <param name="certificate">The certificate.</param>
    /// <param name="signature">The signature.</param>
    /// <param name="digests">The digests.</param>
    private static void CheckSignature(X509Certificate2 certificate, byte[] signature, Dictionary<int, byte[]> digests)
    {
        var parts = Parse(signature);
        var id = Algorithm(parts);
        var digestId = id switch { 0 or SignatureDsa => 0, SignatureRsa512 => 1, SignatureEcdsa => DigestSha384, _ => throw new CryptographicException("Unsupported JetBrains signature algorithm.") };
        if (!digests.TryGetValue(digestId, out var digest))
        {
            throw new CryptographicException("JetBrains signature has no matching digest.");
        }

        var hash = HashName(digestId);
        var bytes = SingleData(parts, SecondField);
        using var rsa = certificate.GetRSAPublicKey();
        using var ec = certificate.GetECDsaPublicKey();
        using var dsa = certificate.GetDSAPublicKey();
        var valid = id switch
        {
            0 or SignatureRsa512 => rsa?.VerifyData(digest, bytes, hash, RSASignaturePadding.Pkcs1) == true,
            SignatureEcdsa => ec?.VerifyData(digest, bytes, hash, DSASignatureFormat.Rfc3279DerSequence) == true,
            SignatureDsa => dsa?.VerifyData(digest, bytes, hash, DSASignatureFormat.Rfc3279DerSequence) == true,
            _ => false,
        };
        if (valid)
        {
            return;
        }

        throw new CryptographicException("Invalid JetBrains signature.");
    }

    /// <summary>ComputeDigest for the JetBrains signature format.</summary>
    /// <param name="archive">The archive.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="hash">The hash.</param>
    /// <returns>The operation result.</returns>
    private static byte[] ComputeDigest(byte[] archive, Layout layout, HashAlgorithmName hash)
    {
        var eocd = archive.AsSpan(layout.End).ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(eocd.AsSpan(DirectoryOffset), checked((uint)layout.Start));
        var sections = new ReadOnlyMemory<byte>[] { archive.AsMemory(0, layout.Start), archive.AsMemory(layout.Central, layout.End - layout.Central), eocd };
        long count = 0;
        foreach (var section in sections)
        {
            count += ((long)section.Length + ChunkSize - 1) / ChunkSize;
        }

        using var vector = new MemoryStream();
        Span<byte> prefix = stackalloc byte[ChunkPrefixSize];
        prefix[0] = ChunkMarker;
        BinaryPrimitives.WriteUInt32LittleEndian(prefix[1..], checked((uint)count));
        vector.Write(prefix);
        foreach (var section in sections)
        {
            for (var offset = 0; offset < section.Length; offset += ChunkSize)
            {
                var length = Math.Min(ChunkSize, section.Length - offset);
                BinaryPrimitives.WriteUInt32LittleEndian(prefix[1..], checked((uint)length));
                using var chunkHash = IncrementalHash.CreateHash(hash);
                chunkHash.AppendData(prefix);
                chunkHash.AppendData(section.Span.Slice(offset, length));
                vector.Write(chunkHash.GetHashAndReset());
            }
        }

        return vector.ToArray();
    }

    /// <summary>ReadLayout for the JetBrains signature format.</summary>
    /// <param name="archive">The archive.</param>
    /// <returns>The operation result.</returns>
    private static Layout ReadLayout(byte[] archive)
    {
        for (var end = archive.Length - EocdSize; end >= Math.Max(0, archive.Length - MaxEocdSize); end--)
        {
            var record = archive.AsSpan(end);
            if (BinaryPrimitives.ReadUInt32LittleEndian(record) != EocdMagic
                || BinaryPrimitives.ReadUInt16LittleEndian(record[CommentLengthOffset..]) != record.Length - EocdSize)
            {
                continue;
            }

            return ReadDirectory(archive, end);
        }

        throw new InvalidDataException("ZIP end of central directory not found.");
    }

    /// <summary>ReadDirectory for the JetBrains signature format.</summary>
    /// <param name="archive">The archive.</param>
    /// <param name="end">The end.</param>
    /// <returns>The operation result.</returns>
    private static Layout ReadDirectory(byte[] archive, int end)
    {
        var record = archive.AsSpan(end);
        var centralLong = BinaryPrimitives.ReadUInt32LittleEndian(record[DirectoryOffset..]);
        var size = BinaryPrimitives.ReadUInt32LittleEndian(record[DirectorySizeOffset..]);
        if (centralLong + (long)size != end
                || BinaryPrimitives.ReadUInt32LittleEndian(record[DiskOffset..]) != 0
                || BinaryPrimitives.ReadUInt16LittleEndian(record[BlockHeaderSize..]) != BinaryPrimitives.ReadUInt16LittleEndian(record[TotalEntriesOffset..])
                || centralLong > int.MaxValue)
        {
            throw new InvalidDataException("Unsupported ZIP64, multidisk or malformed ZIP directory.");
        }

        var layout = ReadBlock(archive, (int)centralLong, end);
        ValidateEntries(archive, BinaryPrimitives.ReadUInt16LittleEndian(record[TotalEntriesOffset..]));
        return layout;
    }

    /// <summary>Checks ZIP directory and local header structure without extracting files.</summary>
    /// <param name="archive">The archive bytes.</param>
    /// <param name="entryCount">The declared number of entries.</param>
    private static void ValidateEntries(byte[] archive, int entryCount)
    {
        using var source = new MemoryStream(archive, writable: false);
        using var zip = new ZipArchive(source, ZipArchiveMode.Read);
        if (zip.Entries.Count != entryCount)
        {
            throw new InvalidDataException("ZIP entry count disagrees with its directory.");
        }

        foreach (var entry in zip.Entries)
        {
            using var content = entry.Open();
            if (!content.CanRead)
            {
                throw new InvalidDataException("Unreadable ZIP entry.");
            }
        }
    }

    /// <summary>Reads and bounds checks an optional signature block.</summary>
    /// <param name="archive">The archive bytes.</param>
    /// <param name="central">The central directory offset.</param>
    /// <param name="end">The end record offset.</param>
    /// <returns>The validated section layout.</returns>
    private static Layout ReadBlock(byte[] archive, int central, int end)
    {
        var start = central;
        byte[] metadata = [];
        if (central >= BlockOverhead && archive.AsSpan(central - DirectoryOffset, DirectoryOffset).SequenceEqual(Magic))
        {
            var length = BinaryPrimitives.ReadInt64LittleEndian(archive.AsSpan(central - BlockFooterSize));
            if (length < BlockFooterSize || length > central - BlockHeaderSize || length > int.MaxValue - BlockHeaderSize)
            {
                throw new InvalidDataException("Malformed JetBrains signing block length.");
            }

            start = central - checked((int)length + BlockHeaderSize);
            if (BinaryPrimitives.ReadInt64LittleEndian(archive.AsSpan(start)) != length)
            {
                throw new InvalidDataException("JetBrains signing block lengths disagree.");
            }

            metadata = archive.AsSpan(start + BlockHeaderSize, checked((int)length - BlockFooterSize)).ToArray();
        }

        return new(start, central, end, metadata);
    }

    /// <summary>ReadContent for the JetBrains signature format.</summary>
    /// <param name="metadata">The metadata.</param>
    /// <returns>The operation result.</returns>
    private static List<Field> ReadContent(byte[] metadata)
    {
        var fields = Parse(metadata);
        var version = SingleField(fields, 1);
        if (version is null || version.Wire != 0 || version.Value != 1)
        {
            throw new CryptographicException("Missing or unsupported JetBrains signature scheme.");
        }

        return Parse(SingleData(fields, SecondField));
    }

    /// <summary>HashName for the JetBrains signature format.</summary>
    /// <param name="id">The id.</param>
    /// <returns>The operation result.</returns>
    private static HashAlgorithmName HashName(int id) => id switch
    {
        0 => HashAlgorithmName.SHA256,
        1 => HashAlgorithmName.SHA512,
        DigestSha384 => HashAlgorithmName.SHA384,
        _ => throw new CryptographicException("Unsupported JetBrains digest algorithm."),
    };

    /// <summary>HashData for the JetBrains signature format.</summary>
    /// <param name="data">The data.</param>
    /// <param name="hash">The hash.</param>
    /// <returns>The operation result.</returns>
    private static byte[] HashData(byte[] data, HashAlgorithmName hash)
    {
        using var digest = IncrementalHash.CreateHash(hash);
        digest.AppendData(data);
        return digest.GetHashAndReset();
    }

    /// <summary>Algorithm for the JetBrains signature format.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The operation result.</returns>
    private static int Algorithm(List<Field> fields)
    {
        var field = SingleField(fields, FirstField);
        if (field is null)
        {
            return 0;
        }

        return field.Wire == 0 ? checked((int)field.Value) : throw new InvalidDataException("Invalid protobuf algorithm field.");
    }

    /// <summary>SingleData for the JetBrains signature format.</summary>
    /// <param name="fields">The fields.</param>
    /// <param name="number">The number.</param>
    /// <returns>The operation result.</returns>
    private static byte[] SingleData(List<Field> fields, int number)
    {
        var field = SingleField(fields, number);
        return field?.Wire == BytesWireType ? field.Data : throw new InvalidDataException("Missing protobuf bytes field.");
    }

    /// <summary>SingleField for the JetBrains signature format.</summary>
    /// <param name="fields">The fields.</param>
    /// <param name="number">The number.</param>
    /// <returns>The operation result.</returns>
    private static Field? SingleField(List<Field> fields, int number)
    {
        Field? result = null;
        foreach (var field in fields)
        {
            if (field.Number != number)
            {
                continue;
            }

            if (result is not null)
            {
                throw new InvalidDataException("Duplicate protobuf field.");
            }

            result = field;
        }

        return result;
    }

    /// <summary>SelectFields for the JetBrains signature format.</summary>
    /// <param name="fields">The fields.</param>
    /// <param name="number">The number.</param>
    /// <returns>The operation result.</returns>
    private static List<Field> SelectFields(List<Field> fields, int number)
    {
        var result = new List<Field>();
        foreach (var field in fields)
        {
            if (field.Number == number)
            {
                result.Add(field);
            }
        }

        return result;
    }

    /// <summary>SelectData for the JetBrains signature format.</summary>
    /// <param name="fields">The fields.</param>
    /// <param name="number">The number.</param>
    /// <returns>The operation result.</returns>
    private static List<byte[]> SelectData(List<Field> fields, int number)
    {
        var result = new List<byte[]>();
        foreach (var field in SelectFields(fields, number))
        {
            result.Add(field.Data);
        }

        return result;
    }

    /// <summary>Parse for the JetBrains signature format.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The operation result.</returns>
    private static List<Field> Parse(byte[] bytes)
    {
        var fields = new List<Field>();
        var offset = 0;
        while (offset < bytes.Length)
        {
            var tag = ReadVarint(bytes, ref offset);
            var number = checked((int)(tag >> TagShift));
            var wire = (int)(tag & VarintBits);
            if (number == 0)
            {
                throw new InvalidDataException("Invalid protobuf field number.");
            }

            if (wire == 0)
            {
                fields.Add(new(number, wire, ReadVarint(bytes, ref offset), []));
            }
            else if (wire == BytesWireType)
            {
                var length = checked((int)ReadVarint(bytes, ref offset));
                if (length > bytes.Length - offset)
                {
                    throw new InvalidDataException("Truncated protobuf field.");
                }

                fields.Add(new(number, wire, 0, bytes.AsSpan(offset, length).ToArray()));
                offset += length;
            }
            else
            {
                throw new InvalidDataException("Unsupported protobuf wire type.");
            }
        }

        return fields;
    }

    /// <summary>ReadVarint for the JetBrains signature format.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The operation result.</returns>
    private static ulong ReadVarint(byte[] bytes, ref int offset)
    {
        ulong value = 0;
        for (var shift = 0; shift < VarintWidth && offset < bytes.Length; shift += VarintBits)
        {
            var next = bytes[offset];
            offset++;
            if (shift == LastVarintShift && next > 1)
            {
                break;
            }

            value |= (ulong)(next & VarintMask) << shift;
            if ((next & VarintContinuation) == 0)
            {
                return value;
            }
        }

        throw new InvalidDataException("Invalid protobuf varint.");
    }

    /// <summary>Scalar for the JetBrains signature format.</summary>
    /// <param name="number">The number.</param>
    /// <param name="value">The value.</param>
    /// <returns>The operation result.</returns>
    private static byte[] Scalar(int number, int value)
    {
        if (value == 0)
        {
            return [];
        }

        using var stream = new MemoryStream();
        WriteVarint(stream, checked((uint)(number << TagShift)));
        WriteVarint(stream, checked((uint)value));
        return stream.ToArray();
    }

    /// <summary>Bytes for the JetBrains signature format.</summary>
    /// <param name="number">The number.</param>
    /// <param name="data">The data.</param>
    /// <returns>The operation result.</returns>
    private static byte[] Bytes(int number, byte[] data)
    {
        using var stream = new MemoryStream();
        WriteVarint(stream, checked((uint)((number << TagShift) | BytesWireType)));
        WriteVarint(stream, checked((uint)data.Length));
        stream.Write(data);
        return stream.ToArray();
    }

    /// <summary>WriteVarint for the JetBrains signature format.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="value">The value.</param>
    private static void WriteVarint(Stream stream, uint value)
    {
        while (value >= VarintContinuation)
        {
            stream.WriteByte((byte)((value & VarintMask) | VarintContinuation));
            value >>= VarintBits;
        }

        stream.WriteByte((byte)value);
    }

    /// <summary>Message for the JetBrains signature format.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The operation result.</returns>
    private static byte[] Message(params byte[][] fields)
    {
        using var stream = new MemoryStream();
        foreach (var field in fields)
        {
            stream.Write(field);
        }

        return stream.ToArray();
    }

    /// <summary>Layout for the JetBrains signature format.</summary>
    /// <param name="Start">The start.</param>
    /// <param name="Central">The central.</param>
    /// <param name="End">The end.</param>
    /// <param name="Metadata">The metadata.</param>
    private sealed record Layout(int Start, int Central, int End, byte[] Metadata);

    /// <summary>Field for the JetBrains signature format.</summary>
    /// <param name="Number">The number.</param>
    /// <param name="Wire">The wire.</param>
    /// <param name="Value">The value.</param>
    /// <param name="Data">The data.</param>
    private sealed record Field(int Number, int Wire, ulong Value, byte[] Data);
}
