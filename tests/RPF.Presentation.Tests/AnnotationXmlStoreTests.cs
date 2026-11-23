// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Checks that the XML store keeps the document it loaded and answers locator queries as the XPath query of WPF does, on fixtures in the format of WPF.</summary>
public sealed class AnnotationXmlStoreTests
{
    /// <summary>The core schema namespace of annotations.</summary>
    private const string CoreNamespace = "http://schemas.microsoft.com/windows/annotations/2003/11/core";

    /// <summary>The base schema namespace of annotations.</summary>
    private const string BaseNamespace = "http://schemas.microsoft.com/windows/annotations/2003/11/base";

    /// <summary>The namespace of the application elements in the fixtures.</summary>
    private const string AppNamespace = "urn:annotation-tests:app";

    /// <summary>The namespace of the elements that nobody registered.</summary>
    private const string OtherNamespace = "urn:annotation-tests:other";

    /// <summary>The name of the character range part type.</summary>
    private const string CharacterRangeName = "CharacterRange";

    /// <summary>The name of the data id part type.</summary>
    private const string DataIdName = "DataId";

    /// <summary>The name of the data id item.</summary>
    private const string ValueName = "Value";

    /// <summary>The value of the data id of the flow document.</summary>
    private const string FlowDocumentId = "FlowDocument";

    /// <summary>The name of the highlight type and of its cargo.</summary>
    private const string HighlightName = "Highlight";

    /// <summary>The author of the second annotation.</summary>
    private const string GraceName = "Grace";

    /// <summary>The text of a part of an application namespace, which a query skips.</summary>
    private const string SkippedPart = "<app:Middle><anc:Item Name=\"Kind\" Value=\"skipped\" /></app:Middle>";

    /// <summary>The number of authors of the second annotation after one is added.</summary>
    private const int TwoAuthors = 2;

    /// <summary>The creation time of the annotation of the text test, without the offset that follows it.</summary>
    private const string WrittenTime = "2020-05-06T07:08:09";

    /// <summary>The index of the first annotation element in the root of the fixture, after the comment and the settings.</summary>
    private const int FirstAnnotationIndex = 2;

    /// <summary>The number of annotations of the fixture.</summary>
    private const int FourAnnotations = 4;

    /// <summary>A value that is not a member of the annotation action.</summary>
    private const int Undefined = 77;

    /// <summary>The identifier of the first annotation of the fixture.</summary>
    private static readonly Guid FirstId = Guid.Parse("3f2b1c3e-8c7a-4e55-9b8e-0d8f2a6c1e11");

    /// <summary>The identifier of the second annotation of the fixture.</summary>
    private static readonly Guid SecondId = Guid.Parse("3f2b1c3e-8c7a-4e55-9b8e-0d8f2a6c1e22");

    /// <summary>The identifier of the third annotation of the fixture.</summary>
    private static readonly Guid ThirdId = Guid.Parse("3f2b1c3e-8c7a-4e55-9b8e-0d8f2a6c1e33");

    /// <summary>The identifier of the fourth annotation of the fixture.</summary>
    private static readonly Guid FourthId = Guid.Parse("3f2b1c3e-8c7a-4e55-9b8e-0d8f2a6c1e44");

    /// <summary>A store that has content of a namespace that is marked ignorable and that nobody registered.</summary>
    private static readonly byte[] IgnorableXml =
        """
        <anc:Annotations xmlns:anc="http://schemas.microsoft.com/windows/annotations/2003/11/core"
         xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006" xmlns:x="urn:annotation-tests:other" mc:Ignorable="x">
         <x:Extra Level="1" /></anc:Annotations>
        """u8.ToArray();

    /// <summary>Annotations that are not changed are written back as they were, and the content around them stays in place.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task UnchangedAnnotationsAndSurroundingContentAreWrittenBackInPlace()
    {
        var before = Parse(Fixture());
        await using var stream = Stream(Fixture());
        using (var store = new XmlStreamStore(stream, KnownApp()))
        {
            store.AddAnnotation(new(new("Note", BaseNamespace)));
            store.Flush();
        }

        var after = Parse(stream.ToArray());
        var root = after.DocumentElement!;

        await Assert.That(root.ChildNodes[0]!.NodeType).IsEqualTo(XmlNodeType.Comment);
        await Assert.That(root.ChildNodes[1]!.OuterXml).IsEqualTo(before.DocumentElement!.ChildNodes[1]!.OuterXml);
        for (var i = FirstAnnotationIndex; i < before.DocumentElement.ChildNodes.Count; i++)
        {
            await Assert.That(root.ChildNodes[i]!.OuterXml).IsEqualTo(before.DocumentElement.ChildNodes[i]!.OuterXml);
        }

        await Assert.That(root.ChildNodes.Count).IsEqualTo(before.DocumentElement.ChildNodes.Count + 1);
        await Assert.That(root.LastChild!.LocalName).IsEqualTo("Annotation");
    }

    /// <summary>A changed annotation is written in the place of its old element, the others keep their place and text.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ChangedAnnotationReplacesItsElementInPlace()
    {
        var before = Parse(Fixture());
        await using var stream = Stream(Fixture());
        using (var store = new XmlStreamStore(stream, KnownApp()))
        {
            store.GetAnnotation(SecondId)!.Authors.Add(GraceName);
            store.Flush();
        }

        var after = Parse(stream.ToArray());
        var ids = AnnotationIds(after);
        var second = (XmlElement)after.DocumentElement!.SelectSingleNode($"*[@Id='{SecondId}']")!;

        await Assert.That(ids).IsEquivalentTo([FirstId, SecondId, ThirdId, FourthId]);
        await Assert.That(second.SelectNodes("*[local-name()='Authors']/*")!.Count).IsEqualTo(TwoAuthors);
        await Assert.That(after.DocumentElement.SelectSingleNode($"*[@Id='{FirstId}']")!.OuterXml).IsEqualTo(before.DocumentElement!.SelectSingleNode($"*[@Id='{FirstId}']")!.OuterXml);
        await Assert.That(after.DocumentElement.SelectSingleNode($"*[@Id='{ThirdId}']")!.OuterXml).IsEqualTo(before.DocumentElement.SelectSingleNode($"*[@Id='{ThirdId}']")!.OuterXml);
    }

    /// <summary>Unknown XML in the content of a resource of a changed annotation is written back with the resource.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ResourceContentOfAChangedAnnotationSurvives()
    {
        await using var stream = Stream(Fixture());
        using (var store = new XmlStreamStore(stream, KnownApp()))
        {
            store.GetAnnotation(FirstId)!.Authors.Add(GraceName);
            store.Flush();
        }

        var after = Parse(stream.ToArray());
        var extra = (XmlElement)after.DocumentElement!.SelectSingleNode($"*[@Id='{FirstId}']/*[local-name()='Cargos']/*/*[local-name()='Extra']")!;

        await Assert.That(extra.NamespaceURI).IsEqualTo(AppNamespace);
        await Assert.That(extra.GetAttribute("Level")).IsEqualTo("3");
        await Assert.That(extra.FirstChild!.LocalName).IsEqualTo("Inner");
    }

    /// <summary>A deleted annotation leaves the document at once; the rest of the document stays.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DeletedAnnotationIsRemovedAndTheRestStays()
    {
        await using var stream = Stream(Fixture());
        using (var store = new XmlStreamStore(stream, KnownApp()))
        {
            var deleted = store.DeleteAnnotation(ThirdId);
            store.Flush();

            await Assert.That(deleted!.Id).IsEqualTo(ThirdId);
        }

        var after = Parse(stream.ToArray());

        await Assert.That(AnnotationIds(after)).IsEquivalentTo([FirstId, SecondId, FourthId]);
        await Assert.That(after.DocumentElement!.ChildNodes[0]!.NodeType).IsEqualTo(XmlNodeType.Comment);
        await Assert.That(after.DocumentElement.ChildNodes[1]!.LocalName).IsEqualTo("Settings");
    }

    /// <summary>Content of a namespace that is marked ignorable and not known is dropped by the compatibility reader and reported, as in WPF.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task IgnorableContentIsReportedAndDropped()
    {
        await using var stream = Stream(IgnorableXml);
        using (var store = new XmlStreamStore(stream))
        {
            store.AddAnnotation(new(new("Note", BaseNamespace)));
            store.Flush();

            await Assert.That(store.IgnoredNamespaces.Count).IsEqualTo(1);
            await Assert.That(store.IgnoredNamespaces[0].ToString()).IsEqualTo(OtherNamespace);
        }

        var after = Parse(stream.ToArray());

        await Assert.That(after.DocumentElement!.SelectNodes("*[local-name()='Extra']")!.Count).IsEqualTo(0);
        await Assert.That(after.DocumentElement.SelectNodes("*[local-name()='Annotation']")!.Count).IsEqualTo(1);
    }

    /// <summary>Annotation elements that a store writes carry the prefixes, the type name and the times of WPF, and no namespace declaration of their own.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task WrittenAnnotationHasTheTextOfWpf()
    {
        var created = new DateTime(2020, 5, 6, 7, 8, 9, DateTimeKind.Unspecified);
        Annotation annotation = new(new(HighlightName, BaseNamespace), FirstId, created, created);
        annotation.Authors.Add("Ada");
        await using MemoryStream stream = new();
        using (var store = new XmlStreamStore(stream))
        {
            store.AddAnnotation(annotation);
            store.Flush();
        }

        var text = Encoding.UTF8.GetString(stream.ToArray());
        var createdText = Parse(stream.ToArray()).DocumentElement!.FirstChild!.Attributes!["CreationTime"]!.Value;

        await Assert.That(text).Contains($"<anc:Annotations xmlns:anc=\"{CoreNamespace}\" xmlns:anb=\"{BaseNamespace}\">");
        await Assert.That(text).Contains($"<anc:Annotation Id=\"{FirstId}\" CreationTime=\"{WrittenTime}");
        await Assert.That(createdText).StartsWith(WrittenTime);
        await Assert.That(createdText.Length).IsGreaterThan(WrittenTime.Length);
        await Assert.That(text).Contains("<anc:Authors><anb:StringAuthor>Ada</anb:StringAuthor></anc:Authors>");
        await Assert.That(text).DoesNotContain($"xmlns:anc=\"{CoreNamespace}\" Id=");
    }

    /// <summary>A query finds the annotations whose anchor locators start with the parts of the query locator, also in a locator group, never in cargo.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task QueryFindsLocatorsThatStartWithTheQueryParts()
    {
        using var store = Open();

        var byDataId = store.GetAnnotations(Locator(DataId(FlowDocumentId)));
        var byRange = store.GetAnnotations(Locator(Range("5,12")));
        var byBoth = store.GetAnnotations(Locator(DataId(FlowDocumentId), Range("5,12")));

        await Assert.That(Ids(byDataId)).IsEquivalentTo([FirstId, SecondId, FourthId]);
        await Assert.That(byRange.Count).IsEqualTo(0);
        await Assert.That(Ids(byBoth)).IsEquivalentTo([FirstId, FourthId]);
    }

    /// <summary>The parts of a query must follow each other in the stored locator, but need not be adjacent: the XPath query uses following siblings.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task QueryPartsNeedNotBeAdjacent()
    {
        using var store = Open();

        var found = store.GetAnnotations(Locator(DataId(FlowDocumentId), Range("5,12")));
        var reversed = store.GetAnnotations(Locator(Range("5,12"), DataId(FlowDocumentId)));

        await Assert.That(Ids(found)).Contains(FourthId);
        await Assert.That(reversed.Count).IsEqualTo(0);
    }

    /// <summary>A query part that asks for overlaps matches a stored range that starts inside the query range or starts before it and reaches it.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task QueryWithOverlapsMatchesStoredRanges()
    {
        using var store = Open();

        var inside = store.GetAnnotations(Locator(DataId(FlowDocumentId), Range("10,20", includeOverlaps: true)));
        var around = store.GetAnnotations(Locator(DataId(FlowDocumentId), Range("35,36", includeOverlaps: true)));
        var after = store.GetAnnotations(Locator(DataId(FlowDocumentId), Range("100,200", includeOverlaps: true)));

        await Assert.That(Ids(inside)).IsEquivalentTo([FirstId, FourthId]);
        await Assert.That(Ids(around)).IsEquivalentTo([SecondId]);
        await Assert.That(after.Count).IsEqualTo(0);
    }

    /// <summary>An annotation that was handed out is found again by a query, merged with the ones that only the stored XML has, each once.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task QueryMergesHandedOutAndStoredAnnotationsOnce()
    {
        using var store = Open();
        var first = store.GetAnnotation(FirstId)!;
        Annotation added = new(new(HighlightName, BaseNamespace));
        AnnotationResource anchor = new();
        anchor.ContentLocators.Add(Locator(DataId(FlowDocumentId)));
        added.Anchors.Add(anchor);
        store.AddAnnotation(added);

        var found = store.GetAnnotations(Locator(DataId(FlowDocumentId)));

        HashSet<Guid> distinct = [.. Ids(found)];

        await Assert.That(found.Count).IsEqualTo(distinct.Count);
        await Assert.That(Ids(found)).IsEquivalentTo([FirstId, SecondId, FourthId, added.Id]);
        await Assert.That(found).Contains(first);
    }

    /// <summary>The stored XML decides which annotations the query finds until the store is flushed: a handed out annotation that changed still matches its old XML.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task QueryUsesTheStoredXmlOfAChangedAnnotationUntilFlush()
    {
        using var store = Open();
        var first = store.GetAnnotation(FirstId)!;
        first.Anchors.Clear();

        var before = store.GetAnnotations(Locator(DataId(FlowDocumentId), Range("5,12")));
        store.Flush();
        var after = store.GetAnnotations(Locator(DataId(FlowDocumentId), Range("5,12")));

        await Assert.That(Ids(before)).Contains(FirstId);
        await Assert.That(Ids(after)).DoesNotContain(FirstId);
    }

    /// <summary>The identity of an annotation read twice is the same instance, and an annotation that is added twice is rejected.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task OneInstanceIsHandedOutForEachAnnotation()
    {
        using var store = Open();
        var first = store.GetAnnotation(FirstId);
        var again = store.GetAnnotation(FirstId);
        var all = store.GetAnnotations();

        await Assert.That(again).IsSameReferenceAs(first);
        await Assert.That(all.Count).IsEqualTo(FourAnnotations);
        await Assert.That(all).Contains(first!);
        await Assert.That(() => store.AddAnnotation(new(new("Note", BaseNamespace), SecondId, DateTime.UnixEpoch, DateTime.UnixEpoch))).Throws<ArgumentException>();
    }

    /// <summary>The event arguments of a change need an annotation and a defined action.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ChangeEventArgumentsAreValidated()
    {
        Annotation annotation = new(new("Note", BaseNamespace));
        const AnnotationAction undefined = (AnnotationAction)Undefined;

        await Assert.That(static () => new AnnotationAuthorChangedEventArgs(null!, AnnotationAction.Added, "a")).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => new AnnotationAuthorChangedEventArgs(annotation, undefined, "a")).ThrowsExactly<InvalidEnumArgumentException>();
        await Assert.That(static () => new AnnotationResourceChangedEventArgs(null!, AnnotationAction.Added, new())).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => new AnnotationResourceChangedEventArgs(annotation, undefined, new())).ThrowsExactly<InvalidEnumArgumentException>();
        await Assert.That(new AnnotationResourceChangedEventArgs(annotation, AnnotationAction.Modified, new()).Action).IsEqualTo(AnnotationAction.Modified);
    }

    /// <summary>The hash code of a part is its identity hash code, so equal parts do not share one, as in WPF.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PartHashCodeIsTheIdentityHashCode()
    {
        var first = DataId(FlowDocumentId);
        var second = DataId(FlowDocumentId);

        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(first));
        await Assert.That(first.GetHashCode()).IsEqualTo(first.GetHashCode());
    }

    /// <summary>Creates the stream of the fixture.</summary>
    /// <param name="bytes">The bytes of the XML.</param>
    /// <returns>A growable stream positioned at its start.</returns>
    private static MemoryStream Stream(byte[] bytes)
    {
        MemoryStream stream = new();
        stream.Write(bytes);
        stream.Position = 0;
        return stream;
    }

    /// <summary>Gets the known namespaces of the fixture.</summary>
    /// <returns>The dictionary for the store.</returns>
    private static Dictionary<Uri, IList<Uri>> KnownApp() => new() { [new(AppNamespace)] = [] };

    /// <summary>Parses bytes as an XML document.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The document.</returns>
    private static XmlDocument Parse(byte[] bytes)
    {
        XmlDocument document = new() { PreserveWhitespace = false };
        using MemoryStream stream = new(bytes);
        document.Load(stream);
        return document;
    }

    /// <summary>Gets the identifiers of the annotation elements of a document in document order.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The identifiers.</returns>
    private static List<Guid> AnnotationIds(XmlDocument document)
    {
        List<Guid> ids = [];
        foreach (XmlNode node in document.DocumentElement!.ChildNodes)
        {
            if (node is XmlElement { LocalName: "Annotation" } element)
            {
                ids.Add(Guid.Parse(element.GetAttribute("Id")));
            }
        }

        return ids;
    }

    /// <summary>Gets the identifiers of annotations.</summary>
    /// <param name="annotations">The annotations.</param>
    /// <returns>The identifiers.</returns>
    private static List<Guid> Ids(IList<Annotation> annotations)
    {
        List<Guid> ids = [];
        foreach (var annotation in annotations)
        {
            ids.Add(annotation.Id);
        }

        return ids;
    }

    /// <summary>Creates a data id part.</summary>
    /// <param name="value">The data id.</param>
    /// <returns>The part.</returns>
    private static ContentLocatorPart DataId(string value)
    {
        ContentLocatorPart part = new(new(DataIdName, BaseNamespace));
        part.NameValuePairs.Add(ValueName, value);
        return part;
    }

    /// <summary>Creates a character range part with one segment.</summary>
    /// <param name="segment">The segment, as start and end.</param>
    /// <param name="includeOverlaps">Whether the part asks for overlapping ranges.</param>
    /// <returns>The part.</returns>
    private static ContentLocatorPart Range(string segment, bool includeOverlaps = false)
    {
        ContentLocatorPart part = new(new(CharacterRangeName, BaseNamespace));
        part.NameValuePairs.Add("Segment0", segment);
        part.NameValuePairs.Add("Count", "1");
        if (includeOverlaps)
        {
            part.NameValuePairs.Add("IncludeOverlaps", bool.TrueString);
        }

        return part;
    }

    /// <summary>Creates a locator.</summary>
    /// <param name="parts">The parts.</param>
    /// <returns>The locator.</returns>
    private static ContentLocator Locator(params ContentLocatorPart[] parts)
    {
        ContentLocator locator = new();
        foreach (var part in parts)
        {
            locator.Parts.Add(part);
        }

        return locator;
    }

    /// <summary>Opens a store on the fixture.</summary>
    /// <returns>The store.</returns>
    private static XmlStreamStore Open() => new(Stream(Fixture()), KnownApp());

    /// <summary>Gets the fixture, which is written the way WPF writes a store, with a comment and an application element of a known namespace in the root.</summary>
    /// <returns>The UTF-8 bytes of the XML.</returns>
    private static byte[] Fixture()
    {
        StringBuilder text = new();
        _ = text.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        _ = text.Append(CultureInfo.InvariantCulture, $"<anc:Annotations xmlns:anc=\"{CoreNamespace}\" xmlns:anb=\"{BaseNamespace}\" xmlns:app=\"{AppNamespace}\">");
        _ = text.Append("<!--kept in place--><app:Settings Mode=\"fast\" />\n");
        _ = text.Append(Annotated(FirstId, HighlightName, "Ada", FirstAnchors(), FirstCargos()));
        _ = text.Append(Annotated(SecondId, "TextStickyNote", GraceName, GroupAnchors(), string.Empty));
        _ = text.Append(Annotated(ThirdId, HighlightName, null, Resource("03", LocatorXml(DataIdPart("Third"))), CargoLocator()));
        _ = text.Append(Annotated(FourthId, HighlightName, null, Resource("04", LocatorXml($"{DataIdPart(FlowDocumentId)}{SkippedPart}{RangePart("5,12")}")), string.Empty));
        _ = text.Append("</anc:Annotations>");
        return Encoding.UTF8.GetBytes(text.ToString());
    }

    /// <summary>Gets the text of an annotation element, with its own line.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="type">The local name of the type, in the base namespace.</param>
    /// <param name="author">The author, or null for none.</param>
    /// <param name="anchors">The resources of the anchors.</param>
    /// <param name="cargos">The resources of the cargos, or nothing.</param>
    /// <returns>The XML.</returns>
    private static string Annotated(Guid id, string type, string? author, string anchors, string cargos)
    {
        const string times = "CreationTime=\"2020-05-06T07:08:09.0000000+00:00\" LastModificationTime=\"2020-05-06T07:08:10.0000000+00:00\"";
        var authors = author is null ? string.Empty : $"<anc:Authors><anb:StringAuthor>{author}</anb:StringAuthor></anc:Authors>";
        var cargo = cargos.Length == 0 ? string.Empty : $"<anc:Cargos>{cargos}</anc:Cargos>";
        return $"<anc:Annotation Id=\"{id}\" {times} Type=\"anb:{type}\">{authors}<anc:Anchors>{anchors}</anc:Anchors>{cargo}</anc:Annotation>\n";
    }

    /// <summary>Gets the text of a resource element.</summary>
    /// <param name="number">The last digits of the identifier.</param>
    /// <param name="content">The content of the resource.</param>
    /// <returns>The XML.</returns>
    private static string Resource(string number, string content) => $"<anc:Resource Id=\"8d9f2a6c-1e11-4f2b-9c3e-3f2b1c3e8c{number}\">{content}</anc:Resource>";

    /// <summary>Gets the text of a locator element.</summary>
    /// <param name="parts">The text of the parts.</param>
    /// <returns>The XML.</returns>
    private static string LocatorXml(string parts) => $"<anc:ContentLocator>{parts}</anc:ContentLocator>";

    /// <summary>Gets the text of a data id part.</summary>
    /// <param name="value">The data id.</param>
    /// <returns>The XML.</returns>
    private static string DataIdPart(string value) => $"<anb:DataId><anc:Item Name=\"Value\" Value=\"{value}\" /></anb:DataId>";

    /// <summary>Gets the text of a character range part with one segment.</summary>
    /// <param name="segment">The segment.</param>
    /// <returns>The XML.</returns>
    private static string RangePart(string segment) =>
        $"<anb:CharacterRange><anc:Item Name=\"Segment0\" Value=\"{segment}\" /><anc:Item Name=\"Count\" Value=\"1\" /></anb:CharacterRange>";

    /// <summary>Gets the anchors of the first annotation: one locator with a data id and a range.</summary>
    /// <returns>The XML.</returns>
    private static string FirstAnchors() => Resource("01", LocatorXml($"{DataIdPart(FlowDocumentId)}{RangePart("5,12")}"));

    /// <summary>Gets the cargos of the first annotation: a colour and an element of the application namespace.</summary>
    /// <returns>The XML.</returns>
    private static string FirstCargos() =>
        $"<anc:Resource Id=\"c0ffee00-1e11-4f2b-9c3e-3f2b1c3e8c01\" Name=\"{HighlightName}\"><anb:Colors Background=\"#80FFFF00\" />"
        + "<app:Extra Level=\"3\"><app:Inner /></app:Extra></anc:Resource>";

    /// <summary>Gets the anchors of the second annotation: a locator group of a locator for another document and one for the flow document.</summary>
    /// <returns>The XML.</returns>
    private static string GroupAnchors() =>
        Resource("02", $"<anc:ContentLocatorGroup>{LocatorXml(DataIdPart("Other"))}{LocatorXml($"{DataIdPart(FlowDocumentId)}{RangePart("30,40")}")}</anc:ContentLocatorGroup>");

    /// <summary>Gets a cargo that holds a locator, which a query for anchors must not find.</summary>
    /// <returns>The XML.</returns>
    private static string CargoLocator() => $"<anc:Resource Id=\"c0ffee00-1e11-4f2b-9c3e-3f2b1c3e8c03\">{LocatorXml(DataIdPart(FlowDocumentId))}</anc:Resource>";
}
#endif
