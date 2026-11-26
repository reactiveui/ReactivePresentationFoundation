// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Media;

/// <summary>Maps OpenType Windows language IDs to the locale names used for DirectWrite ordering.</summary>
internal static class OpenTypeWindowsLocaleNames
{
    /// <summary>The low ten bits that identify the primary Windows language.</summary>
    private const int PrimaryLanguageMask = 0x03FF;

    /// <summary>The neutral language ID, which stands for the user default.</summary>
    private const int NeutralLanguage = 0x0000;

    /// <summary>The user default language ID.</summary>
    private const int UserDefaultLanguage = 0x0400;

    /// <summary>The system default language ID.</summary>
    private const int SystemDefaultLanguage = 0x0800;

    /// <summary>The default language ID of a custom locale.</summary>
    private const int CustomDefaultLanguage = 0x0C00;

    /// <summary>The user interface default language ID of a custom locale.</summary>
    private const int CustomUiDefaultLanguage = 0x1400;

    /// <summary>The first transient language ID.</summary>
    private const int FirstTransientLanguage = 0x2000;

    /// <summary>The last transient language ID.</summary>
    private const int LastTransientLanguage = 0x4C00;

    /// <summary>The locale name of an undetermined language.</summary>
    private const string UndeterminedLocale = "und";

    /// <summary>The locale name of an invariant host locale.</summary>
    private const string InvariantHostLocale = "en-us";

    /// <summary>The ordinal first lowercase locale name for each corresponding entry in <see cref="LocaleIds"/>.</summary>
    private static readonly string[] Names =
    [
        "ar", "bg", "ca", "zh-cn", "cs", "da", "de", "el",
        "en", "es", "fi", "fr", "he", "hu", "is", "it",
        "ja", "ko", "nl", "nb-no", "pl", "pt", "rm", "ro",
        "ru", "hr", "sk", "sq", "sv", "th", "tr", "ur",
        "id", "uk", "be", "sl", "et", "lv", "lt", "tg",
        "fa", "vi", "hy", "az", "eu", "hsb", "mk", "st",
        "ts", "tn", "ve", "xh", "zu", "af", "ka", "fo",
        "hi", "mt", "se", "ga", "yi", "ms", "kk", "ky",
        "sw", "tk", "uz", "tt", "bn", "pa", "gu", "or",
        "ta", "te", "kn", "ml", "as", "mr", "sa", "mn",
        "bo", "cy", "km", "lo", "my", "gl", "kok", "mni",
        "sd", "syr", "si", "chr", "iu", "am", "tzm", "ks",
        "ne", "fy", "ps", "fil", "dv", "bin", "ff", "ha",
        "ibb", "yo", "quz", "nso", "ba", "lb", "kl", "ig",
        "kr", "om", "ti", "gn", "haw", "la", "so", "ii",
        "pap", "arn", "moh", "br", "ug", "mi", "oc", "co",
        "gsw", "sah", "quc", "rw", "wo", "fa", "gd", "ku",
        "ar-sa", "bg-bg", "ca-es", "zh-tw", "cs-cz", "da-dk", "de-de", "el-gr",
        "en-us", "es-es_tradnl", "fi-fi", "fr-fr", "he-il", "hu-hu", "is-is", "it-it",
        "ja-jp", "ko-kr", "nl-nl", "nb-no", "pl-pl", "pt-br", "rm-ch", "ro-ro",
        "ru-ru", "hr-hr", "sk-sk", "sq-al", "sv-se", "th-th", "tr-tr", "ur-pk",
        "id-id", "uk-ua", "be-by", "sl-si", "et-ee", "lv-lv", "lt-lt", "tg-cyrl-tj",
        "fa-ir", "vi-vn", "hy-am", "az-latn-az", "eu-es", "hsb-de", "mk-mk", "st-za",
        "ts-za", "tn-za", "ve-za", "xh-za", "zu-za", "af-za", "ka-ge", "fo-fo",
        "hi-in", "mt-mt", "se-no", "yi-001", "ms-my", "kk-kz", "ky-kg", "sw-ke",
        "tk-tm", "uz-latn-uz", "tt-ru", "bn-in", "pa-in", "gu-in", "or-in", "ta-in",
        "te-in", "kn-in", "ml-in", "as-in", "mr-in", "sa-in", "mn-mn", "bo-cn",
        "cy-gb", "km-kh", "lo-la", "my-mm", "gl-es", "kok-in", "mni-in", "sd-deva-in",
        "syr-sy", "si-lk", "chr-cher-us", "iu-cans-ca", "am-et", "tzm-arab-ma", "ks-arab", "ne-np",
        "fy-nl", "ps-af", "fil-ph", "dv-mv", "bin-ng", "ff-latn-ng", "ha-latn-ng", "ibb-ng",
        "yo-ng", "quz-bo", "nso-za", "ba-ru", "lb-lu", "kl-gl", "ig-ng", "kr-latn-ng",
        "om-et", "ti-et", "gn-py", "haw-us", "la-va", "so-so", "ii-cn", "pap-029",
        "arn-cl", "moh-ca", "br-fr", "ug-cn", "mi-nz", "oc-fr", "co-fr", "gsw-fr",
        "sah-ru", "quc-latn-gt", "rw-rw", "wo-sn", "fa-af", "gd-gb", "ku-arab-iq", "qps-ploc",
        "qps-ploca", "ar-iq", "ca-es-valencia", "zh-cn", "de-ch", "en-gb", "es-mx", "fr-be",
        "it-ch", "nl-be", "nn-no", "pt-pt", "ro-md", "ru-md", "sr-latn-cs", "sv-fi",
        "ur-in", "az-cyrl-az", "dsb-de", "tn-bw", "se-se", "ga-ie", "ms-bn", "uz-cyrl-uz",
        "bn-bd", "pa-arab-pk", "ta-lk", "mn-mong-cn", "sd-arab-pk", "iu-latn-ca", "tzm-latn-dz", "ks-deva-in",
        "ne-in", "ff-latn-sn", "quz-ec", "ti-er", "qps-latn-x-sh", "qps-plocm", "ar-eg", "zh-hk",
        "de-at", "en-au", "es-es", "fr-ca", "sr-cyrl-cs", "se-fi", "mn-mong-mn", "dz-bt",
        "quz-pe", "ar-ly", "zh-sg", "de-lu", "en-ca", "es-gt", "fr-ch", "hr-ba",
        "smj-no", "tzm-tfng-ma", "ar-dz", "zh-mo", "de-li", "en-nz", "es-cr", "fr-lu",
        "bs-latn-ba", "smj-se", "ar-ma", "en-ie", "es-pa", "fr-mc", "sr-latn-ba", "sma-no",
        "ar-tn", "en-za", "es-do", "fr-029", "sr-cyrl-ba", "sma-se", "ar-om", "en-jm",
        "es-ve", "fr-re", "bs-cyrl-ba", "sms-fi", "ar-ye", "en-029", "es-co", "fr-cd",
        "sr-latn-rs", "smn-fi", "ar-sy", "en-bz", "es-pe", "fr-sn", "sr-cyrl-rs", "ar-jo",
        "en-tt", "es-ar", "fr-cm", "sr-latn-me", "ar-lb", "en-zw", "es-ec", "fr-ci",
        "sr-cyrl-me", "ar-kw", "en-ph", "es-cl", "fr-ml", "ar-ae", "en-id", "es-uy",
        "fr-ma", "ar-bh", "en-hk", "es-py", "fr-ht", "ar-qa", "en-in", "es-bo",
        "en-my", "es-sv", "en-sg", "es-hn", "en-ae", "es-ni", "es-pr", "es-us",
        "es-419", "es-cu", "bs-cyrl", "bs-latn", "sr-cyrl", "sr-latn", "smn", "az-cyrl",
        "sms", "zh", "nn", "bs", "az-latn", "sma", "uz-cyrl", "mn-cyrl",
        "iu-cans", "tzm-tfng", "zh-hant", "nb", "sr", "tg-cyrl", "dsb", "smj",
        "uz-latn", "pa-arab", "mn-mong", "sd-arab", "chr-cher", "iu-latn", "tzm-latn", "ff-latn",
        "ha-latn", "quc-latn", "ku-arab",
    ];

    /// <summary>Gets the fixed locale IDs in ascending order.</summary>
    /// <remarks>Measured with OpenType version names through WPF 10.0.13 and DirectWrite on Windows build 26300.</remarks>
    private static ReadOnlySpan<ushort> LocaleIds =>
    [
        0x0001, 0x0002, 0x0003, 0x0004, 0x0005, 0x0006, 0x0007, 0x0008,
        0x0009, 0x000A, 0x000B, 0x000C, 0x000D, 0x000E, 0x000F, 0x0010,
        0x0011, 0x0012, 0x0013, 0x0014, 0x0015, 0x0016, 0x0017, 0x0018,
        0x0019, 0x001A, 0x001B, 0x001C, 0x001D, 0x001E, 0x001F, 0x0020,
        0x0021, 0x0022, 0x0023, 0x0024, 0x0025, 0x0026, 0x0027, 0x0028,
        0x0029, 0x002A, 0x002B, 0x002C, 0x002D, 0x002E, 0x002F, 0x0030,
        0x0031, 0x0032, 0x0033, 0x0034, 0x0035, 0x0036, 0x0037, 0x0038,
        0x0039, 0x003A, 0x003B, 0x003C, 0x003D, 0x003E, 0x003F, 0x0040,
        0x0041, 0x0042, 0x0043, 0x0044, 0x0045, 0x0046, 0x0047, 0x0048,
        0x0049, 0x004A, 0x004B, 0x004C, 0x004D, 0x004E, 0x004F, 0x0050,
        0x0051, 0x0052, 0x0053, 0x0054, 0x0055, 0x0056, 0x0057, 0x0058,
        0x0059, 0x005A, 0x005B, 0x005C, 0x005D, 0x005E, 0x005F, 0x0060,
        0x0061, 0x0062, 0x0063, 0x0064, 0x0065, 0x0066, 0x0067, 0x0068,
        0x0069, 0x006A, 0x006B, 0x006C, 0x006D, 0x006E, 0x006F, 0x0070,
        0x0071, 0x0072, 0x0073, 0x0074, 0x0075, 0x0076, 0x0077, 0x0078,
        0x0079, 0x007A, 0x007C, 0x007E, 0x0080, 0x0081, 0x0082, 0x0083,
        0x0084, 0x0085, 0x0086, 0x0087, 0x0088, 0x008C, 0x0091, 0x0092,
        0x0401, 0x0402, 0x0403, 0x0404, 0x0405, 0x0406, 0x0407, 0x0408,
        0x0409, 0x040A, 0x040B, 0x040C, 0x040D, 0x040E, 0x040F, 0x0410,
        0x0411, 0x0412, 0x0413, 0x0414, 0x0415, 0x0416, 0x0417, 0x0418,
        0x0419, 0x041A, 0x041B, 0x041C, 0x041D, 0x041E, 0x041F, 0x0420,
        0x0421, 0x0422, 0x0423, 0x0424, 0x0425, 0x0426, 0x0427, 0x0428,
        0x0429, 0x042A, 0x042B, 0x042C, 0x042D, 0x042E, 0x042F, 0x0430,
        0x0431, 0x0432, 0x0433, 0x0434, 0x0435, 0x0436, 0x0437, 0x0438,
        0x0439, 0x043A, 0x043B, 0x043D, 0x043E, 0x043F, 0x0440, 0x0441,
        0x0442, 0x0443, 0x0444, 0x0445, 0x0446, 0x0447, 0x0448, 0x0449,
        0x044A, 0x044B, 0x044C, 0x044D, 0x044E, 0x044F, 0x0450, 0x0451,
        0x0452, 0x0453, 0x0454, 0x0455, 0x0456, 0x0457, 0x0458, 0x0459,
        0x045A, 0x045B, 0x045C, 0x045D, 0x045E, 0x045F, 0x0460, 0x0461,
        0x0462, 0x0463, 0x0464, 0x0465, 0x0466, 0x0467, 0x0468, 0x0469,
        0x046A, 0x046B, 0x046C, 0x046D, 0x046E, 0x046F, 0x0470, 0x0471,
        0x0472, 0x0473, 0x0474, 0x0475, 0x0476, 0x0477, 0x0478, 0x0479,
        0x047A, 0x047C, 0x047E, 0x0480, 0x0481, 0x0482, 0x0483, 0x0484,
        0x0485, 0x0486, 0x0487, 0x0488, 0x048C, 0x0491, 0x0492, 0x0501,
        0x05FE, 0x0801, 0x0803, 0x0804, 0x0807, 0x0809, 0x080A, 0x080C,
        0x0810, 0x0813, 0x0814, 0x0816, 0x0818, 0x0819, 0x081A, 0x081D,
        0x0820, 0x082C, 0x082E, 0x0832, 0x083B, 0x083C, 0x083E, 0x0843,
        0x0845, 0x0846, 0x0849, 0x0850, 0x0859, 0x085D, 0x085F, 0x0860,
        0x0861, 0x0867, 0x086B, 0x0873, 0x0901, 0x09FF, 0x0C01, 0x0C04,
        0x0C07, 0x0C09, 0x0C0A, 0x0C0C, 0x0C1A, 0x0C3B, 0x0C50, 0x0C51,
        0x0C6B, 0x1001, 0x1004, 0x1007, 0x1009, 0x100A, 0x100C, 0x101A,
        0x103B, 0x105F, 0x1401, 0x1404, 0x1407, 0x1409, 0x140A, 0x140C,
        0x141A, 0x143B, 0x1801, 0x1809, 0x180A, 0x180C, 0x181A, 0x183B,
        0x1C01, 0x1C09, 0x1C0A, 0x1C0C, 0x1C1A, 0x1C3B, 0x2001, 0x2009,
        0x200A, 0x200C, 0x201A, 0x203B, 0x2401, 0x2409, 0x240A, 0x240C,
        0x241A, 0x243B, 0x2801, 0x2809, 0x280A, 0x280C, 0x281A, 0x2C01,
        0x2C09, 0x2C0A, 0x2C0C, 0x2C1A, 0x3001, 0x3009, 0x300A, 0x300C,
        0x301A, 0x3401, 0x3409, 0x340A, 0x340C, 0x3801, 0x3809, 0x380A,
        0x380C, 0x3C01, 0x3C09, 0x3C0A, 0x3C0C, 0x4001, 0x4009, 0x400A,
        0x4409, 0x440A, 0x4809, 0x480A, 0x4C09, 0x4C0A, 0x500A, 0x540A,
        0x580A, 0x5C0A, 0x641A, 0x681A, 0x6C1A, 0x701A, 0x703B, 0x742C,
        0x743B, 0x7804, 0x7814, 0x781A, 0x782C, 0x783B, 0x7843, 0x7850,
        0x785D, 0x785F, 0x7C04, 0x7C14, 0x7C1A, 0x7C28, 0x7C2E, 0x7C3B,
        0x7C43, 0x7C46, 0x7C50, 0x7C59, 0x7C5C, 0x7C5D, 0x7C5F, 0x7C67,
        0x7C68, 0x7C86, 0x7C92,
    ];

    /// <summary>Gets the first locale name used when DirectWrite orders a Windows name record.</summary>
    /// <param name="lcid">The Windows language ID from the name record.</param>
    /// <returns>The locale name, <c>und</c> for an unrecognized or custom ID, or the name of the host locale for a default ID.</returns>
    /// <remarks>
    /// The language IDs that stand for a host setting (user default, system default, custom default and UI default) resolve against the
    /// host locales of the process, as Windows resolves them; this rule is RPF's, because the result of DirectWrite for them cannot depend on the font.
    /// An invariant host locale resolves to en-us.
    /// </remarks>
    internal static string GetName(ushort lcid)
    {
        if ((lcid & PrimaryLanguageMask) == 0 && lcid is <= CustomUiDefaultLanguage or >= FirstTransientLanguage and <= LastTransientLanguage)
        {
            return GetHostName(lcid);
        }

        var index = LocaleIds.BinarySearch(lcid);
        return index >= 0 ? Names[index] : UndeterminedLocale;
    }

    /// <summary>Resolves a language ID that depends on the host settings.</summary>
    /// <param name="lcid">The default, custom or transient language ID.</param>
    /// <returns>The lowercase locale name.</returns>
    private static string GetHostName(ushort lcid)
    {
        var culture = lcid switch
        {
            SystemDefaultLanguage => CultureInfo.InstalledUICulture,
            CustomDefaultLanguage or CustomUiDefaultLanguage => CultureInfo.CurrentUICulture,
            UserDefaultLanguage or NeutralLanguage => CultureInfo.CurrentCulture,
            _ => null,
        };
        if (culture is null)
        {
            return UndeterminedLocale;
        }

        return culture.Name.Length == 0 ? InvariantHostLocale : culture.Name.ToLowerInvariant();
    }
}
