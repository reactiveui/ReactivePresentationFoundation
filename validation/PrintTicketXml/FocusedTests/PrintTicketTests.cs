// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Printing;
using System.Text;
using System.Xml;

namespace PrintTicketXml.Tests;

/// <summary>Exercises the same XML lifecycle against portable and genuine WPF tickets.</summary>
public sealed partial class PrintTicketTests
{
    /// <summary>The canonical framework namespace.</summary>
    private const string FrameworkNamespace = "http://schemas.microsoft.com/windows/2003/08/printing/printschemaframework";

    /// <summary>The canonical keyword namespace.</summary>
    private const string KeywordNamespace = "http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords";

    /// <summary>The Print Schema feature element name.</summary>
    private const string FeatureElement = "Feature";

    /// <summary>The job input bin schema keyword.</summary>
    private const string JobInputBinFeature = "JobInputBin";

    /// <summary>The framework parameter initializer element.</summary>
    private const string ParameterElement = "ParameterInit";

    /// <summary>The framework value element.</summary>
    private const string ValueElement = "Value";

    /// <summary>The private extension namespace used by test tickets.</summary>
    private const string VendorNamespace = "urn:vendor";

    /// <summary>Resolution setters retain identity until serialization and then expose fresh parsed snapshots.</summary>
    /// <param name="numeric">Whether numeric dimensions are present.</param>
    /// <param name="quality">The optional quality.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, null)]
    [Arguments(true, PageQualitativeResolution.Unknown)]
    [Arguments(true, PageQualitativeResolution.High)]
    [Arguments(false, PageQualitativeResolution.Unknown)]
    [Arguments(false, PageQualitativeResolution.Default)]
    [Arguments(false, PageQualitativeResolution.Draft)]
    [Arguments(false, PageQualitativeResolution.High)]
    [Arguments(false, PageQualitativeResolution.Normal)]
    [Arguments(false, PageQualitativeResolution.Other)]
    public async Task PageResolutionCachesIdentityAndRoundTrips(bool numeric, PageQualitativeResolution? quality)
    {
        const int X = 600;
        const int Y = 1200;
        var numericResolution = quality is null ? new PageResolution(X, Y) : new(X, Y, quality.Value);
        var resolution = numeric ? numericResolution : new(quality!.Value);

        var ticket = new PrintTicket();
        var observed = new List<PageResolution?>();
        var names = new List<string?>();
        ticket.PropertyChanged += (_, args) =>
        {
            observed.Add(ticket.PageResolution);
            names.Add(args.PropertyName);
        };
        ticket.PageResolution = resolution;
        ticket.PageResolution = resolution;
        await Assert.That(ticket.PageResolution).IsSameReferenceAs(resolution);
        await Assert.That(observed[0]).IsSameReferenceAs(resolution);
        await Assert.That(names.SequenceEqual([nameof(PrintTicket.PageResolution), nameof(PrintTicket.PageResolution)])).IsTrue();
        var clone = ticket.Clone();
        var parsed = clone.PageResolution;
        if (!numeric && quality == PageQualitativeResolution.Unknown)
        {
            await Assert.That(parsed).IsNull();
            return;
        }

        await Assert.That(ReferenceEquals(ticket.PageResolution, resolution)).IsFalse();
        await Assert.That(ReferenceEquals(ticket.PageResolution, ticket.PageResolution)).IsFalse();
        await Assert.That(parsed!.X).IsEqualTo(numeric ? X : null);
        await Assert.That(parsed.Y).IsEqualTo(numeric ? Y : null);
        await Assert.That(parsed.QualitativeResolution).IsEqualTo(quality == PageQualitativeResolution.Unknown ? null : quality);
    }

    /// <summary>Invalid dimensions and quality labels are rejected before replacing a cached snapshot or notifying.</summary>
    /// <param name="x">The horizontal component.</param>
    /// <param name="y">The vertical component.</param>
    /// <param name="quality">The quality enum.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 600, PageQualitativeResolution.High)]
    [Arguments(600, 0, PageQualitativeResolution.High)]
    [Arguments(-1, 600, PageQualitativeResolution.High)]
    [Arguments(600, -1, PageQualitativeResolution.High)]
    [Arguments(600, 600, (PageQualitativeResolution)(-1))]
    [Arguments(600, 600, (PageQualitativeResolution)6)]
    public async Task PageResolutionValidatesAssignments(int x, int y, PageQualitativeResolution quality)
    {
        var original = new PageResolution(1, 1);
        var ticket = new PrintTicket { PageResolution = original };
        var names = new List<string?>();
        ticket.PropertyChanged += (_, args) => names.Add(args.PropertyName);
        var value = new PageResolution(x, y, quality);
        var exception = await Assert.That(() => ticket.PageResolution = value).Throws<ArgumentOutOfRangeException>();
        await Assert.That(exception!.ParamName).IsEqualTo(nameof(value));
        await Assert.That(ticket.PageResolution).IsSameReferenceAs(original);
        await Assert.That(names.Count).IsEqualTo(0);
    }

    /// <summary>Resolution XML ignores option names and uses valid paired dimensions or a qualitative QName.</summary>
    /// <param name="x">The raw horizontal Value content, or null for absent.</param>
    /// <param name="y">The raw vertical Value content, or null for absent.</param>
    /// <param name="quality">The raw quality Value content, or null for absent.</param>
    /// <param name="expectedX">The expected horizontal resolution.</param>
    /// <param name="expectedY">The expected vertical resolution.</param>
    /// <param name="expectedQuality">The expected quality.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("600", "1200", null, 600, 1200, null)]
    [Arguments("600", "1200", "k:High", 600, 1200, PageQualitativeResolution.High)]
    [Arguments("600", null, "k:High", null, null, PageQualitativeResolution.High)]
    [Arguments(null, "1200", null, null, null, null)]
    [Arguments("0", "1200", null, null, null, null)]
    [Arguments("invalid", "1200", "k:High", null, null, PageQualitativeResolution.High)]
    [Arguments("2147483648", "1200", null, null, null, null)]
    [Arguments("<![CDATA[600]]>", "1200", null, null, null, null)]
    [Arguments(null, null, "v:High", null, null, PageQualitativeResolution.Unknown)]
    [Arguments(null, null, "k:Future", null, null, PageQualitativeResolution.Unknown)]
    [Arguments(null, null, " k:High ", null, null, PageQualitativeResolution.Unknown)]
    [Arguments(null, null, "<![CDATA[k:High]]>", null, null, null)]
    [Arguments(null, null, "", null, null, null)]
    public async Task PageResolutionReadsPrivateAndMalformedXml(
        string? x,
        string? y,
        string? quality,
        int? expectedX,
        int? expectedY,
        PageQualitativeResolution? expectedQuality)
    {
        var content = ResolutionProperty("ResolutionX", x) + ResolutionProperty("ResolutionY", y) + ResolutionProperty("QualitativeResolution", quality);
        await using var input = TicketXml($"<psf:Feature name='k:PageResolution'><psf:Option name='v:Private'>{content}</psf:Option></psf:Feature>");
        var ticket = new PrintTicket(input);
        var resolution = ticket.PageResolution;
        await Assert.That(resolution?.X).IsEqualTo(expectedX);
        await Assert.That(resolution?.Y).IsEqualTo(expectedY);
        await Assert.That(resolution?.QualitativeResolution).IsEqualTo(expectedQuality);
        await Assert.That(resolution is null).IsEqualTo(expectedX is null && expectedQuality is null);
    }

    /// <summary>Unknown-only resolution does not alter XML, while null and standard replacements clear all public duplicates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageResolutionUnknownPreservesXmlAndReplacementClearsDuplicates()
    {
        const int Resolution = 600;
        await using var input = TicketXml("""
            <psf:Feature name='k:PageResolution'><psf:Option><v:Discard/>
              <psf:ScoredProperty name='k:QualitativeResolution'><psf:Value>v:Private</psf:Value></psf:ScoredProperty>
            </psf:Option></psf:Feature>
            <psf:Feature name='k:PageResolution'><psf:Option/></psf:Feature>
            <psf:Feature name='v:PageResolution'><v:Keep/></psf:Feature>
            """);
        var ticket = new PrintTicket(input);
        await using var before = ticket.GetXmlStream();
        ticket.PageResolution = null;
        ticket.PageResolution = new(PageQualitativeResolution.Unknown);
        await using var unchanged = ticket.GetXmlStream();
        await Assert.That(unchanged.ToArray().SequenceEqual(before.ToArray())).IsTrue();
        await Assert.That(ticket.PageResolution!.QualitativeResolution).IsEqualTo(PageQualitativeResolution.Unknown);
        ticket.PageResolution = new(Resolution, Resolution, PageQualitativeResolution.Unknown);
        ticket.OutputColor = OutputColor.Color;
        ticket.CopyCount = 1;
        await using var replaced = ticket.GetXmlStream();
        var document = new XmlDocument();
        document.Load(replaced);
        await Assert.That(document.DocumentElement!.ChildNodes[1]!.LocalName).IsEqualTo(ParameterElement);
        await Assert.That(document.GetElementsByTagName("Discard", VendorNamespace).Count).IsEqualTo(0);
        await Assert.That(document.GetElementsByTagName("Keep", VendorNamespace).Count).IsEqualTo(1);
        await Assert.That(ticket.PageResolution!.QualitativeResolution).IsNull();
        ticket.PageResolution = null;
        await Assert.That(ticket.PageResolution).IsNull();
        await using var cleared = ticket.GetXmlStream();
        await Assert.That(ticket.PageResolution).IsNull();
    }

    /// <summary>Every standard direction serializes as a nested feature beside the numeric N-up option.</summary>
    /// <param name="direction">The requested logical page order.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(PagesPerSheetDirection.RightBottom)]
    [Arguments(PagesPerSheetDirection.BottomRight)]
    [Arguments(PagesPerSheetDirection.LeftBottom)]
    [Arguments(PagesPerSheetDirection.BottomLeft)]
    [Arguments(PagesPerSheetDirection.RightTop)]
    [Arguments(PagesPerSheetDirection.TopRight)]
    [Arguments(PagesPerSheetDirection.LeftTop)]
    [Arguments(PagesPerSheetDirection.TopLeft)]
    public async Task PagesPerSheetDirectionRoundTripsNestedFeature(PagesPerSheetDirection direction)
    {
        const int Count = 4;
        var ticket = new PrintTicket { PagesPerSheet = Count, PagesPerSheetDirection = direction };
        await Assert.That(ticket.PagesPerSheetDirection).IsEqualTo(direction);
        var clone = ticket.Clone();
        await Assert.That(clone.PagesPerSheet).IsEqualTo(Count);
        await Assert.That(clone.PagesPerSheetDirection).IsEqualTo(direction);
        await using var output = ticket.GetXmlStream();
        var document = new XmlDocument();
        document.Load(output);
        var rootFeature = (XmlElement)document.DocumentElement!.FirstChild!;
        var nested = (XmlElement)rootFeature.GetElementsByTagName(FeatureElement, FrameworkNamespace)[0]!;
        await Assert.That(nested.ParentNode).IsSameReferenceAs(rootFeature);
        await Assert.That(nested.GetAttribute("name")).IsEqualTo("psk:PresentationDirection");
        var option = (XmlElement)nested.FirstChild!;
        await Assert.That(option.GetAttribute("name")).IsEqualTo($"psk:{direction}");
    }

    /// <summary>Immediate numeric changes and deferred direction changes retain WPF's ordering effects.</summary>
    /// <param name="direction">The pending direction assignment.</param>
    /// <param name="count">The subsequent immediate numeric assignment.</param>
    /// <param name="expectedCount">The count after serialization.</param>
    /// <param name="expectedDirection">The direction after serialization.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(null, 4, 4, null)]
    [Arguments(null, null, null, null)]
    [Arguments(PagesPerSheetDirection.RightTop, null, null, PagesPerSheetDirection.RightTop)]
    [Arguments(PagesPerSheetDirection.RightTop, 4, 4, PagesPerSheetDirection.RightTop)]
    [Arguments(PagesPerSheetDirection.Unknown, 4, 4, PagesPerSheetDirection.LeftTop)]
    [Arguments(PagesPerSheetDirection.Unknown, null, null, null)]
    public async Task NUpAssignmentsPreserveImmediateAndDeferredOrdering(
        PagesPerSheetDirection? direction,
        int? count,
        int? expectedCount,
        PagesPerSheetDirection? expectedDirection)
    {
        const int InitialCount = 2;
        var ticket = new PrintTicket { PagesPerSheet = InitialCount, PagesPerSheetDirection = PagesPerSheetDirection.LeftTop };
        await using var persisted = ticket.GetXmlStream();
        var names = new List<string?>();
        ticket.PropertyChanged += (_, args) => names.Add(args.PropertyName);
        ticket.PagesPerSheetDirection = direction;
        ticket.PagesPerSheet = count;
        await Assert.That(ticket.PagesPerSheet).IsEqualTo(count);
        await Assert.That(ticket.PagesPerSheetDirection).IsEqualTo(direction);
        var clone = ticket.Clone();
        await Assert.That(clone.PagesPerSheet).IsEqualTo(expectedCount);
        await Assert.That(clone.PagesPerSheetDirection).IsEqualTo(expectedDirection);
        await Assert.That(names.SequenceEqual([nameof(PrintTicket.PagesPerSheetDirection), nameof(PrintTicket.PagesPerSheet)])).IsTrue();
    }

    /// <summary>Numeric N-up and direction bounds are checked before mutating or notifying.</summary>
    /// <param name="value">The invalid numeric page count.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    [Arguments(int.MinValue)]
    public async Task NUpRejectsInvalidValues(int value)
    {
        const PagesPerSheetDirection AboveRange = (PagesPerSheetDirection)9;
        var ticket = new PrintTicket { PagesPerSheet = 1 };
        var names = new List<string?>();
        ticket.PropertyChanged += (_, args) => names.Add(args.PropertyName);
        await Assert.That(() => ticket.PagesPerSheet = value).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => ticket.PagesPerSheetDirection = (PagesPerSheetDirection)(-1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => ticket.PagesPerSheetDirection = AboveRange).Throws<ArgumentOutOfRangeException>();
        await Assert.That(ticket.PagesPerSheet).IsEqualTo(1);
        await Assert.That(ticket.PagesPerSheetDirection).IsNull();
        await Assert.That(names.Count).IsEqualTo(0);
    }

    /// <summary>Numeric N-up reads only the first standard scored property's first Value text.</summary>
    /// <param name="content">The scored property's child XML.</param>
    /// <param name="expected">The positive page count or null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("", null)]
    [Arguments("<psf:Value/>", null)]
    [Arguments("<psf:Value>0</psf:Value>", null)]
    [Arguments("<psf:Value>-1</psf:Value>", null)]
    [Arguments("<psf:Value>2147483648</psf:Value>", null)]
    [Arguments("<psf:Value>invalid</psf:Value>", null)]
    [Arguments("<psf:Value><![CDATA[4]]></psf:Value>", null)]
    [Arguments("<psf:Value>+004</psf:Value>", 4)]
    [Arguments("<psf:ParameterRef name='k:PageScalingScale'/>", null)]
    public async Task PagesPerSheetReadsScoredIntegerValue(string content, int? expected)
    {
        await using var input = TicketXml($"""
            <psf:Feature name='k:JobNUpAllDocumentsContiguously'><psf:Option>
            <psf:ScoredProperty name='k:PagesPerSheet'>{content}</psf:ScoredProperty></psf:Option></psf:Feature>
            """);
        var ticket = new PrintTicket(input);
        await Assert.That(ticket.PagesPerSheet).IsEqualTo(expected);
    }

    /// <summary>Equal numeric assignments preserve XML; changes preserve nested direction and clear duplicate scored properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PagesPerSheetPreservesEqualXmlAndNestedDirection()
    {
        const int InitialCount = 2;
        const int ChangedCount = 4;
        const int RootFeatures = 3;
        const int KeptExtensions = 2;
        await using var input = TicketXml("""
            <psf:Feature name='k:JobNUpAllDocumentsContiguously'>
              <psf:Option><psf:ScoredProperty name='k:PagesPerSheet'><psf:Value>+002</psf:Value></psf:ScoredProperty>
                <psf:ScoredProperty name='k:PagesPerSheet'><psf:Value>9</psf:Value></psf:ScoredProperty><v:Keep/></psf:Option>
              <psf:Feature name='k:PresentationDirection'><psf:Option name='k:TopRight'/></psf:Feature>
            </psf:Feature>
            <psf:Feature name='k:JobNUpAllDocumentsContiguously'><v:Discard/></psf:Feature>
            <psf:Feature name='v:JobNUpAllDocumentsContiguously'><v:Keep/></psf:Feature>
            """);
        var ticket = new PrintTicket(input);
        await using var before = ticket.GetXmlStream();
        ticket.PagesPerSheet = InitialCount;
        await using var equal = ticket.GetXmlStream();
        await Assert.That(equal.ToArray().SequenceEqual(before.ToArray())).IsTrue();
        ticket.PagesPerSheet = ChangedCount;
        await Assert.That(ticket.PagesPerSheetDirection).IsEqualTo(PagesPerSheetDirection.TopRight);
        await using var changed = ticket.GetXmlStream();
        var document = new XmlDocument();
        document.Load(changed);
        await Assert.That(document.GetElementsByTagName("ScoredProperty", FrameworkNamespace).Count).IsEqualTo(1);
        ticket.PagesPerSheetDirection = null;
        await Assert.That(ticket.PagesPerSheet).IsEqualTo(ChangedCount);
        await using var cleared = ticket.GetXmlStream();
        document.Load(cleared);
        await Assert.That(ticket.PagesPerSheet).IsEqualTo(ChangedCount);
        await Assert.That(document.GetElementsByTagName(FeatureElement, FrameworkNamespace).Count).IsEqualTo(RootFeatures);
        await Assert.That(document.GetElementsByTagName("Keep", VendorNamespace).Count).IsEqualTo(KeptExtensions);
        ticket.PagesPerSheet = null;
        await using var numericCleared = ticket.GetXmlStream();
        document.Load(numericCleared);
        await Assert.That(ticket.PagesPerSheet).IsNull();
        await Assert.That(document.GetElementsByTagName(FeatureElement, FrameworkNamespace).Count).IsEqualTo(1);
        await Assert.That(document.GetElementsByTagName("Keep", VendorNamespace).Count).IsEqualTo(1);
    }

    /// <summary>Scaling uses immediate uniform custom scaling and a root parameter initializer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageScalingFactorWritesReferencedCustomSquareScaling()
    {
        const int Percentage = 125;
        var ticket = new PrintTicket { OutputColor = OutputColor.Color };
        var observed = new List<int?>();
        var names = new List<string?>();
        ticket.PropertyChanged += (_, args) =>
        {
            observed.Add(ticket.PageScalingFactor);
            names.Add(args.PropertyName);
        };
        ticket.PageScalingFactor = Percentage;
        ticket.PageScalingFactor = Percentage;
        await using var output = ticket.GetXmlStream();
        var document = new XmlDocument();
        document.Load(output);
        var feature = (XmlElement)document.DocumentElement!.FirstChild!;
        await Assert.That(feature.GetAttribute("name")).IsEqualTo("psk:PageScaling");
        var option = (XmlElement)feature.FirstChild!;
        await Assert.That(option.GetAttribute("name")).IsEqualTo("psk:CustomSquare");
        var property = (XmlElement)option.FirstChild!;
        await Assert.That(property.GetAttribute("name")).IsEqualTo("psk:Scale");
        var reference = (XmlElement)property.FirstChild!;
        await Assert.That(reference.GetAttribute("name")).IsEqualTo("psk:PageScalingScale");
        await Assert.That(ticket.Clone().PageScalingFactor).IsEqualTo(Percentage);
        ticket.PageScalingFactor = int.MaxValue;
        await Assert.That(ticket.Clone().PageScalingFactor).IsEqualTo(int.MaxValue);
        ticket.PageScalingFactor = null;
        await Assert.That(ticket.Clone().PageScalingFactor).IsNull();
        await Assert.That(observed.SequenceEqual([Percentage, Percentage, int.MaxValue, null])).IsTrue();
        foreach (var name in names)
        {
            await Assert.That(name).IsEqualTo(nameof(PrintTicket.PageScalingFactor));
        }
    }

    /// <summary>Scaling validation rejects nonpositive values without mutating existing XML or notifying.</summary>
    /// <param name="value">The invalid percentage.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    [Arguments(int.MinValue)]
    public async Task PageScalingFactorRejectsNonpositiveValues(int value)
    {
        var ticket = new PrintTicket { PageScalingFactor = 1 };
        var names = new List<string?>();
        ticket.PropertyChanged += (_, args) => names.Add(args.PropertyName);
        await Assert.That(() => ticket.PageScalingFactor = value).Throws<ArgumentOutOfRangeException>();
        await Assert.That(ticket.PageScalingFactor).IsEqualTo(1);
        await Assert.That(names.Count).IsEqualTo(0);
    }

    /// <summary>Only standard CustomSquare and Custom parameter references produce a scale.</summary>
    /// <param name="option">The scaling option.</param>
    /// <param name="property">The scored property.</param>
    /// <param name="reference">The parameter reference.</param>
    /// <param name="value">The referenced parameter's Value content.</param>
    /// <param name="expected">The effective percentage or null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("CustomSquare", "Scale", "PageScalingScale", "125", 125)]
    [Arguments("Custom", "ScaleWidth", "PageScalingScaleWidth", "125", 125)]
    [Arguments("Custom", "ScaleHeight", "PageScalingScaleHeight", "125", null)]
    [Arguments("None", "Scale", "PageScalingScale", "125", null)]
    [Arguments("Future", "Scale", "PageScalingScale", "125", null)]
    [Arguments("CustomSquare", "ScaleWidth", "PageScalingScaleWidth", "125", null)]
    [Arguments("CustomSquare", "Scale", "PageScalingScaleWidth", "125", null)]
    [Arguments("CustomSquare", "Scale", "PageScalingScale", "0", null)]
    [Arguments("CustomSquare", "Scale", "PageScalingScale", "-1", null)]
    [Arguments("CustomSquare", "Scale", "PageScalingScale", "2147483648", null)]
    [Arguments("CustomSquare", "Scale", "PageScalingScale", "invalid", null)]
    [Arguments("CustomSquare", "Scale", "PageScalingScale", "<![CDATA[125]]>", null)]
    public async Task PageScalingFactorReadsReferencedParameters(string option, string property, string reference, string value, int? expected)
    {
        await using var input = TicketXml(
            $"<psf:Feature name='k:PageScaling'><psf:Option name='k:{option}'><psf:ScoredProperty name='k:{property}'>" +
            $"<psf:ParameterRef name='k:{reference}'/></psf:ScoredProperty></psf:Option></psf:Feature>" +
            $"<psf:ParameterInit name='k:{reference}'><psf:Value>{value}</psf:Value></psf:ParameterInit>");
        var ticket = new PrintTicket(input);
        await Assert.That(ticket.PageScalingFactor).IsEqualTo(expected);
    }

    /// <summary>Direct values and missing or private parameter references cannot supply scaling percentages.</summary>
    /// <param name="content">The custom square option's child XML.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("")]
    [Arguments("<psf:ScoredProperty name='k:Scale'><psf:Value>125</psf:Value></psf:ScoredProperty>")]
    [Arguments("<psf:ScoredProperty name='k:Scale'><psf:ParameterRef name='v:PageScalingScale'/></psf:ScoredProperty>")]
    [Arguments("<psf:ScoredProperty name='k:Scale'><psf:ParameterRef/><psf:ParameterRef name='k:PageScalingScale'/></psf:ScoredProperty>")]
    public async Task PageScalingFactorRequiresFirstStandardParameterReference(string content)
    {
        await using var input = TicketXml(
            $"<psf:Feature name='k:PageScaling'><psf:Option name='k:CustomSquare'>{content}</psf:Option></psf:Feature>" +
            "<psf:ParameterInit name='k:PageScalingScale'><psf:Value>125</psf:Value></psf:ParameterInit>");
        var ticket = new PrintTicket(input);
        await Assert.That(ticket.PageScalingFactor).IsNull();
    }

    /// <summary>Replacing scaling removes duplicate features and parameters, including stale width and height settings.</summary>
    /// <param name="assignment">The replacement percentage or null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(null)]
    [Arguments(125)]
    public async Task PageScalingFactorReplacementClearsPriorSettings(int? assignment)
    {
        const int ElementsWithScaling = 2;
        const string ScalingXml = """
            <psf:Feature name='k:PageScaling'><psf:Option name='k:CustomSquare'><v:Discard/><psf:ScoredProperty name='k:Scale'>
            <psf:ParameterRef name='k:PageScalingScale'/></psf:ScoredProperty></psf:Option></psf:Feature>
            <psf:Feature name='k:PageScaling'><v:Discard/></psf:Feature>
            <psf:ParameterInit name='k:PageScalingScale'><psf:Value>125</psf:Value></psf:ParameterInit>
            <psf:ParameterInit name='k:PageScalingScale'><psf:Value>126</psf:Value></psf:ParameterInit>
            <psf:ParameterInit name='k:PageScalingScaleWidth'><psf:Value>50</psf:Value></psf:ParameterInit>
            <psf:ParameterInit name='k:PageScalingScaleHeight'><psf:Value>75</psf:Value></psf:ParameterInit>
            <psf:Feature name='v:PageScaling'><v:Keep/></psf:Feature>
            <psf:ParameterInit name='v:PageScalingScale'><psf:Value>99</psf:Value></psf:ParameterInit>
            """;
        await using var input = TicketXml(ScalingXml);
        var ticket = new PrintTicket(input);
        ticket.PageScalingFactor = assignment;
        await Assert.That(ticket.PageScalingFactor).IsEqualTo(assignment);
        await using var output = ticket.GetXmlStream();
        var document = new XmlDocument();
        document.Load(output);
        await Assert.That(document.GetElementsByTagName("Discard", VendorNamespace).Count).IsEqualTo(0);
        await Assert.That(document.GetElementsByTagName("Keep", VendorNamespace).Count).IsEqualTo(1);
        await Assert.That(document.OuterXml.Contains("k:PageScalingScaleWidth", StringComparison.Ordinal)).IsFalse();
        await Assert.That(document.OuterXml.Contains("k:PageScalingScaleHeight", StringComparison.Ordinal)).IsFalse();
        var expectedElements = assignment.HasValue ? ElementsWithScaling : 1;
        await Assert.That(document.GetElementsByTagName(FeatureElement, FrameworkNamespace).Count).IsEqualTo(expectedElements);
        await Assert.That(document.GetElementsByTagName(ParameterElement, FrameworkNamespace).Count).IsEqualTo(expectedElements);
    }

    /// <summary>Copy count updates happen immediately and notify even when the same value is assigned.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyCountUpdatesImmediatelyWithoutFlushingEnumSettings()
    {
        const int InitialCount = 2;
        var ticket = new PrintTicket { OutputColor = OutputColor.Color };
        var counts = new List<int?>();
        var names = new List<string?>();
        ticket.PropertyChanged += (_, args) =>
        {
            counts.Add(ticket.CopyCount);
            names.Add(args.PropertyName);
        };
        ticket.CopyCount = InitialCount;
        ticket.CopyCount = InitialCount;
        await using var output = ticket.GetXmlStream();
        var document = new XmlDocument();
        document.Load(output);
        await Assert.That(document.DocumentElement!.FirstChild!.LocalName).IsEqualTo(ParameterElement);
        var parameter = (XmlElement)document.GetElementsByTagName(ParameterElement, FrameworkNamespace)[0]!;
        var value = (XmlElement)parameter.FirstChild!;
        await Assert.That(value.InnerText).IsEqualTo("2");
        await Assert.That(value.GetAttribute("type", "http://www.w3.org/2001/XMLSchema-instance")).IsEqualTo("xsd:integer");
        ticket.CopyCount = int.MaxValue;
        await Assert.That(ticket.Clone().CopyCount).IsEqualTo(int.MaxValue);
        ticket.CopyCount = null;
        await Assert.That(ticket.Clone().CopyCount).IsNull();
        await Assert.That(counts.SequenceEqual([InitialCount, InitialCount, int.MaxValue, null])).IsTrue();
        foreach (var name in names)
        {
            await Assert.That(name).IsEqualTo(nameof(PrintTicket.CopyCount));
        }
    }

    /// <summary>Nonpositive counts are rejected without notification or changing the existing count.</summary>
    /// <param name="value">The invalid count.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    [Arguments(int.MinValue)]
    public async Task CopyCountRejectsNonpositiveValues(int value)
    {
        var ticket = new PrintTicket { CopyCount = 1 };
        var names = new List<string?>();
        ticket.PropertyChanged += (_, args) => names.Add(args.PropertyName);
        var exception = await Assert.That(() => ticket.CopyCount = value).Throws<ArgumentOutOfRangeException>();
        await Assert.That(exception!.ParamName).IsEqualTo(nameof(value));
        await Assert.That(ticket.CopyCount).IsEqualTo(1);
        await Assert.That(names.Count).IsEqualTo(0);
    }

    /// <summary>The first Value's first text node is parsed; invalid and nonpositive counts are unspecified.</summary>
    /// <param name="content">The parameter's child XML.</param>
    /// <param name="expected">The resulting count or null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("", null)]
    [Arguments("<psf:Value/>", null)]
    [Arguments("<psf:Value>0</psf:Value>", null)]
    [Arguments("<psf:Value>-1</psf:Value>", null)]
    [Arguments("<psf:Value>2147483648</psf:Value>", null)]
    [Arguments("<psf:Value>invalid</psf:Value>", null)]
    [Arguments("<psf:Value>1.5</psf:Value>", null)]
    [Arguments("<psf:Value><![CDATA[2]]></psf:Value>", null)]
    [Arguments("<psf:Value><!--ignored-->2</psf:Value>", null)]
    [Arguments("<psf:Value> +002 </psf:Value>", 2)]
    [Arguments("<psf:Value>2<v:child/>3</psf:Value>", 2)]
    [Arguments("<psf:Value>invalid</psf:Value><psf:Value>3</psf:Value>", null)]
    [Arguments("<v:Value>9</v:Value><psf:Value>3</psf:Value>", 3)]
    public async Task CopyCountReadsMalformedParameterValues(string content, int? expected)
    {
        await using var input = TicketXml($"<psf:ParameterInit name='k:JobCopiesAllDocuments'>{content}</psf:ParameterInit>");
        var ticket = new PrintTicket(input);
        await Assert.That(ticket.CopyCount).IsEqualTo(expected);
    }

    /// <summary>Equal assignments preserve lexical XML; unequal assignments replace all first-parameter Values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyCountPreservesEqualXmlAndClearsDuplicateParameters()
    {
        const int InitialCount = 2;
        const int ChangedCount = 3;
        await using var input = TicketXml("""
            <psf:ParameterInit name='k:JobCopiesAllDocuments'><v:Keep/><psf:Value>+002</psf:Value><psf:Value>9</psf:Value></psf:ParameterInit>
            <psf:ParameterInit name='k:JobCopiesAllDocuments'><psf:Value>4</psf:Value></psf:ParameterInit>
            <psf:ParameterInit name='v:JobCopiesAllDocuments'><psf:Value>8</psf:Value></psf:ParameterInit>
            """);
        var ticket = new PrintTicket(input);
        await using var before = ticket.GetXmlStream();
        ticket.CopyCount = InitialCount;
        await using var equal = ticket.GetXmlStream();
        await Assert.That(equal.ToArray().SequenceEqual(before.ToArray())).IsTrue();
        ticket.CopyCount = ChangedCount;
        await using var changed = ticket.GetXmlStream();
        var document = new XmlDocument();
        document.Load(changed);
        var first = (XmlElement)document.GetElementsByTagName(ParameterElement, FrameworkNamespace)[0]!;
        await Assert.That(first.GetElementsByTagName(ValueElement, FrameworkNamespace).Count).IsEqualTo(1);
        await Assert.That(first.GetElementsByTagName("Keep", VendorNamespace).Count).IsEqualTo(1);
        await Assert.That(ticket.CopyCount).IsEqualTo(ChangedCount);
        ticket.CopyCount = null;
        await using var cleared = ticket.GetXmlStream();
        document.Load(cleared);
        await Assert.That(document.GetElementsByTagName(ParameterElement, FrameworkNamespace).Count).IsEqualTo(1);
        await Assert.That(ticket.CopyCount).IsNull();
    }

    /// <summary>Every supported standard value round-trips with exact schema keywords and notifications.</summary>
    /// <param name="propertyName">The public property.</param>
    /// <param name="featureName">The Print Schema feature keyword.</param>
    /// <param name="maximum">The last standard enum value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(nameof(PrintTicket.Collation), "DocumentCollate", (int)Collation.Uncollated)]
    [Arguments(nameof(PrintTicket.Duplexing), "JobDuplexAllDocumentsContiguously", (int)Duplexing.TwoSidedLongEdge)]
    [Arguments(nameof(PrintTicket.OutputQuality), "PageOutputQuality", (int)OutputQuality.Text)]
    [Arguments(nameof(PrintTicket.PageBorderless), nameof(PrintTicket.PageBorderless), (int)PageBorderless.None)]
    [Arguments(nameof(PrintTicket.PageMediaType), nameof(PrintTicket.PageMediaType), (int)PageMediaType.None)]
    [Arguments(nameof(PrintTicket.DeviceFontSubstitution), "PageDeviceFontSubstitution", (int)DeviceFontSubstitution.On)]
    [Arguments(nameof(PrintTicket.PageOrder), "JobPageOrder", (int)PageOrder.Reverse)]
    [Arguments(nameof(PrintTicket.PhotoPrintingIntent), "PagePhotoPrintingIntent", (int)PhotoPrintingIntent.PhotoStandard)]
    [Arguments(nameof(PrintTicket.Stapling), "JobStapleAllDocuments", (int)Stapling.None)]
    [Arguments(nameof(PrintTicket.TrueTypeFontMode), "PageTrueTypeFontMode", (int)TrueTypeFontMode.RenderAsBitmap)]
    [Arguments(nameof(PrintTicket.InputBin), JobInputBinFeature, (int)InputBin.Manual)]
    public async Task SimpleEnumSettingsRoundTripAllValues(string propertyName, string featureName, int maximum)
    {
        var (set, get) = EnumAccessors(propertyName);
        var ticket = new PrintTicket();
        var names = new List<string?>();
        ticket.PropertyChanged += (_, args) => names.Add(args.PropertyName);
        await Assert.That(get(ticket)).IsNull();
        for (var value = 1; value <= maximum; value++)
        {
            set(ticket, value);
            await Assert.That(get(ticket)).IsEqualTo(value);
            var clone = ticket.Clone();
            await Assert.That(get(clone)).IsEqualTo(value);
            await using var stream = ticket.GetXmlStream();
            var document = new XmlDocument();
            document.Load(stream);
            var feature = (XmlElement)document.GetElementsByTagName(FeatureElement, FrameworkNamespace)[0]!;
            await Assert.That(feature.GetAttribute("name").EndsWith($":{featureName}", StringComparison.Ordinal)).IsTrue();
            var option = (XmlElement)document.GetElementsByTagName("Option", FrameworkNamespace)[0]!;
            var expectedOption = EnumOptionName(propertyName, value);
            await Assert.That(option.GetAttribute("name").EndsWith($":{expectedOption}", StringComparison.Ordinal)).IsTrue();
        }

        await Assert.That(names.Count).IsEqualTo(maximum);
        foreach (var name in names)
        {
            await Assert.That(name).IsEqualTo(propertyName);
        }

        await Assert.That(() => set(ticket, -1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => set(ticket, maximum + 1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(names.Count).IsEqualTo(maximum);
        set(ticket, 0);
        await Assert.That(get(ticket)).IsEqualTo(0);
        await using var unchanged = ticket.GetXmlStream();
        await Assert.That(get(ticket)).IsEqualTo(maximum);
        set(ticket, null);
        await Assert.That(get(ticket)).IsNull();
        var cleared = ticket.Clone();
        await Assert.That(get(cleared)).IsNull();
        await using var clearedXml = cleared.GetXmlStream();
        var clearedDocument = new XmlDocument();
        clearedDocument.Load(clearedXml);
        await Assert.That(clearedDocument.GetElementsByTagName(FeatureElement, FrameworkNamespace).Count).IsEqualTo(0);
    }

    /// <summary>Assigning the parsed value preserves the existing option's keyword alias.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualEnumAssignmentPreservesOptionAlias()
    {
        await using var input = new MemoryStream("""
            <psf:PrintTicket xmlns:psf='http://schemas.microsoft.com/windows/2003/08/printing/printschemaframework'
                xmlns:first='http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords'
                xmlns:second='http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords' version='1'>
                <psf:Feature name='second:PageOutputColor'><psf:Option name='second:Color'/></psf:Feature>
            </psf:PrintTicket>
            """u8.ToArray());
        var ticket = new PrintTicket(input);
        await using var before = ticket.GetXmlStream();
        ticket.OutputColor = OutputColor.Color;
        await using var after = ticket.GetXmlStream();
        await Assert.That(after.ToArray().SequenceEqual(before.ToArray())).IsTrue();
    }

    /// <summary>Input bin lookup prefers job, then document, then page and stops at Unknown.</summary>
    /// <param name="job">The job option, empty for no option and null for no feature.</param>
    /// <param name="document">The document option or null.</param>
    /// <param name="page">The page option or null.</param>
    /// <param name="expected">The expected effective bin.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Manual", "Cassette", "Tractor", InputBin.Manual)]
    [Arguments(null, "Cassette", "Tractor", InputBin.Cassette)]
    [Arguments(null, null, "Tractor", InputBin.Tractor)]
    [Arguments(null, null, null, null)]
    [Arguments("", "Cassette", "Tractor", InputBin.Cassette)]
    [Arguments("FutureBin", "Cassette", "Tractor", InputBin.Unknown)]
    [Arguments("v:Manual", "Cassette", "Tractor", InputBin.Unknown)]
    public async Task InputBinUsesScopePrecedence(string? job, string? document, string? page, InputBin? expected)
    {
        var content = InputBinFeature(JobInputBinFeature, job) + InputBinFeature("DocumentInputBin", document) + InputBinFeature("PageInputBin", page);
        await using var input = TicketXml(content);
        var ticket = new PrintTicket(input);
        await Assert.That(ticket.InputBin).IsEqualTo(expected);
    }

    /// <summary>Assignments clear all lower scopes; Unknown leaves existing job scope untouched.</summary>
    /// <param name="assignment">The assigned bin or null.</param>
    /// <param name="hasJob">Whether duplicate job features exist initially.</param>
    /// <param name="expected">The effective bin after serialization.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(InputBin.Unknown, true, InputBin.Manual)]
    [Arguments(InputBin.Unknown, false, null)]
    [Arguments(null, true, null)]
    [Arguments(null, false, null)]
    [Arguments(InputBin.Cassette, true, InputBin.Cassette)]
    [Arguments(InputBin.Cassette, false, InputBin.Cassette)]
    public async Task InputBinAssignmentsClearLowerScopes(InputBin? assignment, bool hasJob, InputBin? expected)
    {
        var jobs = hasJob ? InputBinFeature(JobInputBinFeature, "Manual") + InputBinFeature(JobInputBinFeature, "Tractor") : string.Empty;
        var lowerScopes = InputBinFeature("DocumentInputBin", "Cassette") + InputBinFeature("PageInputBin", "Tractor");
        var privateFeature = InputBinFeature("v:JobInputBin", "v:Manual");
        await using var input = TicketXml(jobs + lowerScopes + lowerScopes + privateFeature);
        var ticket = new PrintTicket(input);
        var observed = new List<InputBin?>();
        ticket.PropertyChanged += (_, _) => observed.Add(ticket.InputBin);
        ticket.InputBin = assignment;
        await Assert.That(ticket.InputBin).IsEqualTo(assignment);
        await Assert.That(observed.Count).IsEqualTo(1);
        await Assert.That(observed[0]).IsEqualTo(assignment);
        var clone = ticket.Clone();
        await Assert.That(clone.InputBin).IsEqualTo(expected);
        await using var serialized = ticket.GetXmlStream();
        var document = new XmlDocument();
        document.Load(serialized);
        foreach (XmlElement feature in document.GetElementsByTagName(FeatureElement, FrameworkNamespace))
        {
            var name = feature.GetAttribute("name");
            await Assert.That(name.EndsWith(":DocumentInputBin", StringComparison.Ordinal)).IsFalse();
            await Assert.That(name.EndsWith(":PageInputBin", StringComparison.Ordinal)).IsFalse();
        }

        await Assert.That(document.OuterXml.Contains("v:JobInputBin", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Enum assignments are visible before serialization and survive clone independently.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumSettingsRoundTripAndCloneIndependently()
    {
        var ticket = new PrintTicket();
        await Assert.That(ticket.OutputColor).IsNull();
        await Assert.That(ticket.PageOrientation).IsNull();
        ticket.OutputColor = OutputColor.Monochrome;
        ticket.PageOrientation = PageOrientation.ReverseLandscape;
        await Assert.That(ticket.OutputColor).IsEqualTo(OutputColor.Monochrome);
        var clone = ticket.Clone();
        await Assert.That(clone.OutputColor).IsEqualTo(OutputColor.Monochrome);
        await Assert.That(clone.PageOrientation).IsEqualTo(PageOrientation.ReverseLandscape);
        ticket.OutputColor = null;
        ticket.PageOrientation = null;
        await using var xml = ticket.GetXmlStream();
        var restored = new PrintTicket(xml);
        await Assert.That(restored.OutputColor).IsNull();
        await Assert.That(restored.PageOrientation).IsNull();
        await Assert.That(clone.OutputColor).IsEqualTo(OutputColor.Monochrome);
    }

    /// <summary>Each assignment notifies after updating the cache, including equal and null values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumSettingsNotifyOnEveryValidAssignment()
    {
        const OutputColor InvalidColor = (OutputColor)4;
        const PageOrientation InvalidOrientation = (PageOrientation)5;
        const int ExpectedNotifications = 4;
        var ticket = new PrintTicket();
        var names = new List<string?>();
        var observed = new List<OutputColor?>();
        var senders = new List<object?>();
        ticket.PropertyChanged += (source, args) =>
        {
            senders.Add(source);
            names.Add(args.PropertyName);
            observed.Add(ticket.OutputColor);
        };
        ticket.OutputColor = OutputColor.Color;
        ticket.OutputColor = OutputColor.Color;
        ticket.OutputColor = null;
        ticket.PageOrientation = null;
        await Assert.That(names.SequenceEqual([nameof(PrintTicket.OutputColor), nameof(PrintTicket.OutputColor), nameof(PrintTicket.OutputColor), nameof(PrintTicket.PageOrientation)])).IsTrue();
        await Assert.That(observed.SequenceEqual([OutputColor.Color, OutputColor.Color, null, null])).IsTrue();
        await Assert.That(senders[0]).IsSameReferenceAs(ticket);
        await Assert.That(() => ticket.OutputColor = (OutputColor)(-1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => ticket.OutputColor = InvalidColor).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => ticket.PageOrientation = (PageOrientation)(-1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => ticket.PageOrientation = InvalidOrientation).Throws<ArgumentOutOfRangeException>();
        await Assert.That(names.Count).IsEqualTo(ExpectedNotifications);
    }

    /// <summary>Unknown is temporarily cached and serialization leaves existing XML untouched.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownEnumAssignmentIsDeferredNoOp()
    {
        var ticket = new PrintTicket { OutputColor = OutputColor.Color, PageOrientation = PageOrientation.Portrait };
        await using var original = ticket.GetXmlStream();
        ticket.OutputColor = OutputColor.Unknown;
        ticket.PageOrientation = PageOrientation.Unknown;
        await Assert.That(ticket.OutputColor).IsEqualTo(OutputColor.Unknown);
        await Assert.That(ticket.PageOrientation).IsEqualTo(PageOrientation.Unknown);
        await using var serialized = ticket.GetXmlStream();
        await Assert.That(serialized.ToArray().SequenceEqual(original.ToArray())).IsTrue();
        await Assert.That(ticket.OutputColor).IsEqualTo(OutputColor.Color);
        await Assert.That(ticket.PageOrientation).IsEqualTo(PageOrientation.Portrait);
        ticket.OutputColor = null;
        ticket.OutputColor = OutputColor.Unknown;
        await using var replacement = ticket.GetXmlStream();
        await Assert.That(ticket.OutputColor).IsEqualTo(OutputColor.Color);
    }

    /// <summary>Standard keyword aliases work and edits preserve option properties and private features.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumXmlUpdatesPreserveExtensionsAndRemoveDuplicateFeatures()
    {
        await using var input = new MemoryStream("""
            <psf:PrintTicket xmlns:psf='http://schemas.microsoft.com/windows/2003/08/printing/printschemaframework'
                xmlns:k='http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords' xmlns:v='urn:vendor' version='1'>
            <psf:Feature name='k:PageOutputColor'><psf:Option name='k:Color'><psf:ScoredProperty name='v:Keep'><psf:Value>42</psf:Value></psf:ScoredProperty></psf:Option></psf:Feature>
            <psf:Feature name='k:PageOutputColor'><psf:Option name='k:Grayscale'/></psf:Feature>
            <psf:Feature name='v:PageOutputColor'><psf:Option name='v:Color'/></psf:Feature></psf:PrintTicket>
            """u8.ToArray());
        var ticket = new PrintTicket(input);
        await Assert.That(ticket.OutputColor).IsEqualTo(OutputColor.Color);
        ticket.OutputColor = OutputColor.Monochrome;
        await using var edited = ticket.GetXmlStream();
        var document = new XmlDocument();
        document.Load(edited);
        await Assert.That(document.GetElementsByTagName("ScoredProperty", FrameworkNamespace).Count).IsEqualTo(1);
        await Assert.That(ticket.OutputColor).IsEqualTo(OutputColor.Monochrome);
        ticket.OutputColor = null;
        await using var removed = ticket.GetXmlStream();
        document.Load(removed);
        await Assert.That(document.GetElementsByTagName(FeatureElement, FrameworkNamespace).Count).IsEqualTo(1);
        await Assert.That(ticket.OutputColor).IsNull();
    }

    /// <summary>Missing options are unspecified while unsupported options report Unknown.</summary>
    /// <param name="option">The XML option subtree.</param>
    /// <param name="expected">The expected enum integer, or null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("", null)]
    [Arguments("<psf:Option/>", 0)]
    [Arguments("<psf:Option name='k:FutureColor'/>", 0)]
    [Arguments("<psf:Option name='v:Color'/>", 0)]
    [Arguments("<psf:Option name='k:Grayscale'/>", 2)]
    public async Task EnumXmlReadsMissingAndUnknownOptions(string option, int? expected)
    {
        await using var input = new MemoryStream(Encoding.UTF8.GetBytes(
            $"<psf:PrintTicket xmlns:psf='{FrameworkNamespace}' xmlns:k='{KeywordNamespace}' xmlns:v='urn:vendor' version='1'>" +
            $"<psf:Feature name='k:PageOutputColor'>{option}</psf:Feature></psf:PrintTicket>"));
        var ticket = new PrintTicket(input);
        await Assert.That((int?)ticket.OutputColor).IsEqualTo(expected);
    }

    /// <summary>WPF deliberately resolves Print Schema QNames against the root declarations.</summary>
    /// <param name="feature">The feature subtree with local namespace declarations.</param>
    /// <param name="expected">The expected output color integer, or null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("<psf:Feature xmlns:local='http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords' name='local:PageOutputColor'><psf:Option name='k:Color'/></psf:Feature>", null)]
    [Arguments("<psf:Feature xmlns:k='urn:vendor' name='k:PageOutputColor'><psf:Option name='k:Color'/></psf:Feature>", 1)]
    [Arguments("<psf:Feature name='k:PageOutputColor'><psf:Option xmlns:local='http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords' name='local:Color'/></psf:Feature>", 0)]
    [Arguments("<psf:Feature name='k:PageOutputColor'><psf:Option xmlns:k='urn:vendor' name='k:Color'/></psf:Feature>", 1)]
    public async Task EnumQNameResolutionUsesRootDeclarations(string feature, int? expected)
    {
        await using var input = new MemoryStream(Encoding.UTF8.GetBytes(
            $"<psf:PrintTicket xmlns:psf='{FrameworkNamespace}' xmlns:k='{KeywordNamespace}' version='1'>{feature}</psf:PrintTicket>"));
        var ticket = new PrintTicket(input);
        await Assert.That((int?)ticket.OutputColor).IsEqualTo(expected);
    }

    /// <summary>Even a failed null-stream save flushes cached enum assignments in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullStreamSaveFlushesPendingUnknownSetting()
    {
        var ticket = new PrintTicket { OutputColor = OutputColor.Color };
        await using var persisted = ticket.GetXmlStream();
        ticket.OutputColor = OutputColor.Unknown;
        await Assert.That(() => ticket.SaveTo(null!)).Throws<ArgumentNullException>();
        await Assert.That(ticket.OutputColor).IsEqualTo(OutputColor.Color);
    }

    /// <summary>WPF retains its empty-prefix QName format when keywords use the default namespace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultKeywordNamespaceUsesWpfQNameFormat()
    {
        await using var input = new MemoryStream("""
            <psf:PrintTicket xmlns:psf='http://schemas.microsoft.com/windows/2003/08/printing/printschemaframework'
                xmlns='http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords' version='1'/>
            """u8.ToArray());
        var ticket = new PrintTicket(input) { OutputColor = OutputColor.Color };
        await using var output = ticket.GetXmlStream();
        var document = new XmlDocument();
        document.Load(output);
        var feature = (XmlElement)document.GetElementsByTagName(FeatureElement, FrameworkNamespace)[0]!;
        var option = (XmlElement)document.GetElementsByTagName("Option", FrameworkNamespace)[0]!;
        await Assert.That(feature.GetAttribute("name")).IsEqualTo(":PageOutputColor");
        await Assert.That(option.GetAttribute("name")).IsEqualTo(":Color");
    }

    /// <summary>Empty tickets expose independent writable XML streams at position zero.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task EmptyTicketStreamsAreIndependent()
    {
        var ticket = new PrintTicket();
        await using var first = ticket.GetXmlStream();
        await using var second = ticket.GetXmlStream();
        await Assert.That(first.Position).IsEqualTo(0);
        await Assert.That(first.CanWrite).IsTrue();
        await Assert.That(first.GetBuffer().Length >= first.Length).IsTrue();
        first.SetLength(0);
        await Assert.That(second.Length > 0).IsTrue();
        var document = new XmlDocument();
        document.Load(second);
        await Assert.That(document.DocumentElement!.LocalName).IsEqualTo("PrintTicket");
        await Assert.That(document.DocumentElement.NamespaceURI).IsEqualTo(FrameworkNamespace);
        await Assert.That(document.DocumentElement.GetAttribute("version")).IsEqualTo("1");
    }

    /// <summary>Input streams are consumed and kept open; private XML survives cloning.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task InputAndPrivateXmlSurviveClone()
    {
        const string PrivateXml = "<private xmlns='urn:rpf:test' value='preserved'><child /></private>";
        await using var input = XmlInput("1", PrivateXml);
        var ticket = new PrintTicket(input);
        await Assert.That(input.CanRead).IsTrue();
        await Assert.That(input.Position).IsEqualTo(input.Length);
        var clone = ticket.Clone();
        await Assert.That(ReferenceEquals(ticket, clone)).IsFalse();
        await using var output = clone.GetXmlStream();
        var document = new XmlDocument();
        document.Load(output);
        await Assert.That(document.GetElementsByTagName("private", "urn:rpf:test").Count).IsEqualTo(1);
        await Assert.That(document.DocumentElement!.GetNamespaceOfPrefix("psk0000")).IsEqualTo("http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords");
    }

    /// <summary>Saving starts at the caller position and leaves the stream open and advanced.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task SavePreservesCallerStreamOwnership()
    {
        var ticket = new PrintTicket();
        await using var output = new MemoryStream();
        const byte Sentinel = 42;
        output.WriteByte(Sentinel);
        ticket.SaveTo(output);
        await Assert.That(output.Position).IsEqualTo(output.Length);
        await Assert.That(output.CanWrite).IsTrue();
        await Assert.That(output.ToArray()[0]).IsEqualTo(Sentinel);
        output.Position = 1;
        var restored = new PrintTicket(output);
        await using var xml = restored.GetXmlStream();
        await Assert.That(xml.Length > 0).IsTrue();
    }

    /// <summary>Invalid versions are rejected at construction time.</summary>
    /// <param name="version">The invalid version.</param>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    [Arguments("")]
    [Arguments("0")]
    [Arguments("2")]
    [Arguments("not-a-number")]
    public async Task InvalidVersionsAreRejected(string version)
    {
        await using var input = XmlInput(version, string.Empty);
        await Assert.That(() => new PrintTicket(input)).Throws<FormatException>();
        await Assert.That(input.CanRead).IsTrue();
    }

    /// <summary>Only recognized root children require names; nested validation is deferred.</summary>
    /// <param name="child">The invalid root child.</param>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    [Arguments("<psf:Feature />")]
    [Arguments("<psf:ParameterInit />")]
    [Arguments("<psf:Property />")]
    [Arguments("<psf:Option name='anything' />")]
    public async Task InvalidRootChildrenAreRejected(string child)
    {
        await using var input = XmlInput("1", child);
        await Assert.That(() => new PrintTicket(input)).Throws<FormatException>();
    }

    /// <summary>Malformed nested feature contents are preserved rather than eagerly rejected.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task NestedFeatureValidationIsDeferred()
    {
        await using var input = XmlInput("1.0", "<psf:Feature name='unknown'><psf:Unsupported /></psf:Feature>");
        var ticket = new PrintTicket(input);
        await using var output = ticket.GetXmlStream();
        var document = new XmlDocument();
        document.Load(output);
        await Assert.That(document.GetElementsByTagName("Unsupported", FrameworkNamespace).Count).IsEqualTo(1);
    }

    /// <summary>Parser errors retain the XML exception as their cause.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task MalformedXmlIsWrapped()
    {
        await using var input = new MemoryStream("<broken>"u8.ToArray());
        var exception = await Assert.That(() => new PrintTicket(input)).Throws<FormatException>();
        await Assert.That(exception!.InnerException).IsTypeOf<XmlException>();
    }

    /// <summary>Both stream methods validate their null argument.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task NullStreamsAreRejected()
    {
        await Assert.That(static () => new PrintTicket(null!)).Throws<ArgumentNullException>();
        var ticket = new PrintTicket();
        await Assert.That(() => ticket.SaveTo(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Creates a resolution scored property, optionally omitting it entirely.</summary>
    /// <param name="name">The standard scored property name.</param>
    /// <param name="content">The raw Value content or null.</param>
    /// <returns>The scored property XML.</returns>
    private static string ResolutionProperty(string name, string? content) => content is null
        ? string.Empty
        : $"<psf:ScoredProperty name='k:{name}'><psf:Value>{content}</psf:Value></psf:ScoredProperty>";

    /// <summary>Creates a root with standard and private keyword namespace declarations.</summary>
    /// <param name="content">The feature subtrees.</param>
    /// <returns>The input XML stream.</returns>
    private static MemoryStream TicketXml(string content) => new(Encoding.UTF8.GetBytes(
        $"<psf:PrintTicket xmlns:psf='{FrameworkNamespace}' xmlns:k='{KeywordNamespace}' xmlns:v='urn:vendor' version='1'>{content}</psf:PrintTicket>"));

    /// <summary>Creates a scoped input bin feature with an optional option.</summary>
    /// <param name="scope">The scope keyword, optionally privately qualified.</param>
    /// <param name="option">The option, null for no feature and empty for no option.</param>
    /// <returns>The feature subtree.</returns>
    private static string InputBinFeature(string scope, string? option)
    {
        if (option is null)
        {
            return string.Empty;
        }

        var featureName = scope.Contains(':', StringComparison.Ordinal) ? scope : $"k:{scope}";
        var optionName = option.Contains(':', StringComparison.Ordinal) ? option : $"k:{option}";
        var optionXml = option.Length == 0 ? string.Empty : $"<psf:Option name='{optionName}'/>";
        return $"<psf:Feature name='{featureName}'>{optionXml}</psf:Feature>";
    }

    /// <summary>Gets explicitly typed accessors without reflection so the test also works under Native AOT.</summary>
    /// <param name="propertyName">The supported property.</param>
    /// <returns>The integer-based setter and getter.</returns>
    private static (Action<PrintTicket, int?> Set, Func<PrintTicket, int?> Get) EnumAccessors(string propertyName) => propertyName switch
    {
        nameof(PrintTicket.Collation) => (static (ticket, value) => ticket.Collation = (Collation?)value, static ticket => (int?)ticket.Collation),
        nameof(PrintTicket.DeviceFontSubstitution) =>
            (static (ticket, value) => ticket.DeviceFontSubstitution = (DeviceFontSubstitution?)value, static ticket => (int?)ticket.DeviceFontSubstitution),
        nameof(PrintTicket.Duplexing) => (static (ticket, value) => ticket.Duplexing = (Duplexing?)value, static ticket => (int?)ticket.Duplexing),
        nameof(PrintTicket.InputBin) => (static (ticket, value) => ticket.InputBin = (InputBin?)value, static ticket => (int?)ticket.InputBin),
        nameof(PrintTicket.OutputQuality) => (static (ticket, value) => ticket.OutputQuality = (OutputQuality?)value, static ticket => (int?)ticket.OutputQuality),
        nameof(PrintTicket.PageBorderless) => (static (ticket, value) => ticket.PageBorderless = (PageBorderless?)value, static ticket => (int?)ticket.PageBorderless),
        nameof(PrintTicket.PageMediaType) => (static (ticket, value) => ticket.PageMediaType = (PageMediaType?)value, static ticket => (int?)ticket.PageMediaType),
        nameof(PrintTicket.PageOrder) => (static (ticket, value) => ticket.PageOrder = (PageOrder?)value, static ticket => (int?)ticket.PageOrder),
        nameof(PrintTicket.PhotoPrintingIntent) =>
            (static (ticket, value) => ticket.PhotoPrintingIntent = (PhotoPrintingIntent?)value, static ticket => (int?)ticket.PhotoPrintingIntent),
        nameof(PrintTicket.Stapling) => (static (ticket, value) => ticket.Stapling = (Stapling?)value, static ticket => (int?)ticket.Stapling),
        nameof(PrintTicket.TrueTypeFontMode) =>
            (static (ticket, value) => ticket.TrueTypeFontMode = (TrueTypeFontMode?)value, static ticket => (int?)ticket.TrueTypeFontMode),
        _ => throw new ArgumentOutOfRangeException(nameof(propertyName)),
    };

    /// <summary>Gets the public enum spelling used by the Print Schema's standard option.</summary>
    /// <param name="propertyName">The supported property.</param>
    /// <param name="value">The standard enum value.</param>
    /// <returns>The expected schema option name.</returns>
    private static string EnumOptionName(string propertyName, int value) => propertyName switch
    {
        nameof(PrintTicket.Collation) => ((Collation)value).ToString(),
        nameof(PrintTicket.DeviceFontSubstitution) => ((DeviceFontSubstitution)value).ToString(),
        nameof(PrintTicket.Duplexing) => ((Duplexing)value).ToString(),
        nameof(PrintTicket.InputBin) => ((InputBin)value).ToString(),
        nameof(PrintTicket.OutputQuality) => ((OutputQuality)value).ToString(),
        nameof(PrintTicket.PageBorderless) => ((PageBorderless)value).ToString(),
        nameof(PrintTicket.PageMediaType) => ((PageMediaType)value).ToString(),
        nameof(PrintTicket.PageOrder) => ((PageOrder)value).ToString(),
        nameof(PrintTicket.PhotoPrintingIntent) => ((PhotoPrintingIntent)value).ToString(),
        nameof(PrintTicket.Stapling) => ((Stapling)value).ToString(),
        nameof(PrintTicket.TrueTypeFontMode) => ((TrueTypeFontMode)value).ToString(),
        _ => throw new ArgumentOutOfRangeException(nameof(propertyName)),
    };

    /// <summary>Creates a ticket document for a version and root content.</summary>
    /// <param name="version">The schema version.</param>
    /// <param name="content">The XML root content.</param>
    /// <returns>The input stream.</returns>
    private static MemoryStream XmlInput(string version, string content) =>
        new(Encoding.UTF8.GetBytes($"<psf:PrintTicket xmlns:psf='{FrameworkNamespace}' version='{version}'>{content}</psf:PrintTicket>"));
}
