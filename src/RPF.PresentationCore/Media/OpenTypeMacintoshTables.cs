// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>
/// The upper halves (bytes 0x80 to 0xFF) of the Macintosh single-byte script encodings, generated from the Apple mapping tables of the Unicode
/// Consortium (https://www.unicode.org/Public/MAPPINGS/VENDORS/APPLE/). An entry holds the first character of the mapping of its byte that is not a private-use
/// character or direction mark (the private-use character itself when there is no other, as for the Apple logo), and U+FFFF where the byte is undefined.
/// </summary>
internal static class OpenTypeMacintoshTables
{
    /// <summary>The identifier of the Mac OS Roman table.</summary>
    internal const int Roman = 0;

    /// <summary>The identifier of the Mac OS Icelandic table.</summary>
    internal const int Icelandic = 1;

    /// <summary>The identifier of the Mac OS Turkish table.</summary>
    internal const int Turkish = 2;

    /// <summary>The identifier of the Mac OS Croatian table.</summary>
    internal const int Croatian = 3;

    /// <summary>The identifier of the Mac OS Romanian table.</summary>
    internal const int Romanian = 4;

    /// <summary>The identifier of the Mac OS Central European table.</summary>
    internal const int CentralEuropean = 5;

    /// <summary>The identifier of the Mac OS Cyrillic and Ukrainian table.</summary>
    internal const int Cyrillic = 6;

    /// <summary>The identifier of the Mac OS Greek table.</summary>
    internal const int Greek = 7;

    /// <summary>The identifier of the Mac OS Hebrew table.</summary>
    internal const int Hebrew = 8;

    /// <summary>The identifier of the Mac OS Arabic table.</summary>
    internal const int Arabic = 9;

    /// <summary>The identifier of the Mac OS Thai table.</summary>
    internal const int Thai = 10;

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string SharedRow01 = "\u00C4\u00C5\u00C7\u00C9\u00D1\u00D6\u00DC\u00E1\u00E0\u00E2\u00E4\u00E3\u00E5\u00E7\u00E9\u00E8";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string SharedRow02 = "\u00EA\u00EB\u00ED\u00EC\u00EE\u00EF\u00F1\u00F3\u00F2\u00F4\u00F6\u00F5\u00FA\u00F9\u00FB\u00FC";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string SharedRow03 = "\u2020\u00B0\u00A2\u00A3\u00A7\u2022\u00B6\u00DF\u00AE\u00A9\u2122\u00B4\u00A8\u2260\u00C6\u00D8";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string SharedRow04 = "\u221E\u00B1\u2264\u2265\u00A5\u00B5\u2202\u2211\u220F\u03C0\u222B\u00AA\u00BA\u03A9\u00E6\u00F8";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string SharedRow05 = "\u00BF\u00A1\u00AC\u221A\u0192\u2248\u2206\u00AB\u00BB\u2026\u00A0\u00C0\u00C3\u00D5\u0152\u0153";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string SharedRow06 = "\u2021\u00B7\u201A\u201E\u2030\u00C2\u00CA\u00C1\u00CB\u00C8\u00CD\u00CE\u00CF\u00CC\u00D3\u00D4";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string SharedRow07 = "\uF8FF\u00D2\u00DA\u00DB\u00D9\u0131\u02C6\u02DC\u00AF\u02D8\u02D9\u02DA\u00B8\u02DD\u02DB\u02C7";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string RomanRow6 = "\u2013\u2014\u201C\u201D\u2018\u2019\u00F7\u25CA\u00FF\u0178\u2044\u20AC\u2039\u203A\uFB01\uFB02";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string IcelandicRow3 = "\u00DD\u00B0\u00A2\u00A3\u00A7\u2022\u00B6\u00DF\u00AE\u00A9\u2122\u00B4\u00A8\u2260\u00C6\u00D8";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string IcelandicRow6 = "\u2013\u2014\u201C\u201D\u2018\u2019\u00F7\u25CA\u00FF\u0178\u2044\u20AC\u00D0\u00F0\u00DE\u00FE";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string IcelandicRow7 = "\u00FD\u00B7\u201A\u201E\u2030\u00C2\u00CA\u00C1\u00CB\u00C8\u00CD\u00CE\u00CF\u00CC\u00D3\u00D4";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string TurkishRow6 = "\u2013\u2014\u201C\u201D\u2018\u2019\u00F7\u25CA\u00FF\u0178\u011E\u011F\u0130\u0131\u015E\u015F";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string TurkishRow8 = "\uF8FF\u00D2\u00DA\u00DB\u00D9\uF8A0\u02C6\u02DC\u00AF\u02D8\u02D9\u02DA\u00B8\u02DD\u02DB\u02C7";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string CroatianRow3 = "\u2020\u00B0\u00A2\u00A3\u00A7\u2022\u00B6\u00DF\u00AE\u0160\u2122\u00B4\u00A8\u2260\u017D\u00D8";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string CroatianRow4 = "\u221E\u00B1\u2264\u2265\u2206\u00B5\u2202\u2211\u220F\u0161\u222B\u00AA\u00BA\u03A9\u017E\u00F8";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string CroatianRow5 = "\u00BF\u00A1\u00AC\u221A\u0192\u2248\u0106\u00AB\u010C\u2026\u00A0\u00C0\u00C3\u00D5\u0152\u0153";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string CroatianRow6 = "\u0110\u2014\u201C\u201D\u2018\u2019\u00F7\u25CA\uF8FF\u00A9\u2044\u20AC\u2039\u203A\u00C6\u00BB";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string CroatianRow7 = "\u2013\u00B7\u201A\u201E\u2030\u00C2\u0107\u00C1\u010D\u00C8\u00CD\u00CE\u00CF\u00CC\u00D3\u00D4";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string CroatianRow8 = "\u0111\u00D2\u00DA\u00DB\u00D9\u0131\u02C6\u02DC\u00AF\u03C0\u00CB\u02DA\u00B8\u00CA\u00E6\u02C7";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string RomanianRow3 = "\u2020\u00B0\u00A2\u00A3\u00A7\u2022\u00B6\u00DF\u00AE\u00A9\u2122\u00B4\u00A8\u2260\u0102\u0218";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string RomanianRow4 = "\u221E\u00B1\u2264\u2265\u00A5\u00B5\u2202\u2211\u220F\u03C0\u222B\u00AA\u00BA\u03A9\u0103\u0219";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string RomanianRow6 = "\u2013\u2014\u201C\u201D\u2018\u2019\u00F7\u25CA\u00FF\u0178\u2044\u20AC\u2039\u203A\u021A\u021B";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string HebrewRow1 = "\u00C4\u05F2\u00C7\u00C9\u00D1\u00D6\u00DC\u00E1\u00E0\u00E2\u00E4\u00E3\u00E5\u00E7\u00E9\u00E8";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string HebrewRow3 = "\u0020\u0021\u0022\u0023\u0024\u0025\u20AA\u0027\u0029\u0028\u002A\u002B\u002C\u002D\u002E\u002F";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string HebrewRow4 = "\u0030\u0031\u0032\u0033\u0034\u0035\u0036\u0037\u0038\u0039\u003A\u003B\u003C\u003D\u003E\u003F";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string HebrewRow5 = "\u05DC\u201E\uF89B\uF89C\uF89D\uF89E\u05BC\uFB4B\uFB35\u2026\u00A0\u05B8\u05B7\u05B5\u05B6\u05B4";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string HebrewRow6 = "\u2013\u2014\u201C\u201D\u2018\u2019\uFB2A\uFB2B\u05BF\u05B0\u05B2\u05B1\u05BB\u05B9\u05B8\u05B3";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string HebrewRow7 = "\u05D0\u05D1\u05D2\u05D3\u05D4\u05D5\u05D6\u05D7\u05D8\u05D9\u05DA\u05DB\u05DC\u05DD\u05DE\u05DF";

    /// <summary>A row of 16 characters that several tables share.</summary>
    private const string HebrewRow8 = "\u05E0\u05E1\u05E2\u05E3\u05E4\u05E5\u05E6\u05E7\u05E8\u05E9\u05EA\u007D\u005D\u007B\u005B\u007C";

    /// <summary>The upper half of Mac OS Roman, assembled from its rows.</summary>
    private const string RomanText = $"{SharedRow01}{SharedRow02}{SharedRow03}{SharedRow04}{SharedRow05}{RomanRow6}{SharedRow06}{SharedRow07}";

    /// <summary>The upper half of Mac OS Icelandic, assembled from its rows.</summary>
    private const string IcelandicText = $"{SharedRow01}{SharedRow02}{IcelandicRow3}{SharedRow04}{SharedRow05}{IcelandicRow6}{IcelandicRow7}{SharedRow07}";

    /// <summary>The upper half of Mac OS Turkish, assembled from its rows.</summary>
    private const string TurkishText = $"{SharedRow01}{SharedRow02}{SharedRow03}{SharedRow04}{SharedRow05}{TurkishRow6}{SharedRow06}{TurkishRow8}";

    /// <summary>The upper half of Mac OS Croatian, assembled from its rows.</summary>
    private const string CroatianText = $"{SharedRow01}{SharedRow02}{CroatianRow3}{CroatianRow4}{CroatianRow5}{CroatianRow6}{CroatianRow7}{CroatianRow8}";

    /// <summary>The upper half of Mac OS Romanian, assembled from its rows.</summary>
    private const string RomanianText = $"{SharedRow01}{SharedRow02}{RomanianRow3}{RomanianRow4}{SharedRow05}{RomanianRow6}{SharedRow06}{SharedRow07}";

    /// <summary>The upper half of Mac OS Hebrew, assembled from its rows.</summary>
    private const string HebrewText = $"{HebrewRow1}{SharedRow02}{HebrewRow3}{HebrewRow4}{HebrewRow5}{HebrewRow6}{HebrewRow7}{HebrewRow8}";

    /// <summary>Gets the upper half of Mac OS Roman, from ROMAN.TXT.</summary>
    private static ReadOnlySpan<char> RomanMap =>
        RomanText;

    /// <summary>Gets the upper half of Mac OS Icelandic, from ICELAND.TXT.</summary>
    private static ReadOnlySpan<char> IcelandicMap =>
        IcelandicText;

    /// <summary>Gets the upper half of Mac OS Turkish, from TURKISH.TXT.</summary>
    private static ReadOnlySpan<char> TurkishMap =>
        TurkishText;

    /// <summary>Gets the upper half of Mac OS Croatian, from CROATIAN.TXT.</summary>
    private static ReadOnlySpan<char> CroatianMap =>
        CroatianText;

    /// <summary>Gets the upper half of Mac OS Romanian, from ROMANIAN.TXT.</summary>
    private static ReadOnlySpan<char> RomanianMap =>
        RomanianText;

    /// <summary>Gets the upper half of Mac OS Central European, from CENTEURO.TXT.</summary>
    private static ReadOnlySpan<char> CentralEuropeanMap =>
        "\u00C4\u0100\u0101\u00C9\u0104\u00D6\u00DC\u00E1\u0105\u010C\u00E4\u010D\u0106\u0107\u00E9\u0179" +
        "\u017A\u010E\u00ED\u010F\u0112\u0113\u0116\u00F3\u0117\u00F4\u00F6\u00F5\u00FA\u011A\u011B\u00FC" +
        "\u2020\u00B0\u0118\u00A3\u00A7\u2022\u00B6\u00DF\u00AE\u00A9\u2122\u0119\u00A8\u2260\u0123\u012E" +
        "\u012F\u012A\u2264\u2265\u012B\u0136\u2202\u2211\u0142\u013B\u013C\u013D\u013E\u0139\u013A\u0145" +
        "\u0146\u0143\u00AC\u221A\u0144\u0147\u2206\u00AB\u00BB\u2026\u00A0\u0148\u0150\u00D5\u0151\u014C" +
        "\u2013\u2014\u201C\u201D\u2018\u2019\u00F7\u25CA\u014D\u0154\u0155\u0158\u2039\u203A\u0159\u0156" +
        "\u0157\u0160\u201A\u201E\u0161\u015A\u015B\u00C1\u0164\u0165\u00CD\u017D\u017E\u016A\u00D3\u00D4" +
        "\u016B\u016E\u00DA\u016F\u0170\u0171\u0172\u0173\u00DD\u00FD\u0137\u017B\u0141\u017C\u0122\u02C7";

    /// <summary>Gets the upper half of Mac OS Cyrillic and Ukrainian, from CYRILLIC.TXT.</summary>
    private static ReadOnlySpan<char> CyrillicMap =>
        "\u0410\u0411\u0412\u0413\u0414\u0415\u0416\u0417\u0418\u0419\u041A\u041B\u041C\u041D\u041E\u041F" +
        "\u0420\u0421\u0422\u0423\u0424\u0425\u0426\u0427\u0428\u0429\u042A\u042B\u042C\u042D\u042E\u042F" +
        "\u2020\u00B0\u0490\u00A3\u00A7\u2022\u00B6\u0406\u00AE\u00A9\u2122\u0402\u0452\u2260\u0403\u0453" +
        "\u221E\u00B1\u2264\u2265\u0456\u00B5\u0491\u0408\u0404\u0454\u0407\u0457\u0409\u0459\u040A\u045A" +
        "\u0458\u0405\u00AC\u221A\u0192\u2248\u2206\u00AB\u00BB\u2026\u00A0\u040B\u045B\u040C\u045C\u0455" +
        "\u2013\u2014\u201C\u201D\u2018\u2019\u00F7\u201E\u040E\u045E\u040F\u045F\u2116\u0401\u0451\u044F" +
        "\u0430\u0431\u0432\u0433\u0434\u0435\u0436\u0437\u0438\u0439\u043A\u043B\u043C\u043D\u043E\u043F" +
        "\u0440\u0441\u0442\u0443\u0444\u0445\u0446\u0447\u0448\u0449\u044A\u044B\u044C\u044D\u044E\u20AC";

    /// <summary>Gets the upper half of Mac OS Greek, from GREEK.TXT.</summary>
    private static ReadOnlySpan<char> GreekMap =>
        "\u00C4\u00B9\u00B2\u00C9\u00B3\u00D6\u00DC\u0385\u00E0\u00E2\u00E4\u0384\u00A8\u00E7\u00E9\u00E8" +
        "\u00EA\u00EB\u00A3\u2122\u00EE\u00EF\u2022\u00BD\u2030\u00F4\u00F6\u00A6\u20AC\u00F9\u00FB\u00FC" +
        "\u2020\u0393\u0394\u0398\u039B\u039E\u03A0\u00DF\u00AE\u00A9\u03A3\u03AA\u00A7\u2260\u00B0\u00B7" +
        "\u0391\u00B1\u2264\u2265\u00A5\u0392\u0395\u0396\u0397\u0399\u039A\u039C\u03A6\u03AB\u03A8\u03A9" +
        "\u03AC\u039D\u00AC\u039F\u03A1\u2248\u03A4\u00AB\u00BB\u2026\u00A0\u03A5\u03A7\u0386\u0388\u0153" +
        "\u2013\u2015\u201C\u201D\u2018\u2019\u00F7\u0389\u038A\u038C\u038E\u03AD\u03AE\u03AF\u03CC\u038F" +
        "\u03CD\u03B1\u03B2\u03C8\u03B4\u03B5\u03C6\u03B3\u03B7\u03B9\u03BE\u03BA\u03BB\u03BC\u03BD\u03BF" +
        "\u03C0\u03CE\u03C1\u03C3\u03C4\u03B8\u03C9\u03C2\u03C7\u03C5\u03B6\u03CA\u03CB\u0390\u03B0\u00AD";

    /// <summary>Gets the upper half of Mac OS Hebrew, from HEBREW.TXT.</summary>
    private static ReadOnlySpan<char> HebrewMap =>
        HebrewText;

    /// <summary>Gets the upper half of Mac OS Arabic, from ARABIC.TXT.</summary>
    private static ReadOnlySpan<char> ArabicMap =>
        "\u00C4\u00A0\u00C7\u00C9\u00D1\u00D6\u00DC\u00E1\u00E0\u00E2\u00E4\u06BA\u00AB\u00E7\u00E9\u00E8" +
        "\u00EA\u00EB\u00ED\u2026\u00EE\u00EF\u00F1\u00F3\u00BB\u00F4\u00F6\u00F7\u00FA\u00F9\u00FB\u00FC" +
        "\u0020\u0021\u0022\u0023\u0024\u066A\u0026\u0027\u0028\u0029\u002A\u002B\u060C\u002D\u002E\u002F" +
        "\u0660\u0661\u0662\u0663\u0664\u0665\u0666\u0667\u0668\u0669\u003A\u061B\u003C\u003D\u003E\u061F" +
        "\u274A\u0621\u0622\u0623\u0624\u0625\u0626\u0627\u0628\u0629\u062A\u062B\u062C\u062D\u062E\u062F" +
        "\u0630\u0631\u0632\u0633\u0634\u0635\u0636\u0637\u0638\u0639\u063A\u005B\u005C\u005D\u005E\u005F" +
        "\u0640\u0641\u0642\u0643\u0644\u0645\u0646\u0647\u0648\u0649\u064A\u064B\u064C\u064D\u064E\u064F" +
        "\u0650\u0651\u0652\u067E\u0679\u0686\u06D5\u06A4\u06AF\u0688\u0691\u007B\u007C\u007D\u0698\u06D2";

    /// <summary>Gets the upper half of Mac OS Thai, from THAI.TXT.</summary>
    private static ReadOnlySpan<char> ThaiMap =>
        "\u00AB\u00BB\u2026\u0E48\u0E49\u0E4A\u0E4B\u0E4C\u0E48\u0E49\u0E4A\u0E4B\u0E4C\u201C\u201D\u0E4D" +
        "\uFFFF\u2022\u0E31\u0E47\u0E34\u0E35\u0E36\u0E37\u0E48\u0E49\u0E4A\u0E4B\u0E4C\u2018\u2019\uFFFF" +
        "\u00A0\u0E01\u0E02\u0E03\u0E04\u0E05\u0E06\u0E07\u0E08\u0E09\u0E0A\u0E0B\u0E0C\u0E0D\u0E0E\u0E0F" +
        "\u0E10\u0E11\u0E12\u0E13\u0E14\u0E15\u0E16\u0E17\u0E18\u0E19\u0E1A\u0E1B\u0E1C\u0E1D\u0E1E\u0E1F" +
        "\u0E20\u0E21\u0E22\u0E23\u0E24\u0E25\u0E26\u0E27\u0E28\u0E29\u0E2A\u0E2B\u0E2C\u0E2D\u0E2E\u0E2F" +
        "\u0E30\u0E31\u0E32\u0E33\u0E34\u0E35\u0E36\u0E37\u0E38\u0E39\u0E3A\u2060\u200B\u2013\u2014\u0E3F" +
        "\u0E40\u0E41\u0E42\u0E43\u0E44\u0E45\u0E46\u0E47\u0E48\u0E49\u0E4A\u0E4B\u0E4C\u0E4D\u2122\u0E4F" +
        "\u0E50\u0E51\u0E52\u0E53\u0E54\u0E55\u0E56\u0E57\u0E58\u0E59\u00AE\u00A9\uFFFF\uFFFF\uFFFF\uFFFF";

    /// <summary>Gets the upper half of an encoding.</summary>
    /// <param name="table">The table identifier.</param>
    /// <returns>The 128 characters of the bytes 0x80 to 0xFF, or an empty span for an unknown identifier.</returns>
    internal static ReadOnlySpan<char> Get(int table) => table <= Cyrillic ? GetLatin(table) : GetOther(table);

    /// <summary>Gets the upper half of a Latin or Cyrillic encoding.</summary>
    /// <param name="table">The table identifier.</param>
    /// <returns>The characters, or an empty span.</returns>
    private static ReadOnlySpan<char> GetLatin(int table) => table switch
    {
        Roman => RomanMap,
        Icelandic => IcelandicMap,
        Turkish => TurkishMap,
        Croatian => CroatianMap,
        Romanian => RomanianMap,
        CentralEuropean => CentralEuropeanMap,
        Cyrillic => CyrillicMap,
        _ => default,
    };

    /// <summary>Gets the upper half of a Greek, Hebrew, Arabic or Thai encoding.</summary>
    /// <param name="table">The table identifier.</param>
    /// <returns>The characters, or an empty span.</returns>
    private static ReadOnlySpan<char> GetOther(int table) => table switch
    {
        Greek => GreekMap,
        Hebrew => HebrewMap,
        Arabic => ArabicMap,
        Thai => ThaiMap,
        _ => default,
    };
}
