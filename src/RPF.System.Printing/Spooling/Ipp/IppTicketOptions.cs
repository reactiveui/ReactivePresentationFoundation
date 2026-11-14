// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.Ipp;

/// <summary>Translates between print ticket settings and the job template attributes of IPP.</summary>
internal static class IppTicketOptions
{
    /// <summary>The suffix of the attributes that hold the defaults of a printer.</summary>
    private const string DefaultSuffix = "-default";

    /// <summary>Adds the settings of a print ticket to a group of job attributes.</summary>
    /// <param name="group">The group.</param>
    /// <param name="ticket">The print ticket; null adds nothing.</param>
    /// <param name="suffix">The suffix of the attribute names: empty for a job, <c>-default</c> for the defaults of a printer.</param>
    internal static void Add(IppGroup group, PrintTicket? ticket, string suffix = "")
    {
        if (ticket is null)
        {
            return;
        }

        AddNumber(group, $"copies{suffix}", IppTag.Integer, ticket.CopyCount);
        AddNumber(group, $"number-up{suffix}", IppTag.Integer, ticket.PagesPerSheet);
        AddNumber(group, $"orientation-requested{suffix}", IppTag.Enum, IppKeywords.FromOrientation(ticket.PageOrientation));
        AddNumber(group, $"print-quality{suffix}", IppTag.Enum, IppKeywords.FromQuality(ticket.OutputQuality));
        AddKeyword(group, $"media{suffix}", PwgMedia.ToPwg(ticket.PageMediaSize?.PageMediaSizeName));
        AddKeyword(group, $"sides{suffix}", IppKeywords.FromDuplexing(ticket.Duplexing));
        AddKeyword(group, $"print-color-mode{suffix}", IppKeywords.FromOutputColor(ticket.OutputColor));
        AddKeyword(group, $"multiple-document-handling{suffix}", IppKeywords.FromCollation(ticket.Collation));
    }

    /// <summary>Adds the settings of a print ticket to a group as the defaults of a printer.</summary>
    /// <param name="group">The group.</param>
    /// <param name="ticket">The print ticket.</param>
    internal static void AddDefaults(IppGroup group, PrintTicket? ticket) => Add(group, ticket, DefaultSuffix);

    /// <summary>Builds a print ticket from the defaults a printer reports.</summary>
    /// <param name="printer">The attributes of the printer.</param>
    /// <returns>The print ticket, with the settings the printer states a default for.</returns>
    internal static PrintTicket FromDefaults(IppGroup printer)
    {
        var ticket = new PrintTicket
        {
            CopyCount = printer.Find($"copies{DefaultSuffix}")?.Number,
            PagesPerSheet = printer.Find($"number-up{DefaultSuffix}")?.Number,
            PageOrientation = IppKeywords.ToOrientation(printer.Find($"orientation-requested{DefaultSuffix}")?.Number),
            OutputQuality = IppKeywords.ToQuality(printer.Find($"print-quality{DefaultSuffix}")?.Number),
            Duplexing = IppKeywords.ToDuplexing(printer.Find($"sides{DefaultSuffix}")?.Text),
            OutputColor = IppKeywords.ToOutputColor(printer.Find($"print-color-mode{DefaultSuffix}")?.Text),
            Collation = IppKeywords.ToCollation(printer.Find($"multiple-document-handling{DefaultSuffix}")?.Text),
        };
        if (PwgMedia.TryFind(printer.Find($"media{DefaultSuffix}")?.Text, out var media))
        {
            ticket.PageMediaSize = new(media.Name);
        }

        return ticket;
    }

    /// <summary>Adds a number attribute when the print ticket has the setting.</summary>
    /// <param name="group">The group.</param>
    /// <param name="name">The name of the attribute.</param>
    /// <param name="tag">The type of the value.</param>
    /// <param name="value">The value; null adds nothing.</param>
    private static void AddNumber(IppGroup group, string name, IppTag tag, int? value)
    {
        if (value is not { } number)
        {
            return;
        }

        _ = group.Add(name, tag, number);
    }

    /// <summary>Adds a keyword attribute when the print ticket has the setting and IPP has a keyword for it.</summary>
    /// <param name="group">The group.</param>
    /// <param name="name">The name of the attribute.</param>
    /// <param name="keyword">The keyword; null adds nothing.</param>
    private static void AddKeyword(IppGroup group, string name, string? keyword)
    {
        if (keyword is null)
        {
            return;
        }

        _ = group.Add(name, IppTag.Keyword, keyword);
    }
}
