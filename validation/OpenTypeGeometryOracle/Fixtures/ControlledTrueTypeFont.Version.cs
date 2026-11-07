// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace RPF.FontOracle;

/// <summary>Builds independent font version records and head revisions.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Creates a font with a controlled head revision and replacement name ID 5 records.</summary>
    /// <param name="headRevision">The raw 16.16 font revision field.</param>
    /// <param name="versions">The name ID 5 records in physical table order.</param>
    /// <returns>The checksum-adjusted standalone SFNT bytes.</returns>
    internal static byte[] CreateVersion(uint headRevision, params VersionName[] versions) =>
        CreateVersion(headRevision, 0, versions);

    /// <summary>Creates a font with a controlled name table format, head revision and name ID 5 records.</summary>
    /// <param name="headRevision">The raw 16.16 font revision field.</param>
    /// <param name="nameFormat">The raw name table format field.</param>
    /// <param name="versions">The name ID 5 records in physical table order.</param>
    /// <returns>The checksum-adjusted standalone SFNT bytes.</returns>
    internal static byte[] CreateVersion(uint headRevision, int nameFormat, params VersionName[] versions)
    {
        const uint headTag = 0x68656164;
        const uint nameTag = 0x6E616D65;
        const int revisionOffset = 4;
        const int adjustmentOffset = 8;
        var tables = CopyFixtureTables(Create(curve: new(Guid.NewGuid().ToString("N"), null, null)));
        tables[nameTag] = ReplaceVersionNames(tables[nameTag], nameFormat, versions);
        U32(tables[headTag], revisionOffset, headRevision);
        U32(tables[headTag], adjustmentOffset, 0);
        return Wrap(tables);
    }

    /// <summary>Replaces the original version name while preserving the other fixture names.</summary>
    /// <param name="originalNames">The original fixture's name table.</param>
    /// <param name="nameFormat">The raw name table format field.</param>
    /// <param name="versions">The version records in physical table order.</param>
    /// <returns>The replacement name table.</returns>
    private static byte[] ReplaceVersionNames(byte[] originalNames, int nameFormat, VersionName[] versions)
    {
        const int countOffset = 2;
        const int storageOffset = 4;
        const int encodingOffset = 2;
        const int languageOffset = 4;
        const int idOffset = 6;
        const int lengthOffset = 8;
        const int stringOffset = 10;
        const int versionId = 5;
        var recordCount = BinaryPrimitives.ReadUInt16BigEndian(originalNames.AsSpan(countOffset));
        var originalStorage = BinaryPrimitives.ReadUInt16BigEndian(originalNames.AsSpan(storageOffset));
        var records = new List<(int Platform, int Encoding, int Language, int Id, byte[] Text, int? DeclaredLength, int? DeclaredOffset)>();
        for (var index = 0; index < recordCount; index++)
        {
            var record = originalNames.AsSpan(NameHeaderSize + (NameRecordSize * index), NameRecordSize);
            var id = BinaryPrimitives.ReadUInt16BigEndian(record[idOffset..]);
            if (id == versionId)
            {
                foreach (var version in versions)
                {
                    var encoding = version.Platform == 1 ? Encoding.ASCII : Encoding.BigEndianUnicode;
                    records.Add((version.Platform, version.Encoding, version.Language, versionId, encoding.GetBytes(version.Text), version.DeclaredLength, version.DeclaredOffset));
                }

                continue;
            }

            var length = BinaryPrimitives.ReadUInt16BigEndian(record[lengthOffset..]);
            var offset = BinaryPrimitives.ReadUInt16BigEndian(record[stringOffset..]);
            records.Add((
                BinaryPrimitives.ReadUInt16BigEndian(record),
                BinaryPrimitives.ReadUInt16BigEndian(record[encodingOffset..]),
                BinaryPrimitives.ReadUInt16BigEndian(record[languageOffset..]),
                id,
                originalNames.AsSpan(originalStorage + offset, length).ToArray(),
                null,
                null));
        }

        var storageStart = NameHeaderSize + (NameRecordSize * records.Count);
        var names = new byte[storageStart];
        using var storage = new MemoryStream();
        U16(names, 0, nameFormat);
        U16(names, countOffset, records.Count);
        U16(names, storageOffset, storageStart);
        var recordOffset = NameHeaderSize;
        foreach (var (platform, encoding, language, id, text, declaredLength, declaredOffset) in records)
        {
            U16(names, recordOffset, platform);
            U16(names, recordOffset + encodingOffset, encoding);
            U16(names, recordOffset + languageOffset, language);
            U16(names, recordOffset + idOffset, id);
            U16(names, recordOffset + lengthOffset, declaredLength ?? text.Length);
            U16(names, recordOffset + stringOffset, declaredOffset ?? checked((int)storage.Length));
            storage.Write(text);
            recordOffset += NameRecordSize;
        }

        return [.. names, .. storage.ToArray()];
    }

    /// <summary>Identifies a localized name ID 5 record.</summary>
    /// <param name="Text">The version string.</param>
    /// <param name="Platform">The OpenType platform identifier.</param>
    /// <param name="Encoding">The platform-specific encoding identifier.</param>
    /// <param name="Language">The platform-specific language identifier.</param>
    /// <param name="DeclaredLength">An optional override for the record's byte length.</param>
    /// <param name="DeclaredOffset">An optional override for the record's offset within string storage.</param>
    internal readonly record struct VersionName(
        string Text,
        int Platform = 3,
        int Encoding = 1,
        int Language = 0x0409,
        int? DeclaredLength = null,
        int? DeclaredOffset = null);
}
