// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintConfig/PrintSchemaShim.cs.
namespace System.Printing.Interop;

/// <summary>Copies print settings between a DEVMODE and a print ticket. A setting moves only when its level lies within the scope asked for.</summary>
internal static class DevModeTicketConverter
{
    /// <summary>The number of device-independent units of an inch.</summary>
    private const double UnitsPerInch = 96;

    /// <summary>The number of tenths of a millimeter of an inch.</summary>
    private const double TenthsOfMillimeterPerInch = 254;

    /// <summary>The scale that changes nothing.</summary>
    private const short FullScale = 100;

    /// <summary>The orientation code of a portrait page.</summary>
    private const short Portrait = 1;

    /// <summary>The orientation code of a landscape page.</summary>
    private const short Landscape = 2;

    /// <summary>The color code of monochrome output.</summary>
    private const short Monochrome = 1;

    /// <summary>The color code of color output.</summary>
    private const short Color = 2;

    /// <summary>The duplex code of one-sided output.</summary>
    private const short Simplex = 1;

    /// <summary>The duplex code of two-sided output turned on the long edge.</summary>
    private const short DuplexLongEdge = 2;

    /// <summary>The duplex code of two-sided output turned on the short edge.</summary>
    private const short DuplexShortEdge = 3;

    /// <summary>The print quality code of draft quality.</summary>
    private const short DraftQuality = -1;

    /// <summary>The print quality code of low quality.</summary>
    private const short LowQuality = -2;

    /// <summary>The print quality code of medium quality.</summary>
    private const short MediumQuality = -3;

    /// <summary>The print quality code of high quality.</summary>
    private const short HighQuality = -4;

    /// <summary>The TrueType code that prints fonts as bitmaps.</summary>
    private const short TrueTypeBitmap = 1;

    /// <summary>The TrueType code that downloads fonts as they are.</summary>
    private const short TrueTypeDownload = 2;

    /// <summary>The TrueType code that substitutes device fonts.</summary>
    private const short TrueTypeSubstitute = 3;

    /// <summary>The TrueType code that downloads fonts as outlines.</summary>
    private const short TrueTypeDownloadOutline = 4;

    /// <summary>The paper source code of a manual feed.</summary>
    private const short ManualSource = 4;

    /// <summary>The paper source code of an automatic choice.</summary>
    private const short AutomaticSource = 7;

    /// <summary>The paper source code of a tractor feed.</summary>
    private const short TractorSource = 8;

    /// <summary>The paper source code of a cassette.</summary>
    private const short CassetteSource = 14;

    /// <summary>The media type code of plain paper.</summary>
    private const uint PlainMedia = 1;

    /// <summary>The media type code of transparencies.</summary>
    private const uint TransparencyMedia = 2;

    /// <summary>The media type code of glossy paper.</summary>
    private const uint GlossyMedia = 3;

    /// <summary>Creates a print ticket with the settings of a DEVMODE.</summary>
    /// <param name="devMode">The DEVMODE.</param>
    /// <param name="scope">The scope of the settings to copy.</param>
    /// <returns>The print ticket.</returns>
    internal static PrintTicket ToPrintTicket(DevMode devMode, PrintTicketScope scope)
    {
        var ticket = new PrintTicket();
        if (scope >= PrintTicketScope.DocumentScope && devMode.HasFields(DevModeFields.Collate))
        {
            ticket.Collation = devMode.Collate == 0 ? Collation.Uncollated : Collation.Collated;
        }

        ReadPageSettings(ticket, devMode);
        ReadMediaSize(ticket, devMode);
        ReadResolution(ticket, devMode);
        if (devMode.HasFields(DevModeFields.DefaultSource) && InputBinOf(devMode.DefaultSource) is { } inputBin)
        {
            ticket.InputBin = inputBin;
        }

        if (scope < PrintTicketScope.JobScope)
        {
            return ticket;
        }

        if (devMode.HasFields(DevModeFields.Copies))
        {
            ticket.CopyCount = Math.Max(devMode.Copies, (short)1);
        }

        if (devMode.HasFields(DevModeFields.Duplex) && DuplexingOf(devMode.Duplex) is { } duplexing)
        {
            ticket.Duplexing = duplexing;
        }

        return ticket;
    }

    /// <summary>Copies the settings of a print ticket into a DEVMODE.</summary>
    /// <param name="ticket">The print ticket.</param>
    /// <param name="devMode">The DEVMODE.</param>
    /// <param name="scope">The scope of the settings to copy.</param>
    internal static void Apply(PrintTicket ticket, DevMode devMode, PrintTicketScope scope)
    {
        WriteColorAndOrientation(ticket, devMode);
        WriteFontsScaleAndMedia(ticket, devMode);
        WriteMediaSize(ticket, devMode);
        WriteResolution(ticket, devMode);
        if (ticket.InputBin is { } inputBin && SourceOf(inputBin) is { } source)
        {
            devMode.DefaultSource = source;
        }

        if (scope >= PrintTicketScope.DocumentScope && ticket.Collation is Collation.Collated or Collation.Uncollated)
        {
            devMode.Collate = (short)(ticket.Collation == Collation.Collated ? 1 : 0);
        }

        if (scope < PrintTicketScope.JobScope)
        {
            return;
        }

        WriteJobSettings(ticket, devMode);
    }

    /// <summary>Copies the copy count and the duplexing of a print ticket into a DEVMODE.</summary>
    /// <param name="ticket">The print ticket.</param>
    /// <param name="devMode">The DEVMODE.</param>
    private static void WriteJobSettings(PrintTicket ticket, DevMode devMode)
    {
        if (ticket.CopyCount is > 0 and var copies)
        {
            devMode.Copies = (short)Math.Min(copies, short.MaxValue);
        }

        if (ticket.Duplexing is not { } duplexing || DuplexOf(duplexing) is not { } duplex)
        {
            return;
        }

        devMode.Duplex = duplex;
    }

    /// <summary>Converts a length from tenths of a millimeter to device-independent units.</summary>
    /// <param name="tenthsOfMillimeter">The length, of which at least one tenth of a millimeter is kept.</param>
    /// <returns>The length in device-independent units.</returns>
    private static double ToUnits(short tenthsOfMillimeter) => Math.Max(tenthsOfMillimeter, (short)1) / TenthsOfMillimeterPerInch * UnitsPerInch;

    /// <summary>Converts a length from device-independent units to tenths of a millimeter.</summary>
    /// <param name="units">The length.</param>
    /// <returns>The length in tenths of a millimeter, between one and the largest value a DEVMODE holds.</returns>
    private static short ToTenthsOfMillimeter(double units) =>
        (short)Math.Clamp(Math.Round(units / UnitsPerInch * TenthsOfMillimeterPerInch, MidpointRounding.AwayFromZero), 1, short.MaxValue);

    /// <summary>Limits a resolution to what a DEVMODE holds.</summary>
    /// <param name="dotsPerInch">The resolution.</param>
    /// <returns>The resolution, between one and the largest value a DEVMODE holds.</returns>
    private static short ToResolution(int dotsPerInch) => (short)Math.Clamp(dotsPerInch, 1, short.MaxValue);

    /// <summary>Gets the input bin of a paper source code.</summary>
    /// <param name="source">The paper source code.</param>
    /// <returns>The input bin, or null for a code without one.</returns>
    private static InputBin? InputBinOf(short source) => source switch
    {
        AutomaticSource => InputBin.AutoSelect,
        CassetteSource => InputBin.Cassette,
        ManualSource => InputBin.Manual,
        TractorSource => InputBin.Tractor,
        _ => null,
    };

    /// <summary>Gets the paper source code of an input bin.</summary>
    /// <param name="inputBin">The input bin.</param>
    /// <returns>The code, or null for an input bin without one.</returns>
    private static short? SourceOf(InputBin inputBin) => inputBin switch
    {
        InputBin.AutoSelect => AutomaticSource,
        InputBin.Cassette => CassetteSource,
        InputBin.Manual => ManualSource,
        InputBin.Tractor => TractorSource,
        _ => null,
    };

    /// <summary>Gets the duplexing of a duplex code.</summary>
    /// <param name="duplex">The duplex code.</param>
    /// <returns>The duplexing, or null for a code without one.</returns>
    private static Duplexing? DuplexingOf(short duplex) => duplex switch
    {
        Simplex => Duplexing.OneSided,
        DuplexShortEdge => Duplexing.TwoSidedShortEdge,
        DuplexLongEdge => Duplexing.TwoSidedLongEdge,
        _ => null,
    };

    /// <summary>Gets the duplex code of a duplexing.</summary>
    /// <param name="duplexing">The duplexing.</param>
    /// <returns>The code, or null for a duplexing without one.</returns>
    private static short? DuplexOf(Duplexing duplexing) => duplexing switch
    {
        Duplexing.OneSided => Simplex,
        Duplexing.TwoSidedShortEdge => DuplexShortEdge,
        Duplexing.TwoSidedLongEdge => DuplexLongEdge,
        _ => null,
    };

    /// <summary>Gets the named resolution of a print quality code.</summary>
    /// <param name="quality">The print quality code.</param>
    /// <returns>The named resolution, or null for a code that is a resolution in dots per inch or unknown.</returns>
    private static PageQualitativeResolution? QualityOf(short quality) => quality switch
    {
        HighQuality => PageQualitativeResolution.High,
        MediumQuality => PageQualitativeResolution.Normal,
        LowQuality => PageQualitativeResolution.Default,
        DraftQuality => PageQualitativeResolution.Draft,
        _ => null,
    };

    /// <summary>Gets the print quality code of a named resolution.</summary>
    /// <param name="quality">The named resolution.</param>
    /// <returns>The code, or null for a named resolution without one.</returns>
    private static short? QualityCodeOf(PageQualitativeResolution? quality) => quality switch
    {
        PageQualitativeResolution.High => HighQuality,
        PageQualitativeResolution.Normal => MediumQuality,
        PageQualitativeResolution.Default => LowQuality,
        PageQualitativeResolution.Draft => DraftQuality,
        _ => null,
    };

    /// <summary>Gets the TrueType code of the font settings of a print ticket.</summary>
    /// <param name="ticket">The print ticket.</param>
    /// <returns>The code, or null when the ticket names no font setting a DEVMODE holds.</returns>
    private static short? TrueTypeOptionOf(PrintTicket ticket) =>
        ticket.DeviceFontSubstitution == DeviceFontSubstitution.On || ticket.TrueTypeFontMode == TrueTypeFontMode.Automatic
            ? TrueTypeSubstitute
            : ticket.TrueTypeFontMode switch
            {
                TrueTypeFontMode.DownloadAsNativeTrueTypeFont => TrueTypeDownload,
                TrueTypeFontMode.DownloadAsOutlineFont => TrueTypeDownloadOutline,
                TrueTypeFontMode.RenderAsBitmap => TrueTypeBitmap,
                _ => null,
            };

    /// <summary>Gets the media type of a media type code.</summary>
    /// <param name="mediaType">The media type code.</param>
    /// <returns>The media type, or null for a code without one.</returns>
    private static PageMediaType? MediaTypeOf(uint mediaType) => mediaType switch
    {
        PlainMedia => PageMediaType.Plain,
        TransparencyMedia => PageMediaType.Transparency,
        GlossyMedia => PageMediaType.PhotographicGlossy,
        _ => null,
    };

    /// <summary>Gets the media type code of a media type.</summary>
    /// <param name="mediaType">The media type.</param>
    /// <returns>The code, or null for a media type without one.</returns>
    private static uint? MediaCodeOf(PageMediaType? mediaType) => mediaType switch
    {
        PageMediaType.Plain => PlainMedia,
        PageMediaType.Transparency => TransparencyMedia,
        PageMediaType.PhotographicGlossy => GlossyMedia,
        _ => null,
    };

    /// <summary>Copies the color, scale, orientation, font and media type settings of a DEVMODE into a print ticket.</summary>
    /// <param name="ticket">The print ticket.</param>
    /// <param name="devMode">The DEVMODE.</param>
    private static void ReadPageSettings(PrintTicket ticket, DevMode devMode)
    {
        ReadColorAndOrientation(ticket, devMode);
        if (devMode.HasFields(DevModeFields.Scale) && devMode.Scale > 0)
        {
            ticket.PageScalingFactor = devMode.Scale == FullScale ? null : devMode.Scale;
        }

        if (devMode.HasFields(DevModeFields.TrueTypeOption))
        {
            ReadTrueTypeOption(ticket, devMode.TrueTypeOption);
        }

        if (!devMode.HasFields(DevModeFields.MediaType) || MediaTypeOf(devMode.MediaType) is not { } mediaType)
        {
            return;
        }

        ticket.PageMediaType = mediaType;
    }

    /// <summary>Copies the color and the orientation of a DEVMODE into a print ticket.</summary>
    /// <param name="ticket">The print ticket.</param>
    /// <param name="devMode">The DEVMODE.</param>
    private static void ReadColorAndOrientation(PrintTicket ticket, DevMode devMode)
    {
        if (devMode.HasFields(DevModeFields.Color) && devMode.Color is Color or Monochrome)
        {
            ticket.OutputColor = devMode.Color == Color ? OutputColor.Color : OutputColor.Monochrome;
        }

        if (!devMode.HasFields(DevModeFields.Orientation) || devMode.Orientation is not (Portrait or Landscape))
        {
            return;
        }

        ticket.PageOrientation = devMode.Orientation == Portrait ? PageOrientation.Portrait : PageOrientation.Landscape;
    }

    /// <summary>Copies a TrueType code into the font settings of a print ticket.</summary>
    /// <param name="ticket">The print ticket.</param>
    /// <param name="option">The TrueType code.</param>
    private static void ReadTrueTypeOption(PrintTicket ticket, short option)
    {
        TrueTypeFontMode? mode = option switch
        {
            TrueTypeSubstitute => TrueTypeFontMode.Automatic,
            TrueTypeBitmap => TrueTypeFontMode.RenderAsBitmap,
            TrueTypeDownload => TrueTypeFontMode.DownloadAsNativeTrueTypeFont,
            TrueTypeDownloadOutline => TrueTypeFontMode.DownloadAsOutlineFont,
            _ => null,
        };
        if (mode is null)
        {
            return;
        }

        ticket.TrueTypeFontMode = mode;
        ticket.DeviceFontSubstitution = option == TrueTypeSubstitute ? DeviceFontSubstitution.On : DeviceFontSubstitution.Off;
    }

    /// <summary>Copies the paper size of a DEVMODE into a print ticket: its named size, and the width and length where they are set.</summary>
    /// <param name="ticket">The print ticket.</param>
    /// <param name="devMode">The DEVMODE.</param>
    private static void ReadMediaSize(PrintTicket ticket, DevMode devMode)
    {
        var hasName = devMode.HasFields(DevModeFields.PaperSize) && DevModePaperSizes.TryGetName(devMode.PaperSize, out _);
        var hasSize = devMode.HasAnyField(DevModeFields.PaperWidth | DevModeFields.PaperLength);
        if (!hasName && !hasSize)
        {
            return;
        }

        var width = devMode.HasFields(DevModeFields.PaperWidth) ? ToUnits(devMode.PaperWidth) : 0;
        var height = devMode.HasFields(DevModeFields.PaperLength) ? ToUnits(devMode.PaperLength) : 0;
        if (!hasName)
        {
            ticket.PageMediaSize = new(width, height);
            return;
        }

        _ = DevModePaperSizes.TryGetName(devMode.PaperSize, out var name);
        ticket.PageMediaSize = hasSize ? new(name, width, height) : new(name);
    }

    /// <summary>Copies the print quality of a DEVMODE into a print ticket: a named resolution, or the resolution in dots per inch.</summary>
    /// <param name="ticket">The print ticket.</param>
    /// <param name="devMode">The DEVMODE.</param>
    private static void ReadResolution(PrintTicket ticket, DevMode devMode)
    {
        if (!devMode.HasAnyField(DevModeFields.PrintQuality | DevModeFields.YResolution))
        {
            return;
        }

        if (QualityOf(devMode.PrintQuality) is { } quality)
        {
            ticket.PageResolution = new(quality);
            return;
        }

        var horizontal = Math.Max(devMode.PrintQuality, (short)0);
        var vertical = devMode.HasFields(DevModeFields.YResolution) && devMode.YResolution > 0 ? devMode.YResolution : horizontal;
        if (vertical == 0)
        {
            return;
        }

        ticket.PageResolution = new(horizontal == 0 ? vertical : horizontal, vertical);
    }

    /// <summary>Copies the color and the orientation of a print ticket into a DEVMODE.</summary>
    /// <param name="ticket">The print ticket.</param>
    /// <param name="devMode">The DEVMODE.</param>
    private static void WriteColorAndOrientation(PrintTicket ticket, DevMode devMode)
    {
        if (ticket.OutputColor is OutputColor.Color or OutputColor.Monochrome or OutputColor.Grayscale)
        {
            // A DEVMODE knows no grayscale; it is printed without color.
            devMode.Color = ticket.OutputColor == OutputColor.Color ? Color : Monochrome;
        }

        if (ticket.PageOrientation is not (PageOrientation.Portrait or PageOrientation.Landscape or PageOrientation.ReverseLandscape))
        {
            return;
        }

        devMode.Orientation = ticket.PageOrientation == PageOrientation.Portrait ? Portrait : Landscape;
    }

    /// <summary>Copies the font settings, the scale and the media type of a print ticket into a DEVMODE.</summary>
    /// <param name="ticket">The print ticket.</param>
    /// <param name="devMode">The DEVMODE.</param>
    private static void WriteFontsScaleAndMedia(PrintTicket ticket, DevMode devMode)
    {
        if (TrueTypeOptionOf(ticket) is { } trueType)
        {
            devMode.TrueTypeOption = trueType;
        }

        devMode.Scale = (short)Math.Clamp(ticket.PageScalingFactor ?? FullScale, short.MinValue, short.MaxValue);
        if (MediaCodeOf(ticket.PageMediaType) is not { } mediaType)
        {
            return;
        }

        devMode.MediaType = mediaType;
    }

    /// <summary>Copies the media size of a print ticket into a DEVMODE: the width and length where they are known, and the code of a named size.</summary>
    /// <param name="ticket">The print ticket.</param>
    /// <param name="devMode">The DEVMODE.</param>
    private static void WriteMediaSize(PrintTicket ticket, DevMode devMode)
    {
        if (ticket.PageMediaSize is not { } size)
        {
            return;
        }

        if (size.Width is > 0 and var width)
        {
            devMode.PaperWidth = ToTenthsOfMillimeter(width);
        }

        if (size.Height is > 0 and var height)
        {
            devMode.PaperLength = ToTenthsOfMillimeter(height);
        }

        if (size.PageMediaSizeName is not { } name || !DevModePaperSizes.TryGetCode(name, out var code))
        {
            return;
        }

        devMode.PaperSize = code;
    }

    /// <summary>Copies the resolution of a print ticket into a DEVMODE: the dots per inch where they are known, else the code of a named resolution.</summary>
    /// <param name="ticket">The print ticket.</param>
    /// <param name="devMode">The DEVMODE.</param>
    private static void WriteResolution(PrintTicket ticket, DevMode devMode)
    {
        if (ticket.PageResolution is not { } resolution)
        {
            return;
        }

        var horizontal = Math.Max(resolution.X ?? 0, 0);
        var vertical = Math.Max(resolution.Y ?? 0, 0);
        if (Math.Max(horizontal, vertical) > 0)
        {
            devMode.PrintQuality = ToResolution(horizontal > 0 ? horizontal : vertical);
            devMode.YResolution = ToResolution(vertical > 0 ? vertical : horizontal);
            return;
        }

        if (QualityCodeOf(resolution.QualitativeResolution) is not { } quality)
        {
            return;
        }

        devMode.PrintQuality = quality;
    }
}
