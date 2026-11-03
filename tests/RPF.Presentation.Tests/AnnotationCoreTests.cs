// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Annotations;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the annotation, resource, content locator and event types of the annotation model.</summary>
public sealed class AnnotationCoreTests
{
    /// <summary>The author used by the author tests.</summary>
    private const string Author = "Ada";

    /// <summary>The name used by the resource tests.</summary>
    private const string ResourceName = "anchor";

    /// <summary>The namespace of the locator part types used by the locator tests.</summary>
    private const string LocatorNamespace = "urn:locators";

    /// <summary>The number of authors the clear test adds.</summary>
    private const int ClearedAuthorCount = 2;

    /// <summary>The name-value pair key used by the locator tests.</summary>
    private const string Key = "offset";

    /// <summary>The name-value pair value used by the locator tests.</summary>
    private const string Value = "12";

    /// <summary>A new annotation has an identifier, no type-specific state beyond the empty type, and empty collections.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NewAnnotationHasIdentityAndEmptyCollections()
    {
        Annotation annotation = new();

        await Assert.That(annotation.Id).IsNotEqualTo(Guid.Empty);
        await Assert.That(annotation.Anchors.Count).IsEqualTo(0);
        await Assert.That(annotation.Authors.Count).IsEqualTo(0);
        await Assert.That(annotation.Cargos.Count).IsEqualTo(0);
        await Assert.That(annotation.GetSchema()).IsNull();
    }

    /// <summary>The full constructor keeps the type, identifier and times it is given.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task FullConstructorKeepsTypeIdentifierAndTimes()
    {
        var id = Guid.NewGuid();
        var created = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var modified = created.AddDays(1);
        var type = new XmlQualifiedName("highlight", "urn:annotations");

        Annotation annotation = new(type, id, created, modified);

        await Assert.That(annotation.AnnotationType).IsEqualTo(type);
        await Assert.That(annotation.Id).IsEqualTo(id);
        await Assert.That(annotation.CreationTime).IsEqualTo(created);
        await Assert.That(annotation.LastModificationTime).IsEqualTo(modified);
    }

    /// <summary>An annotation type is required.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NullAnnotationTypeIsRejected()
    {
        await Assert.That(static () => new Annotation(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Adding an author raises the author changed event with the added action.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AddingAnAuthorRaisesAuthorChangedAsAdded()
    {
        Annotation annotation = new();
        List<AnnotationAuthorChangedEventArgs> reports = [];
        annotation.AuthorChanged += (_, e) => reports.Add(e);

        annotation.Authors.Add(Author);

        await Assert.That(reports.Count).IsEqualTo(1);
        await Assert.That(reports[0].Action).IsEqualTo(AnnotationAction.Added);
        await Assert.That(reports[0].Author).IsEqualTo(Author);
        await Assert.That(reports[0].Annotation).IsSameReferenceAs(annotation);
    }

    /// <summary>Removing an author raises the author changed event with the removed action.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task RemovingAnAuthorRaisesAuthorChangedAsRemoved()
    {
        Annotation annotation = new();
        annotation.Authors.Add(Author);
        List<AnnotationAuthorChangedEventArgs> reports = [];
        annotation.AuthorChanged += (_, e) => reports.Add(e);

        _ = annotation.Authors.Remove(Author);

        await Assert.That(reports.Count).IsEqualTo(1);
        await Assert.That(reports[0].Action).IsEqualTo(AnnotationAction.Removed);
    }

    /// <summary>Adding an anchor raises the anchor changed event.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AddingAnAnchorRaisesAnchorChanged()
    {
        Annotation annotation = new();
        AnnotationResource anchor = new(ResourceName);
        List<AnnotationResourceChangedEventArgs> reports = [];
        annotation.AnchorChanged += (_, e) => reports.Add(e);

        annotation.Anchors.Add(anchor);

        await Assert.That(reports.Count).IsEqualTo(1);
        await Assert.That(reports[0].Action).IsEqualTo(AnnotationAction.Added);
        await Assert.That(reports[0].Resource).IsSameReferenceAs(anchor);
    }

    /// <summary>Adding cargo raises the cargo changed event, and not the anchor changed event.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AddingCargoRaisesCargoChanged()
    {
        Annotation annotation = new();
        var anchorChanges = 0;
        var cargoChanges = 0;
        annotation.AnchorChanged += (_, _) => anchorChanges++;
        annotation.CargoChanged += (_, _) => cargoChanges++;

        annotation.Cargos.Add(new(ResourceName));

        await Assert.That(anchorChanges).IsEqualTo(0);
        await Assert.That(cargoChanges).IsEqualTo(1);
    }

    /// <summary>Clearing the authors reports each removed author.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ClearingAuthorsReportsEachRemovedAuthor()
    {
        Annotation annotation = new();
        annotation.Authors.Add("first");
        annotation.Authors.Add("second");
        List<AnnotationAuthorChangedEventArgs> reports = [];
        annotation.AuthorChanged += (_, e) => reports.Add(e);

        annotation.Authors.Clear();

        await Assert.That(reports.Count).IsEqualTo(ClearedAuthorCount);
        await Assert.That(reports[0].Action).IsEqualTo(AnnotationAction.Removed);
        await Assert.That(reports[1].Action).IsEqualTo(AnnotationAction.Removed);
    }

    /// <summary>Changing the name of a resource raises the property changed event.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ChangingResourceNameRaisesPropertyChanged()
    {
        AnnotationResource resource = new();
        List<string?> changed = [];
        ((INotifyPropertyChanged)resource).PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        resource.Name = ResourceName;
        resource.Name = ResourceName;

        await Assert.That(resource.Name).IsEqualTo(ResourceName);
        await Assert.That(changed.Count).IsEqualTo(1);
        await Assert.That(changed[0]).IsEqualTo(nameof(AnnotationResource.Name));
    }

    /// <summary>A resource has a new identifier unless one is given.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ResourceHasNewOrGivenIdentifier()
    {
        var id = Guid.NewGuid();

        await Assert.That(new AnnotationResource().Id).IsNotEqualTo(Guid.Empty);
        await Assert.That(new AnnotationResource(id).Id).IsEqualTo(id);
        await Assert.That(new AnnotationResource(ResourceName).Name).IsEqualTo(ResourceName);
    }

    /// <summary>Content locator parts with the same type and pairs are equal and share a hash code.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task EqualPartsHaveTheSameTypeAndPairs()
    {
        var type = new XmlQualifiedName("text", LocatorNamespace);
        ContentLocatorPart first = new(type);
        ContentLocatorPart second = new(type);
        first.NameValuePairs.Add(Key, Value);
        second.NameValuePairs.Add(Key, Value);

        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
    }

    /// <summary>Parts with different name-value pairs are not equal.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PartsWithDifferentPairsAreNotEqual()
    {
        var type = new XmlQualifiedName("text", LocatorNamespace);
        ContentLocatorPart first = new(type);
        ContentLocatorPart second = new(type);
        first.NameValuePairs.Add(Key, Value);
        second.NameValuePairs.Add(Key, "other");

        await Assert.That(first.Equals(second)).IsFalse();
    }

    /// <summary>Cloning a part copies its pairs, so changing the clone leaves the original alone.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ClonedPartIsIndependentOfTheOriginal()
    {
        ContentLocatorPart original = new(new("text", LocatorNamespace));
        original.NameValuePairs.Add(Key, Value);

        var clone = (ContentLocatorPart)original.Clone();
        clone.NameValuePairs[Key] = "changed";

        await Assert.That(original.NameValuePairs[Key]).IsEqualTo(Value);
        await Assert.That(clone.PartType).IsEqualTo(original.PartType);
    }

    /// <summary>A locator starts with a locator whose parts are its first parts.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task LocatorStartsWithItsLeadingParts()
    {
        var type = new XmlQualifiedName("text", LocatorNamespace);
        ContentLocator full = new();
        full.Parts.Add(new(type));
        full.Parts.Add(new(new("run", LocatorNamespace)));
        ContentLocator leading = new();
        leading.Parts.Add(new(type));

        await Assert.That(full.StartsWith(leading)).IsTrue();
        await Assert.That(leading.StartsWith(full)).IsFalse();
    }

    /// <summary>Cloning a locator group copies its locators.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task CloningAGroupCopiesItsLocators()
    {
        ContentLocatorGroup group = new();
        ContentLocator locator = new();
        locator.Parts.Add(new(new("text", LocatorNamespace)));
        group.Locators.Add(locator);

        var clone = (ContentLocatorGroup)group.Clone();

        await Assert.That(clone.Locators.Count).IsEqualTo(1);
        await Assert.That(clone.Locators[0]).IsNotSameReferenceAs(locator);
        await Assert.That(clone.Locators[0].Parts[0]).IsEqualTo(locator.Parts[0]);
    }

    /// <summary>The annotation event arguments report the values they were created with.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task EventArgumentsReportTheirValues()
    {
        Annotation annotation = new();
        AnnotationResource resource = new(ResourceName);

        AnnotationResourceChangedEventArgs resourceArgs = new(annotation, AnnotationAction.Modified, resource);
        AnnotationAuthorChangedEventArgs authorArgs = new(annotation, AnnotationAction.Added, Author);

        await Assert.That(resourceArgs.Annotation).IsSameReferenceAs(annotation);
        await Assert.That(resourceArgs.Action).IsEqualTo(AnnotationAction.Modified);
        await Assert.That(resourceArgs.Resource).IsSameReferenceAs(resource);
        await Assert.That(authorArgs.Author).IsEqualTo(Author);
        await Assert.That(authorArgs.Action).IsEqualTo(AnnotationAction.Added);
    }
}
