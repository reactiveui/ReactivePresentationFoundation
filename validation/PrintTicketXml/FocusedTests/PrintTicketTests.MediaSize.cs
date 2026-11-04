// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Printing;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace PrintTicketXml.Tests;

/// <summary>Exercises portable and genuine WPF media-size settings.</summary>
public sealed partial class PrintTicketTests
{
    /// <summary>All 170 standard media names generate the canonical genuine WPF micron dimensions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageMediaSizeStandardDimensionsMatchWpf()
    {
        var normalized = new StringBuilder();
        foreach (var name in Enum.GetValues<PageMediaSizeName>())
        {
            if (name == PageMediaSizeName.Unknown)
            {
                continue;
            }

            var ticket = new PrintTicket { PageMediaSize = new(name) };
            await using var stream = ticket.GetXmlStream();
            var document = new XmlDocument();
            document.Load(stream);
            _ = normalized.Append(name).Append(':');
            foreach (XmlElement property in document.GetElementsByTagName("ScoredProperty", FrameworkNamespace))
            {
                var qualified = property.GetAttribute("name");
                _ = normalized.Append(qualified[(qualified.IndexOf(':', StringComparison.Ordinal) + 1)..]).Append('=').Append(property.InnerText).Append(';');
            }

            _ = normalized.Append('|');
            await Assert.That(ticket.PageMediaSize!.PageMediaSizeName).IsEqualTo(name);
        }

        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized.ToString())));

        // Captured from genuine WPF 10.0.13: enum order, property local names, and raw micron integers.
        await Assert.That(digest).IsEqualTo("1578B89F888A3FDAA594A27B0C6CE15C12F283B68606CCB3B40A219110B19355");
    }

    /// <summary>Explicit dimensions retain cached identity and round to WPF's integer micron units.</summary>
    /// <param name="width">The width in device-independent pixels.</param>
    /// <param name="height">The height in device-independent pixels.</param>
    /// <param name="named">Whether an explicit standard name accompanies the dimensions.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(96D, 192D, false)]
    [Arguments(96D, 192D, true)]
    [Arguments(1.2345, 2.3456, false)]
    [Arguments(double.NaN, 96D, false)]
    [Arguments(double.PositiveInfinity, 96D, false)]
    [Arguments(double.Epsilon, 96D, false)]
    public async Task PageMediaSizeCachesAndRoundsDimensions(double width, double height, bool named)
    {
        const double PixelsPerInch = 96;
        const double MicronsPerInch = 25_400;
        const double HalfUnit = 0.5;
        var value = named ? new PageMediaSize(PageMediaSizeName.ISOA4, width, height) : new(width, height);
        var ticket = new PrintTicket { PageMediaSize = value };
        await Assert.That(ticket.PageMediaSize).IsSameReferenceAs(value);
        var clone = ticket.Clone();
        await Assert.That(ReferenceEquals(ticket.PageMediaSize, value)).IsFalse();
        await Assert.That(ReferenceEquals(ticket.PageMediaSize, ticket.PageMediaSize)).IsFalse();
        var micronWidth = unchecked((int)(((width / PixelsPerInch) * MicronsPerInch) + HalfUnit));
        var micronHeight = unchecked((int)(((height / PixelsPerInch) * MicronsPerInch) + HalfUnit));
        var paired = micronWidth > 0 && micronHeight > 0;
        await Assert.That(clone.PageMediaSize!.Width).IsEqualTo(paired ? (micronWidth / MicronsPerInch) * PixelsPerInch : null);
        await Assert.That(clone.PageMediaSize.Height).IsEqualTo(paired ? (micronHeight / MicronsPerInch) * PixelsPerInch : null);
        await Assert.That(clone.PageMediaSize.PageMediaSizeName).IsEqualTo(named ? PageMediaSizeName.ISOA4 : PageMediaSizeName.Unknown);
    }

    /// <summary>Private and future media names remain Unknown, while incomplete or malformed dimensions are discarded as a pair.</summary>
    /// <param name="optionName">The qualified media option name.</param>
    /// <param name="width">The raw micron width Value content.</param>
    /// <param name="expectedName">The standard name or Unknown.</param>
    /// <param name="paired">Whether both dimensions remain valid.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("k:ISOA4", "25400", PageMediaSizeName.ISOA4, true)]
    [Arguments("v:ISOA4", "25400", PageMediaSizeName.Unknown, true)]
    [Arguments("k:Future", "25400", PageMediaSizeName.Unknown, true)]
    [Arguments("k:1", "25400", PageMediaSizeName.Unknown, true)]
    [Arguments("k:ISOA4", "invalid", PageMediaSizeName.ISOA4, false)]
    [Arguments("k:ISOA4", "2147483648", PageMediaSizeName.ISOA4, false)]
    [Arguments("k:ISOA4", "<![CDATA[25400]]>", PageMediaSizeName.ISOA4, false)]
    public async Task PageMediaSizeReadsPrivateAndMalformedXml(string optionName, string width, PageMediaSizeName expectedName, bool paired)
    {
        const double ExpectedPixels = 96;
        await using var input = TicketXml($"""
            <psf:Feature name='k:PageMediaSize'><psf:Option name='{optionName}'>
              <psf:ScoredProperty name='k:MediaSizeWidth'><psf:Value>{width}</psf:Value></psf:ScoredProperty>
              <psf:ScoredProperty name='k:MediaSizeHeight'><psf:Value>25400</psf:Value></psf:ScoredProperty>
            </psf:Option></psf:Feature>
            """);
        var ticket = new PrintTicket(input);
        await Assert.That(ticket.PageMediaSize!.PageMediaSizeName).IsEqualTo(expectedName);
        await Assert.That(ticket.PageMediaSize.Width).IsEqualTo(paired ? ExpectedPixels : null);
        await Assert.That(ticket.PageMediaSize.Height).IsEqualTo(paired ? ExpectedPixels : null);
    }

    /// <summary>Invalid sizes are rejected before changing cached identity or notifying.</summary>
    /// <param name="name">The media name.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="parameterName">The WPF exception parameter name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(PageMediaSizeName.ISOA4, 0D, 1D, "value")]
    [Arguments(PageMediaSizeName.ISOA4, 1D, -1D, "value")]
    [Arguments(PageMediaSizeName.ISOA4, double.NegativeInfinity, 1D, "value")]
    [Arguments((PageMediaSizeName)(-1), 1D, 1D, "value.PageMediaSizeName")]
    [Arguments((PageMediaSizeName)171, 1D, 1D, "value.PageMediaSizeName")]
    public async Task PageMediaSizeValidatesAssignments(PageMediaSizeName name, double width, double height, string parameterName)
    {
        var original = new PageMediaSize(PageMediaSizeName.ISOA4);
        var ticket = new PrintTicket { PageMediaSize = original };
        var names = new List<string?>();
        ticket.PropertyChanged += (_, args) => names.Add(args.PropertyName);
        var value = new PageMediaSize(name, width, height);
        var exception = await Assert.That(() => ticket.PageMediaSize = value).Throws<ArgumentOutOfRangeException>();
        await Assert.That(exception!.ParamName).IsEqualTo(parameterName);
        await Assert.That(ticket.PageMediaSize).IsSameReferenceAs(original);
        await Assert.That(names.Count).IsEqualTo(0);
    }

    /// <summary>Custom media uses strict parameter references only when the direct dimension is unspecified.</summary>
    /// <param name="direct">The optional direct width Value content.</param>
    /// <param name="reference">The width parameter reference.</param>
    /// <param name="valid">Whether the width falls back to the standard referenced parameter.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(null, "k:PageMediaSizeMediaSizeWidth", true)]
    [Arguments("invalid", "k:PageMediaSizeMediaSizeWidth", true)]
    [Arguments("-2147483648", "k:PageMediaSizeMediaSizeWidth", true)]
    [Arguments("0", "k:PageMediaSizeMediaSizeWidth", false)]
    [Arguments("-1", "k:PageMediaSizeMediaSizeWidth", false)]
    [Arguments(null, "v:PageMediaSizeMediaSizeWidth", false)]
    [Arguments(null, "k:PageMediaSizeMediaSizeHeight", false)]
    public async Task PageMediaSizeReadsCustomParameterReferences(string? direct, string reference, bool valid)
    {
        const double ExpectedPixels = 96;
        var widthValue = direct is null ? string.Empty : $"<psf:Value>{direct}</psf:Value>";
        await using var input = TicketXml($"""
            <psf:Feature name='k:PageMediaSize'><psf:Option name='k:CustomMediaSize'>
              <psf:ScoredProperty name='k:MediaSizeWidth'>{widthValue}<psf:ParameterRef name='{reference}'/></psf:ScoredProperty>
              <psf:ScoredProperty name='k:MediaSizeHeight'><psf:ParameterRef name='k:PageMediaSizeMediaSizeHeight'/></psf:ScoredProperty>
            </psf:Option></psf:Feature>
            <psf:ParameterInit name='k:PageMediaSizeMediaSizeWidth'><psf:Value>25400</psf:Value></psf:ParameterInit>
            <psf:ParameterInit name='k:PageMediaSizeMediaSizeHeight'><psf:Value>25400</psf:Value></psf:ParameterInit>
            """);
        var ticket = new PrintTicket(input);
        await Assert.That(ticket.PageMediaSize!.PageMediaSizeName).IsEqualTo(PageMediaSizeName.Unknown);
        await Assert.That(ticket.PageMediaSize.Width).IsEqualTo(valid ? ExpectedPixels : null);
        await Assert.That(ticket.PageMediaSize.Height).IsEqualTo(valid ? ExpectedPixels : null);
    }

    /// <summary>Unknown-only is a no-op; standard and null replacements remove public media and parameter duplicates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageMediaSizeReplacementsClearAllPublicSettings()
    {
        await using var input = TicketXml("""
            <psf:Feature name='k:PageMediaSize'><psf:Option name='v:Private'><v:Discard/></psf:Option></psf:Feature>
            <psf:Feature name='k:PageMediaSize'><psf:Option name='k:ISOA4'/></psf:Feature>
            <psf:ParameterInit name='k:PageMediaSizeMediaSizeWidth'><psf:Value>1</psf:Value></psf:ParameterInit>
            <psf:ParameterInit name='k:PageMediaSizeMediaSizeWidth'><psf:Value>2</psf:Value></psf:ParameterInit>
            <psf:ParameterInit name='k:PageMediaSizeMediaSizeHeight'><psf:Value>1</psf:Value></psf:ParameterInit>
            <psf:Feature name='v:PageMediaSize'><v:Keep/></psf:Feature>
            """);
        var ticket = new PrintTicket(input);
        await using var before = ticket.GetXmlStream();
        var names = new List<string?>();
        ticket.PropertyChanged += (_, args) => names.Add(args.PropertyName);
        ticket.PageMediaSize = new(PageMediaSizeName.Unknown);
        await using var unchanged = ticket.GetXmlStream();
        await Assert.That(unchanged.ToArray().SequenceEqual(before.ToArray())).IsTrue();
        ticket.PageMediaSize = new(PageMediaSizeName.ISOA4);
        await using var replaced = ticket.GetXmlStream();
        var document = new XmlDocument();
        document.Load(replaced);
        await Assert.That(document.GetElementsByTagName(ParameterElement, FrameworkNamespace).Count).IsEqualTo(0);
        await Assert.That(document.GetElementsByTagName("Discard", VendorNamespace).Count).IsEqualTo(0);
        ticket.PageMediaSize = null;
        await Assert.That(ticket.PageMediaSize).IsNull();
        await using var cleared = ticket.GetXmlStream();
        document.Load(cleared);
        await Assert.That(document.GetElementsByTagName(FeatureElement, FrameworkNamespace).Count).IsEqualTo(1);
        await Assert.That(document.GetElementsByTagName("Keep", VendorNamespace).Count).IsEqualTo(1);
        await Assert.That(names.SequenceEqual([nameof(PrintTicket.PageMediaSize), nameof(PrintTicket.PageMediaSize), nameof(PrintTicket.PageMediaSize)])).IsTrue();
    }
}
