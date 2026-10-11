// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media;

/// <summary>Maps Windows language IDs to their additional DirectWrite locale names.</summary>
internal static class OpenTypeWindowsLocaleAliases
{
    /// <summary>The ordinal second lowercase locale name for each corresponding entry in <see cref="LocaleIds"/>.</summary>
    private static readonly string[] Names =
    [
        "ar-sa", "bg-bg", "ca-es", "zh-hans", "cs-cz", "da-dk", "de-de", "el-gr",
        "en-us", "es-es", "fi-fi", "fr-fr", "he-il", "hu-hu", "is-is", "it-it",
        "ja-jp", "ko-kr", "nl-nl", "no", "pl-pl", "pt-br", "rm-ch", "ro-ro",
        "ru-ru", "hr-hr", "sk-sk", "sq-al", "sv-se", "th-th", "tr-tr", "ur-pk",
        "id-id", "uk-ua", "be-by", "sl-si", "et-ee", "lv-lv", "lt-lt", "tg-cyrl-tj",
        "fa-ir", "vi-vn", "hy-am", "az-latn-az", "eu-es", "hsb-de", "mk-mk", "st-za",
        "ts-za", "tn-za", "ve-za", "xh-za", "zu-za", "af-za", "ka-ge", "fo-fo",
        "hi-in", "mt-mt", "se-no", "ga-ie", "yi-001", "ms-my", "kk-kz", "ky-kg",
        "sw-ke", "tk-tm", "uz-latn-uz", "tt-ru", "bn-bd", "pa-in", "gu-in", "or-in",
        "ta-in", "te-in", "kn-in", "ml-in", "as-in", "mr-in", "sa-in", "mn-mn",
        "bo-cn", "cy-gb", "km-kh", "lo-la", "my-mm", "gl-es", "kok-in", "mni-in",
        "sd-arab-pk", "syr-sy", "si-lk", "chr-cher-us", "iu-latn-ca", "am-et", "tzm-latn-dz", "ks-arab-in",
        "ne-np", "fy-nl", "ps-af", "fil-ph", "dv-mv", "bin-ng", "ff-latn-sn", "ha-latn-ng",
        "ibb-ng", "yo-ng", "quz-bo", "nso-za", "ba-ru", "lb-lu", "kl-gl", "ig-ng",
        "kr-latn-ng", "om-et", "ti-er", "gn-py", "haw-us", "la-va", "so-so", "ii-cn",
        "pap-029", "arn-cl", "moh-ca", "br-fr", "ug-cn", "mi-nz", "oc-fr", "co-fr",
        "gsw-ch", "sah-ru", "quc-latn-gt", "rw-rw", "wo-sn", "fa-ir", "gd-gb", "ku-arab-iq",
        "ks-arab-in", "bs-cyrl-ba", "bs-latn-ba", "sr-cyrl-rs", "sr-latn-rs", "smn-fi", "az-cyrl-az", "sms-fi",
        "zh-cn", "nn-no", "bs-latn-ba", "az-latn-az", "sma-se", "uz-cyrl-uz", "mn-mn", "iu-cans-ca",
        "tzm-tfng-ma", "zh-hk", "nb-no", "sr-latn-rs", "tg-cyrl-tj", "dsb-de", "smj-se", "uz-latn-uz",
        "pa-arab-pk", "mn-mong-cn", "sd-arab-pk", "chr-cher-us", "iu-latn-ca", "tzm-latn-dz", "ff-latn-sn", "ha-latn-ng",
        "quc-latn-gt", "ku-arab-iq",
    ];

    /// <summary>Gets the language IDs with an additional locale name in ascending order.</summary>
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
        0x0460, 0x641A, 0x681A, 0x6C1A, 0x701A, 0x703B, 0x742C, 0x743B,
        0x7804, 0x7814, 0x781A, 0x782C, 0x783B, 0x7843, 0x7850, 0x785D,
        0x785F, 0x7C04, 0x7C14, 0x7C1A, 0x7C28, 0x7C2E, 0x7C3B, 0x7C43,
        0x7C46, 0x7C50, 0x7C59, 0x7C5C, 0x7C5D, 0x7C5F, 0x7C67, 0x7C68,
        0x7C86, 0x7C92,
    ];

    /// <summary>Gets the additional locale name used when DirectWrite orders a Windows name record.</summary>
    /// <param name="lcid">The Windows language ID from the name record.</param>
    /// <returns>The additional locale name, or <see langword="null"/> when no alias is known.</returns>
    internal static string? GetAlias(ushort lcid)
    {
        var index = LocaleIds.BinarySearch(lcid);
        return index >= 0 ? Names[index] : null;
    }
}
