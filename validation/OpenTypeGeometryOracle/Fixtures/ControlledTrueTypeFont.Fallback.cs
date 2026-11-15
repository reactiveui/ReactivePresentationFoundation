// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Creates small faces with controlled coverage for installed glyph fallback.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Creates a named regular or bold fixture covering the specified scalars.</summary>
    /// <param name="identity">The family suffix shared by variants.</param>
    /// <param name="bold">Whether the face reports bold weight.</param>
    /// <param name="mappings">The ordered Unicode and glyph pairs.</param>
    /// <returns>The standalone TrueType font.</returns>
    internal static byte[] CreateFallbackFace(string identity, bool bold, params (int Code, int Glyph)[] mappings)
    {
        const int windowsPlatform = 3;
        const int unicodeFullRepertoire = 10;
        var font = Create(curve: new(identity, null, null));
        if (bold)
        {
            var tables = CopyFixtureTables(font);
            const uint os2 = 0x4F532F32;
            const uint head = 0x68656164;
            const int boldWeight = 700;
            U16(tables[os2], 0x04, boldWeight);
            U16(tables[os2], 0x3E, 0x20);
            U16(tables[head], 0x2C, 1);
            U32(tables[head], 0x08, 0);
            font = Wrap(tables);
        }

        return WithSymbolCmap(font, [(windowsPlatform, unicodeFullRepertoire, SymbolMappingFormatTwelve(mappings))]);
    }
}
