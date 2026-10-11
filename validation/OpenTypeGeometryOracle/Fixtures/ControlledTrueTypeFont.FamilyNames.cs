// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Text;

namespace RPF.FontOracle;

/// <summary>Builds independent family and face name records.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Creates a complete TrueType font with independently controlled family and face records.</summary>
    /// <param name="names">The name records in physical table order.</param>
    /// <returns>The checksum-adjusted standalone SFNT bytes.</returns>
    internal static byte[] CreateFamilyNames(params FamilyName[] names)
    {
        const uint headTag = 0x68656164;
        const uint nameTag = 0x6E616D65;
        const int adjustmentOffset = 8;
        const int identifierNameId = 3;
        const int fullNameId = 4;
        const int versionNameId = 5;
        const int postScriptNameId = 6;
        var identity = Guid.NewGuid().ToString("N");
        var tables = CopyFixtureTables(Create());
        tables[nameTag] = BuildFamilyNamesTable(
        [
            new(identifierNameId, $"RPF Controlled Outline 1.000 {identity}"),
            new(fullNameId, $"RPF Controlled Outline Regular {identity}"),
            new(versionNameId, "Version 1.000"),
            new(postScriptNameId, $"RpfControlledOutline{identity}"),
            .. names,
        ]);
        U32(tables[headTag], adjustmentOffset, 0);
        return Wrap(tables);
    }

    /// <summary>Builds a format zero naming table with its own string storage.</summary>
    /// <param name="names">The name records in physical table order.</param>
    /// <returns>The complete naming table.</returns>
    private static byte[] BuildFamilyNamesTable(FamilyName[] names)
    {
        const int countOffset = 2;
        const int storageOffset = 4;
        const int encodingOffset = 2;
        const int languageOffset = 4;
        const int idOffset = 6;
        const int lengthOffset = 8;
        const int stringOffset = 10;
        var storageStart = NameHeaderSize + (NameRecordSize * names.Length);
        var header = new byte[storageStart];
        U16(header, countOffset, names.Length);
        U16(header, storageOffset, storageStart);
        using var storage = new MemoryStream();
        for (var index = 0; index < names.Length; index++)
        {
            var name = names[index];
            var encoding = name.Platform == 1 ? Encoding.ASCII : Encoding.BigEndianUnicode;
            var bytes = encoding.GetBytes(name.Text);
            var record = NameHeaderSize + (NameRecordSize * index);
            U16(header, record, name.Platform);
            U16(header, record + encodingOffset, name.Encoding);
            U16(header, record + languageOffset, name.Language);
            U16(header, record + idOffset, name.Id);
            U16(header, record + lengthOffset, bytes.Length);
            U16(header, record + stringOffset, checked((int)storage.Length));
            storage.Write(bytes);
        }

        return [.. header, .. storage.ToArray()];
    }

    /// <summary>Identifies a localized OpenType name record.</summary>
    /// <param name="Id">The OpenType name identifier.</param>
    /// <param name="Text">The localized name.</param>
    /// <param name="Language">The platform-specific language identifier.</param>
    /// <param name="Platform">The OpenType platform identifier.</param>
    /// <param name="Encoding">The platform-specific encoding identifier.</param>
    internal readonly record struct FamilyName(int Id, string Text, int Language = 0x0409, int Platform = 3, int Encoding = 1);
}
