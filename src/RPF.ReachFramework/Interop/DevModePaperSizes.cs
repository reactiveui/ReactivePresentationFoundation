// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintConfig/PrintSchemaShim.cs.
using System.Collections.Frozen;

namespace System.Printing.Interop;

/// <summary>Maps the paper size codes of a DEVMODE to the media size names of a print ticket.</summary>
internal static class DevModePaperSizes
{
    /// <summary>The media size name of each paper size code that has one.</summary>
    private static readonly FrozenDictionary<short, PageMediaSizeName> Names = new Dictionary<short, PageMediaSizeName>
    {
        [1] = PageMediaSizeName.NorthAmericaLetter,
        [3] = PageMediaSizeName.NorthAmericaTabloid,
        [5] = PageMediaSizeName.NorthAmericaLegal,
        [6] = PageMediaSizeName.NorthAmericaStatement,
        [7] = PageMediaSizeName.NorthAmericaExecutive,
        [8] = PageMediaSizeName.ISOA3,
        [9] = PageMediaSizeName.ISOA4,
        [11] = PageMediaSizeName.ISOA5,
        [12] = PageMediaSizeName.JISB4,
        [13] = PageMediaSizeName.JISB5,
        [14] = PageMediaSizeName.OtherMetricFolio,
        [15] = PageMediaSizeName.NorthAmericaQuarto,
        [16] = PageMediaSizeName.NorthAmerica10x14,
        [17] = PageMediaSizeName.NorthAmerica11x17,
        [18] = PageMediaSizeName.NorthAmericaNote,
        [19] = PageMediaSizeName.NorthAmericaNumber9Envelope,
        [20] = PageMediaSizeName.NorthAmericaNumber10Envelope,
        [21] = PageMediaSizeName.NorthAmericaNumber11Envelope,
        [22] = PageMediaSizeName.NorthAmericaNumber12Envelope,
        [23] = PageMediaSizeName.NorthAmericaNumber14Envelope,
        [24] = PageMediaSizeName.NorthAmericaCSheet,
        [25] = PageMediaSizeName.NorthAmericaDSheet,
        [26] = PageMediaSizeName.NorthAmericaESheet,
        [27] = PageMediaSizeName.ISODLEnvelope,
        [28] = PageMediaSizeName.ISOC5Envelope,
        [29] = PageMediaSizeName.ISOC3Envelope,
        [30] = PageMediaSizeName.ISOC4Envelope,
        [31] = PageMediaSizeName.ISOC6Envelope,
        [32] = PageMediaSizeName.ISOC6C5Envelope,
        [33] = PageMediaSizeName.ISOB4Envelope,
        [34] = PageMediaSizeName.ISOB5Envelope,
        [36] = PageMediaSizeName.OtherMetricItalianEnvelope,
        [37] = PageMediaSizeName.NorthAmericaMonarchEnvelope,
        [38] = PageMediaSizeName.NorthAmericaPersonalEnvelope,
        [40] = PageMediaSizeName.NorthAmericaGermanStandardFanfold,
        [41] = PageMediaSizeName.NorthAmericaGermanLegalFanfold,
        [43] = PageMediaSizeName.JapanHagakiPostcard,
        [44] = PageMediaSizeName.NorthAmerica9x11,
        [45] = PageMediaSizeName.NorthAmerica10x11,
        [50] = PageMediaSizeName.NorthAmericaLetterExtra,
        [51] = PageMediaSizeName.NorthAmericaLegalExtra,
        [52] = PageMediaSizeName.NorthAmericaTabloidExtra,
        [53] = PageMediaSizeName.ISOA4Extra,
        [57] = PageMediaSizeName.NorthAmericaSuperA,
        [58] = PageMediaSizeName.NorthAmericaSuperB,
        [60] = PageMediaSizeName.OtherMetricA4Plus,
        [63] = PageMediaSizeName.ISOA3Extra,
        [64] = PageMediaSizeName.ISOA5Extra,
        [66] = PageMediaSizeName.ISOA2,
        [69] = PageMediaSizeName.JapanDoubleHagakiPostcard,
        [70] = PageMediaSizeName.ISOA6,
        [71] = PageMediaSizeName.JapanKaku2Envelope,
        [72] = PageMediaSizeName.JapanKaku3Envelope,
        [73] = PageMediaSizeName.JapanChou3Envelope,
        [74] = PageMediaSizeName.JapanChou4Envelope,
        [75] = PageMediaSizeName.NorthAmericaLetterRotated,
        [76] = PageMediaSizeName.ISOA3Rotated,
        [77] = PageMediaSizeName.ISOA4Rotated,
        [78] = PageMediaSizeName.ISOA5Rotated,
        [79] = PageMediaSizeName.JISB4Rotated,
        [80] = PageMediaSizeName.JISB5Rotated,
        [81] = PageMediaSizeName.JapanHagakiPostcardRotated,
        [82] = PageMediaSizeName.JapanDoubleHagakiPostcardRotated,
        [83] = PageMediaSizeName.ISOA6Rotated,
        [84] = PageMediaSizeName.JapanKaku2EnvelopeRotated,
        [85] = PageMediaSizeName.JapanKaku3EnvelopeRotated,
        [86] = PageMediaSizeName.JapanChou3EnvelopeRotated,
        [87] = PageMediaSizeName.JapanChou4EnvelopeRotated,
        [88] = PageMediaSizeName.JISB6,
        [89] = PageMediaSizeName.JISB6Rotated,
        [91] = PageMediaSizeName.JapanYou4Envelope,
        [92] = PageMediaSizeName.JapanYou4EnvelopeRotated,
        [93] = PageMediaSizeName.PRC16K,
        [94] = PageMediaSizeName.PRC32K,
        [95] = PageMediaSizeName.PRC32KBig,
        [96] = PageMediaSizeName.PRC1Envelope,
        [97] = PageMediaSizeName.PRC2Envelope,
        [98] = PageMediaSizeName.PRC3Envelope,
        [99] = PageMediaSizeName.PRC4Envelope,
        [100] = PageMediaSizeName.PRC5Envelope,
        [101] = PageMediaSizeName.PRC6Envelope,
        [102] = PageMediaSizeName.PRC7Envelope,
        [103] = PageMediaSizeName.PRC8Envelope,
        [104] = PageMediaSizeName.PRC9Envelope,
        [105] = PageMediaSizeName.PRC10Envelope,
        [106] = PageMediaSizeName.PRC16KRotated,
        [107] = PageMediaSizeName.PRC32KRotated,
        [109] = PageMediaSizeName.PRC1EnvelopeRotated,
        [110] = PageMediaSizeName.PRC2EnvelopeRotated,
        [111] = PageMediaSizeName.PRC3EnvelopeRotated,
        [112] = PageMediaSizeName.PRC4EnvelopeRotated,
        [113] = PageMediaSizeName.PRC5EnvelopeRotated,
        [114] = PageMediaSizeName.PRC6EnvelopeRotated,
        [115] = PageMediaSizeName.PRC7EnvelopeRotated,
        [116] = PageMediaSizeName.PRC8EnvelopeRotated,
        [117] = PageMediaSizeName.PRC9EnvelopeRotated,
        [118] = PageMediaSizeName.PRC10EnvelopeRotated,
    }.ToFrozenDictionary();

    /// <summary>The paper size code of each media size name that has one.</summary>
    private static readonly FrozenDictionary<PageMediaSizeName, short> Codes = Invert(Names);

    /// <summary>Gets the media size name of a paper size code.</summary>
    /// <param name="code">The paper size code.</param>
    /// <param name="name">Receives the media size name.</param>
    /// <returns>Whether the code has a media size name.</returns>
    internal static bool TryGetName(short code, out PageMediaSizeName name) => Names.TryGetValue(code, out name);

    /// <summary>Gets the paper size code of a media size name.</summary>
    /// <param name="name">The media size name.</param>
    /// <param name="code">Receives the paper size code.</param>
    /// <returns>Whether the name has a paper size code.</returns>
    internal static bool TryGetCode(PageMediaSizeName name, out short code) => Codes.TryGetValue(name, out code);

    /// <summary>Builds the reverse of the code table.</summary>
    /// <param name="names">The media size name of each code.</param>
    /// <returns>The code of each media size name.</returns>
    private static FrozenDictionary<PageMediaSizeName, short> Invert(FrozenDictionary<short, PageMediaSizeName> names)
    {
        var codes = new Dictionary<PageMediaSizeName, short>(names.Count);
        foreach (var (code, name) in names)
        {
            codes[name] = code;
        }

        return codes.ToFrozenDictionary();
    }
}
