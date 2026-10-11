// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace RPF.FontOracle;

/// <summary>Provides localized version-name records in controlled physical orders.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Gets version-name cases with distinguishable values for each candidate locale.</summary>
    /// <returns>The records and expected native WPF version for each physical order.</returns>
    internal static IEnumerable<(string Description, VersionName[] Records, double Expected)> VersionLocaleCases()
    {
        const int german = 0x0407;
        const int french = 0x040C;
        const int japanese = 0x0411;
        const int spanish = 0x0C0A;
        const int traditionalSpanish = 0x040A;
        const int simplifiedChinese = 0x0804;
        const int undetermined = 0xFFFF;
        const int invariant = 0x007F;
        const int neutralGerman = 0x0007;
        const int neutralEnglish = 0x0009;

        const double germanVersion = 2.5;
        const double englishVersion = 3.5;
        const double frenchVersion = 4.5;
        const double japaneseVersion = 5.5;
        const double spanishVersion = 6.5;
        const double undeterminedVersion = 9.5;
        const double macintoshVersion = 10.5;
        const double neutralGermanVersion = 11.5;
        const double neutralEnglishVersion = 12.5;
        const double fullEncodingGermanVersion = 14.5;

        var de = new VersionName(string.Create(CultureInfo.InvariantCulture, $"Version {germanVersion}"), Language: german);
        var en = new VersionName(string.Create(CultureInfo.InvariantCulture, $"Version {englishVersion}"));
        var fr = new VersionName(string.Create(CultureInfo.InvariantCulture, $"Version {frenchVersion}"), Language: french);
        var ja = new VersionName(string.Create(CultureInfo.InvariantCulture, $"Version {japaneseVersion}"), Language: japanese);
        var es = new VersionName(string.Create(CultureInfo.InvariantCulture, $"Version {spanishVersion}"), Language: spanish);
        var traditionalSpanishName = new VersionName("Version 7.5", Language: traditionalSpanish);
        var zh = new VersionName("Version 8.5", Language: simplifiedChinese);
        var und = new VersionName(string.Create(CultureInfo.InvariantCulture, $"Version {undeterminedVersion}"), Language: undetermined);
        var mac = new VersionName(string.Create(CultureInfo.InvariantCulture, $"Version {macintoshVersion}"), Platform: 1, Encoding: 0, Language: 0);
        var neutralDe = new VersionName(string.Create(CultureInfo.InvariantCulture, $"Version {neutralGermanVersion}"), Language: neutralGerman);
        var neutralEn = new VersionName(string.Create(CultureInfo.InvariantCulture, $"Version {neutralEnglishVersion}"), Language: neutralEnglish);
        var ignored = new VersionName("Version 13.5", Language: invariant);
        var fullEncodingDe = new VersionName(string.Create(CultureInfo.InvariantCulture, $"Version {fullEncodingGermanVersion}"), Encoding: 10, Language: german);
        var emptyDe = new VersionName("Version 15.5", Language: german, DeclaredLength: 0);

        yield return ("German sorts before English, French, Japanese and undetermined", [und, ja, fr, en, de], germanVersion);
        yield return ("German remains first with reversed records", [de, en, fr, ja, und], germanVersion);
        yield return ("French sorts before Japanese and undetermined", [und, ja, fr], frenchVersion);
        yield return ("Japanese sorts before undetermined", [und, ja], japaneseVersion);
        yield return ("English sorts before French", [fr, en], englishVersion);
        yield return ("Modern Spanish sorts before traditional Spanish", [traditionalSpanishName, es], spanishVersion);
        yield return ("Modern Spanish remains first with reversed records", [es, traditionalSpanishName], spanishVersion);
        yield return ("BMP encoding wins a duplicate German locale when physically first", [de, fullEncodingDe], germanVersion);
        yield return ("Full encoding wins a duplicate German locale when physically first", [fullEncodingDe, de], fullEncodingGermanVersion);
        yield return ("Windows English replaces Macintosh English", [mac, en, fr], englishVersion);
        yield return ("Windows English retains priority with reversed records", [fr, en, mac], englishVersion);
        yield return ("Macintosh English sorts before French", [fr, mac], macintoshVersion);
        yield return ("German sorts before Macintosh English", [mac, de], germanVersion);
        yield return ("Neutral German is a distinct locale that sorts before regional German", [de, neutralDe], neutralGermanVersion);
        yield return ("Neutral English is a distinct locale that sorts before regional English", [en, neutralEn], neutralEnglishVersion);
        yield return ("Undetermined sorts before Simplified Chinese", [zh, und], undeterminedVersion);
        yield return ("Undetermined remains first with reversed records", [und, zh], undeterminedVersion);
        yield return ("An invariant language record is ignored before a valid locale", [ignored, fr], frenchVersion);
        yield return ("An invariant language record alone yields no version", [ignored], 0D);
        yield return ("An empty earliest locale yields zero", [fr, emptyDe], 0D);
        yield return ("An empty earliest locale still wins with reversed records", [emptyDe, fr], 0D);
    }
}
