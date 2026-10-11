// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from pinned dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.ComponentModel;
using System.Globalization;
using System.Xml;
using PageMediaSizeNameValue = System.Printing.PageMediaSizeName;

namespace System.Printing;

/// <summary>Implements portable PrintTicket media size settings.</summary>
public sealed partial class PrintTicket
{
    /// <summary>The media width scored property keyword.</summary>
    private const string MediaWidthProperty = "MediaSizeWidth";

    /// <summary>The media height scored property keyword.</summary>
    private const string MediaHeightProperty = "MediaSizeHeight";

    /// <summary>The custom media width parameter keyword.</summary>
    private const string MediaWidthParameter = "PageMediaSizeMediaSizeWidth";

    /// <summary>The custom media height parameter keyword.</summary>
    private const string MediaHeightParameter = "PageMediaSizeMediaSizeHeight";

    /// <summary>The custom media option keyword.</summary>
    private const string CustomMediaOption = "CustomMediaSize";

    /// <summary>The number of microns per inch.</summary>
    private const double MicronsPerInch = 25_400;

    /// <summary>The number of device-independent pixels per inch.</summary>
    private const double PixelsPerInch = 96;

    /// <summary>The half-unit offset used by WPF's micron conversion.</summary>
    private const double RoundingOffset = 0.5;

    /// <summary>The 170 canonical WPF media sizes and their micron dimensions; -1 omits a dimension.</summary>
    private static readonly (PageMediaSizeName Name, int Width, int Height)[] StandardMediaSizes =
    [
        (PageMediaSizeNameValue.ISOA0, 841_000, 1_189_000),
        (PageMediaSizeNameValue.ISOA1, 594_000, 841_000),
        (PageMediaSizeNameValue.ISOA10, 26_000, 37_000),
        (PageMediaSizeNameValue.ISOA2, 420_000, 594_000),
        (PageMediaSizeNameValue.ISOA3, 297_000, 420_000),
        (PageMediaSizeNameValue.ISOA3Rotated, 420_000, 297_000),
        (PageMediaSizeNameValue.ISOA3Extra, 322_000, 445_000),
        (PageMediaSizeNameValue.ISOA4, 210_000, 297_000),
        (PageMediaSizeNameValue.ISOA4Rotated, 297_000, 210_000),
        (PageMediaSizeNameValue.ISOA4Extra, 235_500, 322_300),
        (PageMediaSizeNameValue.ISOA5, 148_000, 210_000),
        (PageMediaSizeNameValue.ISOA5Rotated, 210_000, 148_000),
        (PageMediaSizeNameValue.ISOA5Extra, 174_000, 235_000),
        (PageMediaSizeNameValue.ISOA6, 105_000, 148_000),
        (PageMediaSizeNameValue.ISOA6Rotated, 148_000, 105_000),
        (PageMediaSizeNameValue.ISOA7, 74_000, 105_000),
        (PageMediaSizeNameValue.ISOA8, 52_000, 74_000),
        (PageMediaSizeNameValue.ISOA9, 37_000, 52_000),
        (PageMediaSizeNameValue.ISOB0, 1_000_000, 1_414_000),
        (PageMediaSizeNameValue.ISOB1, 707_000, 1_000_000),
        (PageMediaSizeNameValue.ISOB10, 31_000, 44_000),
        (PageMediaSizeNameValue.ISOB2, 500_000, 707_000),
        (PageMediaSizeNameValue.ISOB3, 353_000, 500_000),
        (PageMediaSizeNameValue.ISOB4, 250_000, 353_000),
        (PageMediaSizeNameValue.ISOB4Envelope, 250_000, 353_000),
        (PageMediaSizeNameValue.ISOB5Envelope, 176_000, 250_000),
        (PageMediaSizeNameValue.ISOB5Extra, 201_000, 276_000),
        (PageMediaSizeNameValue.ISOB7, 88_000, 125_000),
        (PageMediaSizeNameValue.ISOB8, 62_000, 88_000),
        (PageMediaSizeNameValue.ISOB9, 44_000, 62_000),
        (PageMediaSizeNameValue.ISOC0, 917_000, 1_297_000),
        (PageMediaSizeNameValue.ISOC1, 648_000, 917_000),
        (PageMediaSizeNameValue.ISOC10, 28_000, 40_000),
        (PageMediaSizeNameValue.ISOC2, 458_000, 648_000),
        (PageMediaSizeNameValue.ISOC3, 324_000, 458_000),
        (PageMediaSizeNameValue.ISOC3Envelope, 324_000, 458_000),
        (PageMediaSizeNameValue.ISOC4, 229_000, 324_000),
        (PageMediaSizeNameValue.ISOC4Envelope, 229_000, 324_000),
        (PageMediaSizeNameValue.ISOC5, 162_000, 229_000),
        (PageMediaSizeNameValue.ISOC5Envelope, 162_000, 229_000),
        (PageMediaSizeNameValue.ISOC6, 114_000, 162_000),
        (PageMediaSizeNameValue.ISOC6Envelope, 114_000, 162_000),
        (PageMediaSizeNameValue.ISOC6C5Envelope, 114_000, 229_000),
        (PageMediaSizeNameValue.ISOC7, 81_000, 114_000),
        (PageMediaSizeNameValue.ISOC8, 57_000, 81_000),
        (PageMediaSizeNameValue.ISOC9, 40_000, 57_000),
        (PageMediaSizeNameValue.ISODLEnvelope, 110_000, 220_000),
        (PageMediaSizeNameValue.ISODLEnvelopeRotated, 220_000, 110_000),
        (PageMediaSizeNameValue.ISOSRA3, 320_000, 450_000),
        (PageMediaSizeNameValue.JapanQuadrupleHagakiPostcard, 200_000, 296_000),
        (PageMediaSizeNameValue.JISB0, 1_030_000, 1_456_000),
        (PageMediaSizeNameValue.JISB1, 728_000, 1_030_000),
        (PageMediaSizeNameValue.JISB10, 32_000, 45_000),
        (PageMediaSizeNameValue.JISB2, 515_000, 728_000),
        (PageMediaSizeNameValue.JISB3, 364_000, 515_000),
        (PageMediaSizeNameValue.JISB4, 257_000, 364_000),
        (PageMediaSizeNameValue.JISB4Rotated, 364_000, 257_000),
        (PageMediaSizeNameValue.JISB5, 182_000, 257_000),
        (PageMediaSizeNameValue.JISB5Rotated, 257_000, 182_000),
        (PageMediaSizeNameValue.JISB6, 128_000, 182_000),
        (PageMediaSizeNameValue.JISB6Rotated, 182_000, 128_000),
        (PageMediaSizeNameValue.JISB7, 91_000, 128_000),
        (PageMediaSizeNameValue.JISB8, 64_000, 91_000),
        (PageMediaSizeNameValue.JISB9, 45_000, 64_000),
        (PageMediaSizeNameValue.JapanChou3Envelope, 120_000, 235_000),
        (PageMediaSizeNameValue.JapanChou3EnvelopeRotated, 235_000, 120_000),
        (PageMediaSizeNameValue.JapanChou4Envelope, 90_000, 205_000),
        (PageMediaSizeNameValue.JapanChou4EnvelopeRotated, 205_000, 90_000),
        (PageMediaSizeNameValue.JapanHagakiPostcard, 100_000, 148_000),
        (PageMediaSizeNameValue.JapanHagakiPostcardRotated, 148_000, 100_000),
        (PageMediaSizeNameValue.JapanKaku2Envelope, 240_000, 332_000),
        (PageMediaSizeNameValue.JapanKaku2EnvelopeRotated, 332_000, 240_000),
        (PageMediaSizeNameValue.JapanKaku3Envelope, 216_000, 277_000),
        (PageMediaSizeNameValue.JapanKaku3EnvelopeRotated, 277_000, 216_000),
        (PageMediaSizeNameValue.JapanYou4Envelope, 105_000, 235_000),
        (PageMediaSizeNameValue.NorthAmerica10x11, 254_000, 279_400),
        (PageMediaSizeNameValue.NorthAmerica10x14, 254_000, 355_600),
        (PageMediaSizeNameValue.NorthAmerica11x17, 279_400, 431_800),
        (PageMediaSizeNameValue.NorthAmerica9x11, 228_600, 279_400),
        (PageMediaSizeNameValue.NorthAmericaArchitectureASheet, 228_600, 304_800),
        (PageMediaSizeNameValue.NorthAmericaArchitectureBSheet, 304_800, 457_200),
        (PageMediaSizeNameValue.NorthAmericaArchitectureCSheet, 457_200, 609_600),
        (PageMediaSizeNameValue.NorthAmericaArchitectureDSheet, 609_600, 914_400),
        (PageMediaSizeNameValue.NorthAmericaArchitectureESheet, 914_400, 1_219_200),
        (PageMediaSizeNameValue.NorthAmericaCSheet, 431_800, 558_800),
        (PageMediaSizeNameValue.NorthAmericaDSheet, 558_800, 863_600),
        (PageMediaSizeNameValue.NorthAmericaESheet, 863_600, 1_117_600),
        (PageMediaSizeNameValue.NorthAmericaExecutive, 184_150, 266_700),
        (PageMediaSizeNameValue.NorthAmericaGermanLegalFanfold, 215_900, 330_200),
        (PageMediaSizeNameValue.NorthAmericaGermanStandardFanfold, 215_900, 304_800),
        (PageMediaSizeNameValue.NorthAmericaLegal, 215_900, 355_600),
        (PageMediaSizeNameValue.NorthAmericaLegalExtra, 241_300, 381_000),
        (PageMediaSizeNameValue.NorthAmericaLetter, 215_900, 279_400),
        (PageMediaSizeNameValue.NorthAmericaLetterRotated, 279_400, 215_900),
        (PageMediaSizeNameValue.NorthAmericaLetterExtra, 241_300, 304_800),
        (PageMediaSizeNameValue.NorthAmericaLetterPlus, 215_900, 322_326),
        (PageMediaSizeNameValue.NorthAmericaMonarchEnvelope, 98_425, 177_800),
        (PageMediaSizeNameValue.NorthAmericaNote, 215_900, 279_400),
        (PageMediaSizeNameValue.NorthAmericaNumber10Envelope, 104_775, 241_300),
        (PageMediaSizeNameValue.NorthAmericaNumber10EnvelopeRotated, 241_300, 104_775),
        (PageMediaSizeNameValue.NorthAmericaNumber9Envelope, 98_425, 225_425),
        (PageMediaSizeNameValue.NorthAmericaNumber11Envelope, 114_300, 263_525),
        (PageMediaSizeNameValue.NorthAmericaNumber12Envelope, 120_650, 279_400),
        (PageMediaSizeNameValue.NorthAmericaNumber14Envelope, 127_000, 292_100),
        (PageMediaSizeNameValue.NorthAmericaPersonalEnvelope, 92_075, 165_100),
        (PageMediaSizeNameValue.NorthAmericaQuarto, 215_000, 275_000),
        (PageMediaSizeNameValue.NorthAmericaStatement, 139_700, 215_900),
        (PageMediaSizeNameValue.NorthAmericaSuperA, 227_000, 356_000),
        (PageMediaSizeNameValue.NorthAmericaSuperB, 305_000, 487_000),
        (PageMediaSizeNameValue.NorthAmericaTabloid, 279_400, 431_800),
        (PageMediaSizeNameValue.NorthAmericaTabloidExtra, 296_926, 457_200),
        (PageMediaSizeNameValue.OtherMetricA4Plus, 210_000, 330_000),
        (PageMediaSizeNameValue.OtherMetricA3Plus, 329_000, 483_000),
        (PageMediaSizeNameValue.OtherMetricFolio, 215_900, 330_200),
        (PageMediaSizeNameValue.OtherMetricInviteEnvelope, 220_000, 220_000),
        (PageMediaSizeNameValue.OtherMetricItalianEnvelope, 110_000, 230_000),
        (PageMediaSizeNameValue.PRC1Envelope, 102_000, 165_000),
        (PageMediaSizeNameValue.PRC1EnvelopeRotated, 165_000, 102_000),
        (PageMediaSizeNameValue.PRC10Envelope, 324_000, 458_000),
        (PageMediaSizeNameValue.PRC10EnvelopeRotated, 458_000, 324_000),
        (PageMediaSizeNameValue.PRC16K, 146_000, 215_000),
        (PageMediaSizeNameValue.PRC16KRotated, 215_000, 146_000),
        (PageMediaSizeNameValue.PRC2Envelope, 102_000, 176_000),
        (PageMediaSizeNameValue.PRC2EnvelopeRotated, 176_000, 102_000),
        (PageMediaSizeNameValue.PRC32K, 97_000, 151_000),
        (PageMediaSizeNameValue.PRC32KRotated, 151_000, 97_000),
        (PageMediaSizeNameValue.PRC32KBig, 97_000, 151_000),
        (PageMediaSizeNameValue.PRC3Envelope, 125_000, 176_000),
        (PageMediaSizeNameValue.PRC3EnvelopeRotated, 176_000, 125_000),
        (PageMediaSizeNameValue.PRC4Envelope, 110_000, 208_000),
        (PageMediaSizeNameValue.PRC4EnvelopeRotated, 208_000, 110_000),
        (PageMediaSizeNameValue.PRC5Envelope, 110_000, 220_000),
        (PageMediaSizeNameValue.PRC5EnvelopeRotated, 220_000, 110_000),
        (PageMediaSizeNameValue.PRC6Envelope, 120_000, 230_000),
        (PageMediaSizeNameValue.PRC6EnvelopeRotated, 230_000, 120_000),
        (PageMediaSizeNameValue.PRC7Envelope, 160_000, 230_000),
        (PageMediaSizeNameValue.PRC7EnvelopeRotated, 230_000, 160_000),
        (PageMediaSizeNameValue.PRC8Envelope, 120_000, 309_000),
        (PageMediaSizeNameValue.PRC8EnvelopeRotated, 309_000, 120_000),
        (PageMediaSizeNameValue.PRC9Envelope, 229_000, 324_000),
        (PageMediaSizeNameValue.PRC9EnvelopeRotated, 324_000, 229_000),
        (PageMediaSizeNameValue.Roll04Inch, 101_600, -1),
        (PageMediaSizeNameValue.Roll06Inch, 152_400, -1),
        (PageMediaSizeNameValue.Roll08Inch, 203_200, -1),
        (PageMediaSizeNameValue.Roll12Inch, 304_800, -1),
        (PageMediaSizeNameValue.Roll15Inch, 381_000, -1),
        (PageMediaSizeNameValue.Roll18Inch, 457_200, -1),
        (PageMediaSizeNameValue.Roll22Inch, 558_800, -1),
        (PageMediaSizeNameValue.Roll24Inch, 609_600, -1),
        (PageMediaSizeNameValue.Roll30Inch, 762_000, -1),
        (PageMediaSizeNameValue.Roll36Inch, 914_400, -1),
        (PageMediaSizeNameValue.Roll54Inch, 1_371_600, -1),
        (PageMediaSizeNameValue.JapanDoubleHagakiPostcard, 200_000, 148_000),
        (PageMediaSizeNameValue.JapanDoubleHagakiPostcardRotated, 148_000, 200_000),
        (PageMediaSizeNameValue.JapanLPhoto, 89_000, 127_000),
        (PageMediaSizeNameValue.Japan2LPhoto, 127_000, 178_000),
        (PageMediaSizeNameValue.JapanYou1Envelope, 120_000, 176_000),
        (PageMediaSizeNameValue.JapanYou2Envelope, 114_000, 162_000),
        (PageMediaSizeNameValue.JapanYou3Envelope, 98_000, 148_000),
        (PageMediaSizeNameValue.JapanYou4EnvelopeRotated, 235_000, 105_000),
        (PageMediaSizeNameValue.JapanYou6Envelope, 98_000, 190_000),
        (PageMediaSizeNameValue.JapanYou6EnvelopeRotated, 190_000, 98_000),
        (PageMediaSizeNameValue.NorthAmerica4x6, 101_600, 152_400),
        (PageMediaSizeNameValue.NorthAmerica4x8, 101_600, 203_200),
        (PageMediaSizeNameValue.NorthAmerica5x7, 127_000, 177_800),
        (PageMediaSizeNameValue.NorthAmerica8x10, 203_200, 254_000),
        (PageMediaSizeNameValue.NorthAmerica10x12, 254_000, 304_800),
        (PageMediaSizeNameValue.NorthAmerica14x17, 355_600, 431_800),
        (PageMediaSizeNameValue.BusinessCard, 55_000, 91_000),
        (PageMediaSizeNameValue.CreditCard, 54_000, 86_000),
    ];

    /// <summary>Gets or sets a named or custom media size.</summary>
    /// <remarks>The assigned object is returned until serialization applies the deferred change.</remarks>
    public PageMediaSize? PageMediaSize
    {
        get => _setterCache.TryGetValue(nameof(PageMediaSize), out var cached) ? (PageMediaSize?)cached : ReadMediaSize();
        set
        {
            if (value is not null)
            {
                ValidateMediaSize(value);
            }

            _ = _setterCache.Remove(nameof(PageMediaSize));
            _setterCache.Add(nameof(PageMediaSize), value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PageMediaSize)));
        }
    }

    /// <summary>Validates a media size using the WPF contract, including its nonfinite-value behavior.</summary>
    /// <param name="value">The proposed media size.</param>
    private static void ValidateMediaSize(PageMediaSize value)
    {
        if (value.PageMediaSizeName is null && (value.Width is null || value.Height is null))
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        if (value.PageMediaSizeName is < PageMediaSizeNameValue.Unknown or > PageMediaSizeNameValue.CreditCard)
        {
            throw new ArgumentOutOfRangeException("value.PageMediaSizeName");
        }

        if (value.Width is not <= 0 && value.Height is not <= 0)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(value), PositiveValueMessage);
    }

    /// <summary>Converts a device-independent dimension to microns using WPF's rounding expression.</summary>
    /// <param name="dimension">The dimension in device-independent pixels.</param>
    /// <returns>The rounded micron integer.</returns>
    private static int ToMicrons(double dimension) => unchecked((int)(((dimension / PixelsPerInch) * MicronsPerInch) + RoundingOffset));

    /// <summary>Reads the first media option's name and paired positive dimensions.</summary>
    /// <returns>A fresh media size snapshot or null.</returns>
    private PageMediaSize? ReadMediaSize()
    {
        var feature = FindFeature(nameof(PageMediaSize));
        var option = feature is null ? null : FindOption(feature);
        if (option is null)
        {
            return null;
        }

        var name = ReadMediaName(option);
        var width = ReadMediaDimension(option, MediaWidthProperty, MediaWidthParameter);
        var height = ReadMediaDimension(option, MediaHeightProperty, MediaHeightParameter);
        return width > 0 && height > 0 ? new(name, width.Value, height.Value) : new(name);
    }

    /// <summary>Resolves a symbolic media option name, treating private or future names as Unknown.</summary>
    /// <param name="option">The media option.</param>
    /// <returns>The standard media name or Unknown.</returns>
    private PageMediaSizeName ReadMediaName(XmlElement option)
    {
        var qualified = option.GetAttribute("name");
        return IsKeyword(qualified, out var localName) &&
            Enum.TryParse<PageMediaSizeName>(localName, out var name) && name.ToString() == localName &&
            name is > PageMediaSizeNameValue.Unknown and <= PageMediaSizeNameValue.CreditCard
            ? name
            : PageMediaSizeNameValue.Unknown;
    }

    /// <summary>Reads a direct micron dimension, falling back to a strict custom parameter reference only when unspecified.</summary>
    /// <param name="option">The media option.</param>
    /// <param name="propertyName">The dimension scored property keyword.</param>
    /// <param name="parameterName">The custom dimension parameter keyword.</param>
    /// <returns>The positive dimension in device-independent pixels, or null.</returns>
    private double? ReadMediaDimension(XmlElement option, string propertyName, string parameterName)
    {
        var property = FindSchemaChild(option, ScoredPropertyElement, propertyName);
        var micron = property is null ? null : ReadIntegerValue(property);
        if ((micron is null or int.MinValue) && IsKeyword(option.GetAttribute("name"), out var localName) && localName == CustomMediaOption)
        {
            micron = ReadCustomMediaParameter(property, parameterName);
        }

        return micron > 0 ? (micron.Value / MicronsPerInch) * PixelsPerInch : null;
    }

    /// <summary>Resolves a custom media dimension's standard parameter reference.</summary>
    /// <param name="property">The media dimension scored property.</param>
    /// <param name="parameterName">The required custom parameter keyword.</param>
    /// <returns>The raw referenced integer, or null.</returns>
    private int? ReadCustomMediaParameter(XmlElement? property, string parameterName)
    {
        var reference = property is null ? null : FindSchemaChild(property, ParameterReferenceElement);
        if (reference is null || !IsKeyword(reference.GetAttribute("name"), out var referencedName) || referencedName != parameterName)
        {
            return null;
        }

        var parameter = FindParameter(parameterName);
        return parameter is null ? null : ReadIntegerValue(parameter);
    }

    /// <summary>Applies a cached media size, clearing all public feature and custom parameter duplicates.</summary>
    /// <param name="mediaSize">The validated media snapshot, or null.</param>
    private void WriteMediaSize(PageMediaSize? mediaSize)
    {
        if (mediaSize is not null && mediaSize.PageMediaSizeName == PageMediaSizeNameValue.Unknown && mediaSize.Width is null && mediaSize.Height is null)
        {
            return;
        }

        ClearEnumSetting(nameof(PageMediaSize));
        WriteParameter(MediaWidthParameter, null);
        WriteParameter(MediaHeightParameter, null);
        if (mediaSize is null)
        {
            return;
        }

        var feature = AppendSchemaElement(_document.DocumentElement!, FeatureElement, nameof(PageMediaSize));
        var option = _document.CreateElement(_document.DocumentElement!.Prefix, OptionElement, FrameworkNamespace);
        _ = feature.AppendChild(option);
        if (mediaSize.PageMediaSizeName is not null and not PageMediaSizeNameValue.Unknown)
        {
            option.SetAttribute("name", KeywordQName(mediaSize.PageMediaSizeName.Value.ToString()));
        }

        if (mediaSize.Width is not null && mediaSize.Height is not null)
        {
            WriteMediaDimension(option, MediaWidthProperty, ToMicrons(mediaSize.Width.Value));
            WriteMediaDimension(option, MediaHeightProperty, ToMicrons(mediaSize.Height.Value));
            return;
        }

        WriteStandardMediaDimensions(option, mediaSize.PageMediaSizeName);
    }

    /// <summary>Writes the canonical dimensions associated with a named standard size.</summary>
    /// <param name="option">The media option.</param>
    /// <param name="name">The standard media name.</param>
    private void WriteStandardMediaDimensions(XmlElement option, PageMediaSizeName? name)
    {
        foreach (var entry in StandardMediaSizes)
        {
            if (entry.Name == name)
            {
                WriteMediaDimension(option, MediaWidthProperty, entry.Width);
                WriteMediaDimension(option, MediaHeightProperty, entry.Height);
                break;
            }
        }
    }

    /// <summary>Writes a media dimension unless the standard table marks it as omitted.</summary>
    /// <param name="option">The media option.</param>
    /// <param name="propertyName">The dimension keyword.</param>
    /// <param name="microns">The micron integer, or -1 to omit the dimension.</param>
    private void WriteMediaDimension(XmlElement option, string propertyName, int microns)
    {
        if (microns == -1)
        {
            return;
        }

        AppendResolutionValue(option, propertyName, microns.ToString(CultureInfo.InvariantCulture), IntegerSchemaType);
    }
}
