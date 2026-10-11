// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Maps the language IDs of Macintosh name records to the locale names of the Windows language IDs of the same languages.</summary>
internal static class OpenTypeMacintoshLanguages
{
    /// <summary>Gets the Windows language ID of each Macintosh language ID, or zero for a language without one, in the order of the OpenType specification.</summary>
    private static ReadOnlySpan<ushort> WindowsLanguageIds =>
    [
        0x0409, 0x040C, 0x0407, 0x0410, 0x0413, 0x041D, 0x040A, 0x0406,
        0x0816, 0x0414, 0x040D, 0x0411, 0x0401, 0x040B, 0x0408, 0x040F,
        0x043A, 0x041F, 0x041A, 0x0404, 0x0420, 0x0439, 0x041E, 0x0412,
        0x0427, 0x0415, 0x040E, 0x0425, 0x0426, 0x043B, 0x0438, 0x0429,
        0x0419, 0x0804, 0x0813, 0x083C, 0x041C, 0x0418, 0x0405, 0x041B,
        0x0424, 0x043D, 0x081A, 0x042F, 0x0402, 0x0422, 0x0423, 0x0443,
        0x043F, 0x082C, 0x0000, 0x042B, 0x0437, 0x0818, 0x0440, 0x0428,
        0x0442, 0x0450, 0x0450, 0x0463, 0x0000, 0x0860, 0x0459, 0x0451,
        0x0461, 0x044F, 0x044E, 0x0445, 0x044D, 0x0447, 0x0446, 0x0448,
        0x044C, 0x044B, 0x0449, 0x044A, 0x045B, 0x0455, 0x0453, 0x0454,
        0x042A, 0x0421, 0x0464, 0x043E,
    ];

    /// <summary>Gets the locale name of a Macintosh language ID.</summary>
    /// <param name="language">The language ID of the name record.</param>
    /// <returns>The locale name as a Windows record of the same language would be listed, or null for a language without a Windows ID.</returns>
    internal static string? GetLocale(ushort language) =>
        language < WindowsLanguageIds.Length && WindowsLanguageIds[language] != 0 ? OpenTypeWindowsLocaleNames.GetName(WindowsLanguageIds[language]) : null;
}
