// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.Ipp;

/// <summary>Maps the media size names of IPP (PWG 5101.1) to the media size names of the Print Schema.</summary>
internal static class PwgMedia
{
    /// <summary>The media sizes the print system knows, with their widths and heights in microns.</summary>
    private static readonly (string Pwg, PageMediaSizeName Name, int Width, int Height)[] Sizes =
    [
        ("iso_a4_210x297mm", PageMediaSizeName.ISOA4, 210_000, 297_000),
        ("na_letter_8.5x11in", PageMediaSizeName.NorthAmericaLetter, 215_900, 279_400),
        ("na_legal_8.5x14in", PageMediaSizeName.NorthAmericaLegal, 215_900, 355_600),
        ("iso_a3_297x420mm", PageMediaSizeName.ISOA3, 297_000, 420_000),
        ("iso_a5_148x210mm", PageMediaSizeName.ISOA5, 148_000, 210_000),
        ("iso_a6_105x148mm", PageMediaSizeName.ISOA6, 105_000, 148_000),
        ("iso_b4_250x353mm", PageMediaSizeName.ISOB4, 250_000, 353_000),
        ("iso_b5_176x250mm", PageMediaSizeName.ISOB5Envelope, 176_000, 250_000),
        ("jis_b4_257x364mm", PageMediaSizeName.JISB4, 257_000, 364_000),
        ("jis_b5_182x257mm", PageMediaSizeName.JISB5, 182_000, 257_000),
        ("na_executive_7.25x10.5in", PageMediaSizeName.NorthAmericaExecutive, 184_150, 266_700),
        ("na_ledger_11x17in", PageMediaSizeName.NorthAmericaTabloid, 279_400, 431_800),
        ("na_invoice_5.5x8.5in", PageMediaSizeName.NorthAmericaStatement, 139_700, 215_900),
        ("na_number-10_4.125x9.5in", PageMediaSizeName.NorthAmericaNumber10Envelope, 104_775, 241_300),
        ("na_monarch_3.875x7.5in", PageMediaSizeName.NorthAmericaMonarchEnvelope, 98_425, 190_500),
        ("iso_dl_110x220mm", PageMediaSizeName.ISODLEnvelope, 110_000, 220_000),
        ("iso_c5_162x229mm", PageMediaSizeName.ISOC5Envelope, 162_000, 229_000),
    ];

    /// <summary>Finds the media size an IPP name stands for.</summary>
    /// <param name="pwgName">The IPP name, such as iso_a4_210x297mm.</param>
    /// <param name="size">The Print Schema name and the size in microns.</param>
    /// <returns>True when the print system knows the name.</returns>
    internal static bool TryFind(string? pwgName, out (PageMediaSizeName Name, int Width, int Height) size)
    {
        foreach (var entry in Sizes)
        {
            if (string.Equals(entry.Pwg, pwgName, StringComparison.Ordinal))
            {
                size = (entry.Name, entry.Width, entry.Height);
                return true;
            }
        }

        size = default;
        return false;
    }

    /// <summary>Finds the IPP name of a media size.</summary>
    /// <param name="name">The Print Schema name.</param>
    /// <returns>The IPP name; null when the print system has none for the size.</returns>
    internal static string? ToPwg(PageMediaSizeName? name)
    {
        foreach (var entry in Sizes)
        {
            if (entry.Name == name)
            {
                return entry.Pwg;
            }
        }

        return null;
    }
}
