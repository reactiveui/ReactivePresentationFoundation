// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Creates independent cmap records for fonts with both symbol and Unicode encodings.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Replaces the fixture cmap with ordered, independently mapped encoding records.</summary>
    /// <param name="records">The platform, encoding, format and sorted singleton mappings for each record.</param>
    /// <returns>The checksum-correct TrueType font.</returns>
    internal static byte[] CreateMixedCmap(params (int Platform, int Encoding, int Format, (int Code, int Glyph)[] Mappings)[] records)
    {
        const int constantFormat = 13;
        var subtables = new (int Platform, int Encoding, byte[] Bytes)[records.Length];
        for (var index = 0; index < records.Length; index++)
        {
            var (platform, encoding, format, mappings) = records[index];
            var subtable = format == constantFormat
                ? SymbolMappingFormatTwelve(mappings)
                : SymbolMappingSubtable(format, mappings);
            U16(subtable, 0, format);
            subtables[index] = (platform, encoding, subtable);
        }

        return WithSymbolCmap(Create(curve: new(Guid.NewGuid().ToString("N"), null, null)), subtables);
    }
}
