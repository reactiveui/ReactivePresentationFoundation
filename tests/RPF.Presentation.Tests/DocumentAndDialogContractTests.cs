// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Reflection;
using System.Windows.Documents;
using System.Xaml;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks document destination and dialog shortcut compatibility contracts.</summary>
public sealed class DocumentAndDialogContractTests
{
    /// <summary>The number of distinct destinations in the fixtures.</summary>
    private const int DestinationCount = 2;

    /// <summary>The destination count including the duplicate entry.</summary>
    private const int CountWithDuplicate = 3;

    /// <summary>A non-destination value accepted by the legacy list.</summary>
    private const int ForeignValue = 42;

    /// <summary>The path and known-folder constructor overloads.</summary>
    private const int ShortcutConstructorCount = 2;

    /// <summary>Destination names retain arbitrary strings and null without normalization.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamesAreMutableAndUnvalidated()
    {
        var target = new LinkTarget();
        await Assert.That(target.Name).IsNull();
        foreach (var value in new[] { string.Empty, "chapter 1", "two:parts", "日本語", null })
        {
            target.Name = value;
            await Assert.That(target.Name).IsEqualTo(value);
        }
    }

    /// <summary>Typed operations preserve identity, duplicates, ordering and copy offsets.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypedCollectionPreservesOrderAndIdentity()
    {
        var collection = new LinkTargetCollection();
        var first = new LinkTarget { Name = "same" };
        var second = new LinkTarget { Name = "same" };
        await Assert.That(collection.Add(first)).IsEqualTo(0);
        await Assert.That(collection.Add(first)).IsEqualTo(1);
        collection.Insert(1, second);
        await Assert.That(collection.Count).IsEqualTo(CountWithDuplicate);
        await Assert.That(collection[1]).IsSameReferenceAs(second);
        await Assert.That(collection.IndexOf(first)).IsEqualTo(0);
        await Assert.That(collection.Contains(new LinkTarget { Name = "same" })).IsFalse();
        await Assert.That(collection.Contains(second)).IsTrue();
        collection[0] = second;
        var copy = new LinkTarget[5];
        collection.CopyTo(copy, 1);
        await Assert.That(copy[0]).IsNull();
        await Assert.That(copy[1]).IsSameReferenceAs(second);
        await Assert.That(copy[3]).IsSameReferenceAs(first);
        collection.Remove(second);
        await Assert.That(collection.Count).IsEqualTo(DestinationCount);
        await Assert.That(collection[0]).IsSameReferenceAs(second);
        collection.RemoveAt(0);
        await Assert.That(collection[0]).IsSameReferenceAs(first);
        collection.Clear();
        await Assert.That(collection.IndexOf(first)).IsEqualTo(-1);
    }

    /// <summary>Legacy IList accepts non-null objects, with type errors deferred to typed reads.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UntypedCollectionRetainsWpfCollectionBaseBehavior()
    {
        var collection = new LinkTargetCollection();
        IList list = collection;
        await Assert.That(list.IsReadOnly).IsFalse();
        await Assert.That(list.IsFixedSize).IsFalse();
        await Assert.That(((ICollection)list).IsSynchronized).IsFalse();
        await Assert.That(((ICollection)list).SyncRoot).IsNotNull();
        await Assert.That(list.Add("foreign")).IsEqualTo(0);
        await Assert.That(() => collection[0]).Throws<InvalidCastException>();
        await Assert.That(list[0]).IsEqualTo("foreign");
        list[0] = ForeignValue;
        var copy = new object[1];
        ((ICollection)collection).CopyTo(copy, 0);
        await Assert.That(copy[0]).IsEqualTo(ForeignValue);
        var enumerator = list.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        _ = list.Add(new LinkTarget());
        await Assert.That(() => enumerator.MoveNext()).Throws<InvalidOperationException>();
        list.Clear();
        await Assert.That(() => collection.Add(null)).Throws<ArgumentNullException>();
        await Assert.That(() => collection.Insert(0, null)).Throws<ArgumentNullException>();
        _ = collection.Add(new());
        await Assert.That(() => collection[0] = null).Throws<ArgumentNullException>();
        await Assert.That(() => collection.Remove(null)).Throws<ArgumentNullException>();
        await Assert.That(collection.Contains(null)).IsFalse();
        await Assert.That(collection.IndexOf(null)).IsEqualTo(-1);
    }

    /// <summary>Invalid indices, absent removals and copy bounds retain base exception contracts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionErrorsRemainObservable()
    {
        var collection = new LinkTargetCollection();
        var target = new LinkTarget();
        await Assert.That(() => collection[0]).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => collection[0] = target).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => collection.Insert(-1, target)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => collection.Insert(1, target)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => collection.Remove(target)).Throws<ArgumentException>();
        _ = collection.Add(target);
        await Assert.That(() => collection.CopyTo(null, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => collection.CopyTo(new LinkTarget[1], -1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => collection.CopyTo([], 0)).Throws<ArgumentException>();
        await Assert.That(() => collection.CopyTo(new LinkTarget[1], 1)).Throws<ArgumentException>();
    }

    /// <summary>Path and identifier constructors have distinct null and default states.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomPlacesAreImmutableDescriptors()
    {
        foreach (var path in new[] { null, string.Empty, "../relative", "/tmp/with space", "not\0a-path" })
        {
            var place = new FileDialogCustomPlace(path: path);
            await Assert.That(place.Path).IsEqualTo(path ?? string.Empty);
            await Assert.That(place.KnownFolder).IsEqualTo(Guid.Empty);
        }

        foreach (var id in new[] { Guid.Empty, new Guid("12345678-1234-1234-1234-123456789012") })
        {
            var place = new FileDialogCustomPlace(knownFolder: id);
            await Assert.That(place.KnownFolder).IsEqualTo(id);
            await Assert.That(place.Path).IsNull();
        }

        var type = typeof(FileDialogCustomPlace);
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.GetProperty(nameof(FileDialogCustomPlace.Path))!.GetSetMethod(true)!.IsPrivate).IsTrue();
        await Assert.That(type.GetProperty(nameof(FileDialogCustomPlace.KnownFolder))!.GetSetMethod(true)!.IsPrivate).IsTrue();
        await Assert.That(type.GetConstructors().Length).IsEqualTo(ShortcutConstructorCount);
        await Assert.That(typeof(LinkTargetCollection).BaseType).IsEqualTo(typeof(CollectionBase));
        await Assert.That(typeof(LinkTarget).Assembly.GetName().Name).IsEqualTo("PresentationFramework");
        await Assert.That(type.Assembly).IsSameReferenceAs(typeof(LinkTarget).Assembly);
    }

    /// <summary>Every shortcut carries the canonical Windows known-folder identifier.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KnownFoldersPreserveAllCanonicalIdentifiers()
    {
        var expected = new Dictionary<string, Guid>
        {
            ["RoamingApplicationData"] = new("3EB685DB-65F9-4CF6-A03A-E3EF65729F3D"),
            ["LocalApplicationData"] = new("F1B32785-6FBA-4FCF-9D55-7B8E7F157091"),
            ["Cookies"] = new("2B0F765D-C0E9-4171-908E-08A611B84FF6"),
            ["Contacts"] = new("56784854-C6CB-462B-8169-88E350ACB882"),
            ["Favorites"] = new("1777F761-68AD-4D8A-87BD-30B759FA33DD"),
            ["Programs"] = new("A77F5D77-2E2B-44C3-A6A2-ABA601054A51"),
            ["Music"] = new("4BD8D571-6D19-48D3-BE97-422220080E43"),
            ["Pictures"] = new("33E28130-4E1E-4676-835A-98395C3BC3BB"),
            ["SendTo"] = new("8983036C-27C0-404B-8F08-102D10DCFD74"),
            ["StartMenu"] = new("625B53C3-AB48-4EC1-BA1F-A1EF4146FC19"),
            ["Startup"] = new("B97D20BB-F46A-4C97-BA10-5E3608430854"),
            ["System"] = new("1AC14E77-02E7-4E5D-B744-2EB1AE5198B7"),
            ["Templates"] = new("A63293E8-664E-48DB-A079-DF759E0509F7"),
            ["Desktop"] = new("B4BFCC3A-DB2C-424C-B029-7FE99A87C641"),
            ["Documents"] = new("FDD39AD0-238F-46AF-ADB4-6C85480369C7"),
            ["ProgramFiles"] = new("905E63B6-C1BF-494E-B29C-65B732D3D21A"),
            ["ProgramFilesCommon"] = new("F7F1ED05-9F6D-47A2-AAAE-29D317C6F066"),
        };
        var properties = typeof(FileDialogCustomPlaces).GetProperties(BindingFlags.Public | BindingFlags.Static);
        await Assert.That(properties.Length).IsEqualTo(expected.Count);
        foreach (var property in properties)
        {
            var place = (FileDialogCustomPlace)property.GetValue(null)!;
            await Assert.That(place.KnownFolder).IsEqualTo(expected[property.Name]);
            await Assert.That(place.Path).IsNull();
            await Assert.That(property.PropertyType).IsEqualTo(typeof(FileDialogCustomPlace));
            await Assert.That(property.CanWrite).IsFalse();
        }
    }

    /// <summary>Ordinary presentation-namespace XAML constructs named destinations and collections.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RuntimeXamlLoadsLinkDestinations()
    {
        const string Markup = """
            <LinkTargetCollection xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <LinkTarget Name="chapterOne" />
              <LinkTarget Name="chapterTwo" />
            </LinkTargetCollection>
            """;
        var collection = (LinkTargetCollection)XamlServices.Parse(Markup);
        await Assert.That(collection.Count).IsEqualTo(DestinationCount);
        await Assert.That(collection[0].Name).IsEqualTo("chapterOne");
        await Assert.That(collection[1].Name).IsEqualTo("chapterTwo");
    }
}
