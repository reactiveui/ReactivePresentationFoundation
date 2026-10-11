// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.ComponentModel;
using System.Text;
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the annotation data model and the XML store against the behaviour of WPF: ownership, change events, locator matching and the XML format.</summary>
public sealed class AnnotationStoreParityTests
{
    /// <summary>The core schema namespace of annotations.</summary>
    private const string CoreNamespace = "http://schemas.microsoft.com/windows/annotations/2003/11/core";

    /// <summary>The base schema namespace of annotations.</summary>
    private const string BaseNamespace = "http://schemas.microsoft.com/windows/annotations/2003/11/base";

    /// <summary>The namespace of the part types of the tests.</summary>
    private const string TestNamespace = "urn:annotation-tests";

    /// <summary>The name of the annotation type that the tests use.</summary>
    private const string NoteName = "Note";

    /// <summary>The name of the highlight type and of the cargo of a highlight.</summary>
    private const string HighlightName = "Highlight";

    /// <summary>The name of the character range part type.</summary>
    private const string CharacterRangeName = "CharacterRange";

    /// <summary>The name of the attribute that holds the colour of a highlight.</summary>
    private const string BackgroundName = "Background";

    /// <summary>The name of the data id part type.</summary>
    private const string DataIdName = "DataId";

    /// <summary>The identifier of the annotation in the XML of WPF.</summary>
    private const string WpfAnnotationId = "3f2b1c3e-8c7a-4e55-9b8e-0d8f2a6c1e11";

    /// <summary>The colour of the highlight in the XML of WPF.</summary>
    private const string WpfColor = "#80FFFF00";

    /// <summary>The number of parts of the locator in the XML of WPF.</summary>
    private const int WpfPartCount = 2;

    /// <summary>The number of annotations in a store that holds the annotation of WPF and one more.</summary>
    private const int TwoAnnotations = 2;

    /// <summary>The start of the range of the stored locator.</summary>
    private const int StoredStart = 5;

    /// <summary>The end of the range of the stored locator.</summary>
    private const int StoredEnd = 10;

    /// <summary>The start of a query range that overlaps the end of the stored range.</summary>
    private const int OverlapStart = 8;

    /// <summary>The end of a query range that overlaps the end of the stored range.</summary>
    private const int OverlapEnd = 12;

    /// <summary>The start of a query range that overlaps the start of the stored range.</summary>
    private const int BeforeStart = 1;

    /// <summary>The end of a query range that overlaps the start of the stored range.</summary>
    private const int BeforeEnd = 6;

    /// <summary>The start of a query range after the stored range.</summary>
    private const int AfterStart = 11;

    /// <summary>The end of a query range after the stored range.</summary>
    private const int AfterEnd = 20;

    /// <summary>The start of the range of a locator that is far from the stored one.</summary>
    private const int FarStart = 50;

    /// <summary>The end of the range of a locator that is far from the stored one.</summary>
    private const int FarEnd = 60;

    /// <summary>The start of a query range that overlaps the far range.</summary>
    private const int FarOverlapStart = 55;

    /// <summary>The end of a query range that overlaps the far range.</summary>
    private const int FarOverlapEnd = 70;

    /// <summary>The number of events that clearing and replacing two anchors reports.</summary>
    private const int ReplaceReports = 4;

    /// <summary>The number of events of the change report test.</summary>
    private const int ReportedChanges = 5;

    /// <summary>A default constructed annotation has no identity and no type, and cannot be written.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DefaultAnnotationHasNoIdentityAndCannotBeWritten()
    {
        Annotation annotation = new();
        var write = () =>
        {
            using var writer = XmlWriter.Create(new StringWriter());
            annotation.WriteXml(writer);
        };

        await Assert.That(annotation.Id).IsEqualTo(Guid.Empty);
        await Assert.That(annotation.AnnotationType).IsNull();
        await Assert.That(write).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>An annotation type needs a name and a namespace.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AnnotationTypeNeedsANameAndANamespace()
    {
        await Assert.That(static () => new Annotation(new("name"))).Throws<ArgumentException>();
        await Assert.That(static () => new Annotation(new(string.Empty, TestNamespace))).Throws<ArgumentException>();
        await Assert.That(new Annotation(new("name", TestNamespace)).Id).IsNotEqualTo(Guid.Empty);
    }

    /// <summary>The full constructor needs an identifier, and a modification time that is not before the creation time.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task FullConstructorRejectsAnEmptyIdentifierAndAnEarlierModification()
    {
        XmlQualifiedName type = new("name", TestNamespace);
        var created = new DateTime(2020, 1, 2, 0, 0, 0, DateTimeKind.Utc);

        await Assert.That(() => new Annotation(type, Guid.Empty, created, created)).Throws<ArgumentException>();
        await Assert.That(() => new Annotation(type, Guid.NewGuid(), created, created.AddSeconds(-1))).Throws<ArgumentException>();
    }

    /// <summary>A change of the anchors moves the last modification time to now.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ChangingTheAnchorsUpdatesTheModificationTime()
    {
        var old = new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Local);
        Annotation annotation = new(new("name", TestNamespace), Guid.NewGuid(), old, old);

        annotation.Anchors.Add(new());

        await Assert.That(annotation.LastModificationTime).IsGreaterThan(old.AddYears(1));
        await Assert.That(annotation.CreationTime).IsEqualTo(old);
    }

    /// <summary>A change of a resource that is an anchor is reported as a modification of the anchor.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ChangingAnAnchorReportsAModification()
    {
        Annotation annotation = new(new("name", TestNamespace));
        AnnotationResource anchor = new();
        annotation.Anchors.Add(anchor);
        List<AnnotationAction> actions = [];
        annotation.AnchorChanged += (_, e) => actions.Add(e.Action);

        anchor.Name = "named";
        anchor.ContentLocators.Add(new ContentLocator());

        await Assert.That(actions).IsEquivalentTo([AnnotationAction.Modified, AnnotationAction.Modified]);
    }

    /// <summary>A change of an XML element in the content of a cargo is reported as a modification of the cargo.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ChangingTheXmlContentOfACargoReportsAModification()
    {
        Annotation annotation = new(new("name", TestNamespace));
        AnnotationResource cargo = new();
        var element = new XmlDocument().CreateElement("data", TestNamespace);
        cargo.Contents.Add(element);
        annotation.Cargos.Add(cargo);
        List<AnnotationAction> actions = [];
        annotation.CargoChanged += (_, e) => actions.Add(e.Action);

        element.SetAttribute("color", "red");

        await Assert.That(actions).IsEquivalentTo([AnnotationAction.Modified]);
    }

    /// <summary>Clearing the anchors reports each anchor as removed, and replacing one reports the old as removed and the new as added.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ClearingAndReplacingAnchorsReportEachResource()
    {
        Annotation annotation = new(new("name", TestNamespace));
        AnnotationResource first = new();
        annotation.Anchors.Add(first);
        annotation.Anchors.Add(new());
        List<(AnnotationAction Action, AnnotationResource Resource)> reports = [];
        annotation.AnchorChanged += (_, e) => reports.Add((e.Action, e.Resource));
        AnnotationResource replacement = new();

        annotation.Anchors[0] = replacement;
        annotation.Anchors.Clear();

        await Assert.That(reports.Count).IsEqualTo(ReplaceReports);
        await Assert.That(reports[0]).IsEqualTo((AnnotationAction.Removed, first));
        await Assert.That(reports[1]).IsEqualTo((AnnotationAction.Added, replacement));
        await Assert.That(reports[2].Action).IsEqualTo(AnnotationAction.Removed);
        await Assert.That(reports[3].Action).IsEqualTo(AnnotationAction.Removed);
    }

    /// <summary>A resource can belong to one collection at a time, and can be added again after it was removed.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AResourceBelongsToOneCollectionAtATime()
    {
        Annotation first = new(new("name", TestNamespace));
        Annotation second = new(new("name", TestNamespace));
        AnnotationResource resource = new();
        first.Anchors.Add(resource);

        await Assert.That(() => second.Anchors.Add(resource)).Throws<ArgumentException>();
        _ = first.Anchors.Remove(resource);
        second.Anchors.Add(resource);
        await Assert.That(second.Anchors.Count).IsEqualTo(1);
    }

    /// <summary>The resource constructors reject an empty identifier and a null name.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ResourceConstructorsValidate()
    {
        await Assert.That(static () => new AnnotationResource(Guid.Empty)).Throws<ArgumentException>();
        await Assert.That(static () => new AnnotationResource(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>A locator part needs a type with a name and a namespace.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task LocatorPartNeedsATypeWithANameAndANamespace()
    {
        await Assert.That(static () => new ContentLocatorPart(new("name"))).Throws<ArgumentException>();
        await Assert.That(static () => new ContentLocatorPart(new(string.Empty, TestNamespace))).Throws<ArgumentException>();
    }

    /// <summary>A locator reports a change of its parts and of the pairs of a part, and a part can be in one locator.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ALocatorReportsChangesOfItsParts()
    {
        ContentLocator locator = new();
        List<string> names = [];
        ((INotifyPropertyChanged)locator).PropertyChanged += (_, e) => names.Add(e.PropertyName ?? string.Empty);
        ContentLocatorPart part = new(new("part", TestNamespace));

        locator.Parts.Add(part);
        part.NameValuePairs.Add("key", "value");

        await Assert.That(names).IsEquivalentTo(["Parts", "Parts"]);
        await Assert.That(() => new ContentLocator().Parts.Add(part)).Throws<ArgumentException>();
    }

    /// <summary>A part that includes overlaps matches a stored part whose range overlaps, and an exact part only matches an equal part.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AQueryPartThatIncludesOverlapsMatchesOverlappingRanges()
    {
        var stored = CreateLocator(StoredStart, StoredEnd, includeOverlaps: false);

        await Assert.That(stored.StartsWith(CreateLocator(OverlapStart, OverlapEnd, includeOverlaps: true))).IsTrue();
        await Assert.That(stored.StartsWith(CreateLocator(BeforeStart, BeforeEnd, includeOverlaps: true))).IsTrue();
        await Assert.That(stored.StartsWith(CreateLocator(AfterStart, AfterEnd, includeOverlaps: true))).IsFalse();
        await Assert.That(stored.StartsWith(CreateLocator(OverlapStart, OverlapEnd, includeOverlaps: false))).IsFalse();
        await Assert.That(stored.StartsWith(CreateLocator(StoredStart, StoredEnd, includeOverlaps: false))).IsTrue();
    }

    /// <summary>The store returns the annotations whose locators start with the query locator, and overlapping ranges when asked.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TheStoreFindsAnnotationsByLocatorPrefixAndOverlap()
    {
        using var store = AnnotationTestHost.CreateStore();
        var near = AddAnnotation(store, CreateLocator(StoredStart, StoredEnd, includeOverlaps: false));
        var far = AddAnnotation(store, CreateLocator(FarStart, FarEnd, includeOverlaps: false));
        ContentLocator prefix = new();
        prefix.Parts.Add((ContentLocatorPart)CreateLocator(StoredStart, StoredEnd, includeOverlaps: false).Parts[0].Clone());
        ContentLocator overlapping = new();
        overlapping.Parts.Add((ContentLocatorPart)CreateLocator(FarOverlapStart, FarOverlapEnd, includeOverlaps: true).Parts[0].Clone());

        await Assert.That(Ids(store.GetAnnotations(prefix))).IsEquivalentTo([near.Id]);
        await Assert.That(Ids(store.GetAnnotations(overlapping))).IsEquivalentTo([far.Id]);
        await Assert.That(store.GetAnnotations().Count).IsEqualTo(TwoAnnotations);
    }

    /// <summary>The XML that WPF writes is read: the type, the author, the locator parts and the cargo.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task XmlWrittenByWpfIsRead()
    {
        using var store = new XmlStreamStore(CreateStream(WpfXml()));

        var annotation = store.GetAnnotation(Guid.Parse(WpfAnnotationId));

        await Assert.That(annotation).IsNotNull();
        await Assert.That(annotation!.AnnotationType).IsEqualTo(new(HighlightName, BaseNamespace));
        await Assert.That(annotation.Authors[0]).IsEqualTo("Ada");
        var locator = AnnotationTestHost.FirstLocator(annotation);
        await Assert.That(locator.Parts.Count).IsEqualTo(WpfPartCount);
        await Assert.That(locator.Parts[0].PartType).IsEqualTo(new(DataIdName, BaseNamespace));
        await Assert.That(locator.Parts[0].NameValuePairs["Value"]).IsEqualTo(AnnotationTestHost.FlowDocumentId);
        await Assert.That(locator.Parts[1].NameValuePairs["Segment0"]).IsEqualTo("5,12");
        await Assert.That(annotation.Cargos[0].Name).IsEqualTo(HighlightName);
        await Assert.That(annotation.Cargos[0].Contents[0].GetAttribute(BackgroundName)).IsEqualTo(WpfColor);
    }

    /// <summary>A store that was loaded from the XML of WPF writes it back in the same schema, and the content survives another load.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task XmlIsWrittenInTheSchemaOfWpf()
    {
        var stream = CreateStream(WpfXml());
        using (var store = new XmlStreamStore(stream))
        {
            store.AddAnnotation(new(new(NoteName, BaseNamespace)));
            store.Flush();
        }

        stream.Position = 0;
        var document = new XmlDocument();
        document.Load(stream);
        var root = document.DocumentElement!;
        var first = (XmlElement)root.ChildNodes[0]!;
        var locator = (XmlElement)first.SelectSingleNode("*[local-name()='Anchors']/*/*[local-name()='ContentLocator']")!;
        stream.Position = 0;
        using var reloaded = new XmlStreamStore(stream);

        await Assert.That(root.LocalName).IsEqualTo("Annotations");
        await Assert.That(root.NamespaceURI).IsEqualTo(CoreNamespace);
        await Assert.That(root.ChildNodes.Count).IsEqualTo(TwoAnnotations);
        await Assert.That(first.GetAttribute(nameof(Type))).IsEqualTo($"anb:{HighlightName}");
        await Assert.That(locator.ChildNodes[1]!.LocalName).IsEqualTo(CharacterRangeName);
        await Assert.That(locator.ChildNodes[1]!.NamespaceURI).IsEqualTo(BaseNamespace);
        await Assert.That(reloaded.GetAnnotations().Count).IsEqualTo(TwoAnnotations);
        await Assert.That(reloaded.GetAnnotation(Guid.Parse(WpfAnnotationId))!.Cargos[0].Contents[0].GetAttribute(BackgroundName)).IsEqualTo(WpfColor);
    }

    /// <summary>An element of a namespace that the store does not know is reported as ignored, and the annotations are still read.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ElementsOfUnknownNamespacesAreIgnoredAndReported()
    {
        var stream = CreateStream(
            """
            <anc:Annotations xmlns:anc="http://schemas.microsoft.com/windows/annotations/2003/11/core"><x:Extra xmlns:x="urn:unknown" /></anc:Annotations>
            """u8.ToArray());

        using var store = new XmlStreamStore(stream);

        await Assert.That(Names(store.IgnoredNamespaces)).Contains("urn:unknown");
        await Assert.That(store.GetAnnotations().Count).IsEqualTo(0);
    }

    /// <summary>Known namespaces are checked: a duplicate of a predefined namespace and a duplicate compatible namespace are rejected.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task KnownNamespacesAreValidated()
    {
        Uri known = new("urn:known");
        Uri older = new("urn:known:old");
        Dictionary<Uri, IList<Uri>> duplicate = new() { [new(CoreNamespace)] = [] };
        Dictionary<Uri, IList<Uri>> duplicateCompatible = new() { [known] = [older, older] };
        Dictionary<Uri, IList<Uri>> valid = new() { [known] = [older] };

        await Assert.That(() => new XmlStreamStore(new MemoryStream(), duplicate)).Throws<ArgumentException>();
        await Assert.That(() => new XmlStreamStore(new MemoryStream(), duplicateCompatible)).Throws<ArgumentException>();
        using var store = new XmlStreamStore(new MemoryStream(), valid);
        await Assert.That(store.GetAnnotations().Count).IsEqualTo(0);
    }

    /// <summary>The auto flush writes the stream when annotations are added and when their authors change.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AutoFlushWritesTheStreamOnChanges()
    {
        MemoryStream stream = new();
        using var store = new XmlStreamStore(stream) { AutoFlush = true };
        Annotation annotation = new(new(NoteName, BaseNamespace));
        annotation.Anchors.Add(new());

        store.AddAnnotation(annotation);
        var lengthAfterAdd = stream.Length;
        annotation.Authors.Add("Grace");

        await Assert.That(lengthAfterAdd).IsGreaterThan(0);
        await Assert.That(stream.Length).IsGreaterThan(lengthAfterAdd);
        await Assert.That(Encoding.UTF8.GetString(stream.ToArray())).Contains("Grace");
    }

    /// <summary>The store reports additions, deletions and changes of the annotations that it holds.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TheStoreReportsChangesOfItsAnnotations()
    {
        using var store = AnnotationTestHost.CreateStore();
        List<string> reports = [];
        store.StoreContentChanged += (_, e) => reports.Add(e.Action.ToString());
        store.AuthorChanged += (_, e) => reports.Add($"author {e.Action}");
        store.AnchorChanged += (_, e) => reports.Add($"anchor {e.Action}");
        store.CargoChanged += (_, e) => reports.Add($"cargo {e.Action}");
        Annotation annotation = new(new(NoteName, BaseNamespace));

        store.AddAnnotation(annotation);
        annotation.Authors.Add("Ada");
        annotation.Anchors.Add(new());
        annotation.Cargos.Add(new());
        _ = store.DeleteAnnotation(annotation.Id);

        await Assert.That(reports.Count).IsEqualTo(ReportedChanges);
        await Assert.That(reports).IsEquivalentTo(["Added", "author Added", "anchor Added", "cargo Added", "Deleted"]);
    }

    /// <summary>Adding an annotation twice is rejected.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AnAnnotationCanOnlyBeAddedOnce()
    {
        using var store = AnnotationTestHost.CreateStore();
        Annotation annotation = new(new(NoteName, BaseNamespace));
        store.AddAnnotation(annotation);

        await Assert.That(() => store.AddAnnotation(annotation)).Throws<ArgumentException>();
    }

    /// <summary>Creates a stream that can grow and holds bytes.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The stream, positioned at its start.</returns>
    private static MemoryStream CreateStream(byte[] bytes)
    {
        MemoryStream stream = new();
        stream.Write(bytes);
        stream.Position = 0;
        return stream;
    }

    /// <summary>Gets the XML that a WPF annotations store writes for one highlight with a colour cargo and an author.</summary>
    /// <returns>The UTF-8 bytes of the XML.</returns>
    private static byte[] WpfXml() =>
        """
        <?xml version="1.0" encoding="utf-8"?>
        <anc:Annotations xmlns:anc="http://schemas.microsoft.com/windows/annotations/2003/11/core" xmlns:anb="http://schemas.microsoft.com/windows/annotations/2003/11/base">
          <anc:Annotation Id="3f2b1c3e-8c7a-4e55-9b8e-0d8f2a6c1e11" CreationTime="2020-05-06T07:08:09.0000000" LastModificationTime="2020-05-06T07:08:09.0000000" Type="anb:Highlight">
            <anc:Authors><anb:StringAuthor>Ada</anb:StringAuthor></anc:Authors>
            <anc:Anchors>
              <anc:Resource Id="8d9f2a6c-1e11-4f2b-9c3e-3f2b1c3e8c7a">
                <anc:ContentLocator>
                  <anb:DataId><anc:Item Name="Value" Value="FlowDocument" /></anb:DataId>
                  <anb:CharacterRange><anc:Item Name="Segment0" Value="5,12" /><anc:Item Name="Count" Value="1" /></anb:CharacterRange>
                </anc:ContentLocator>
              </anc:Resource>
            </anc:Anchors>
            <anc:Cargos>
              <anc:Resource Id="c0ffee00-1e11-4f2b-9c3e-3f2b1c3e8c7a" Name="Highlight"><anb:Colors Background="#80FFFF00" /></anc:Resource>
            </anc:Cargos>
          </anc:Annotation>
        </anc:Annotations>
        """u8.ToArray();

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

    /// <summary>Gets the text of namespaces.</summary>
    /// <param name="uris">The namespaces.</param>
    /// <returns>The text of the namespaces.</returns>
    private static List<string> Names(IList<Uri> uris)
    {
        List<string> names = [];
        foreach (var uri in uris)
        {
            names.Add(uri.ToString());
        }

        return names;
    }

    /// <summary>Creates a locator with one character range part.</summary>
    /// <param name="start">The start offset.</param>
    /// <param name="end">The end offset.</param>
    /// <param name="includeOverlaps">Whether the part asks for overlapping ranges.</param>
    /// <returns>The locator.</returns>
    private static ContentLocator CreateLocator(int start, int end, bool includeOverlaps)
    {
        ContentLocatorPart part = new(new(CharacterRangeName, BaseNamespace));
        part.NameValuePairs.Add("Segment0", $"{start},{end}");
        part.NameValuePairs.Add("Count", "1");
        if (includeOverlaps)
        {
            part.NameValuePairs.Add("IncludeOverlaps", bool.TrueString);
        }

        ContentLocator locator = new();
        locator.Parts.Add(part);
        return locator;
    }

    /// <summary>Adds an annotation with a locator to a store.</summary>
    /// <param name="store">The store.</param>
    /// <param name="locator">The locator.</param>
    /// <returns>The annotation.</returns>
    private static Annotation AddAnnotation(XmlStreamStore store, ContentLocator locator)
    {
        Annotation annotation = new(new(HighlightName, BaseNamespace));
        AnnotationResource anchor = new();
        anchor.ContentLocators.Add(locator);
        annotation.Anchors.Add(anchor);
        store.AddAnnotation(annotation);
        return annotation;
    }
}
#endif
