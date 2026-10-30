// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks equality-keyed pending queues against pinned WPF source.</summary>
/// <remarks>
/// XamlObjectWriter.cs.txt lines 460–515, 1928–1998 and 2608–2689 use collection equality
/// for pending adds while NameFixupGraph tracks dependencies by reference identity.
/// These are source-derived expectations, without native runtime receipts.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The opaque token and two concrete siblings.</summary>
    private const int EqualCollectionItemCount = 3;

    /// <summary>The second concrete sibling position.</summary>
    private const int EqualCollectionSecondSiblingIndex = 2;

    /// <summary>An equal retrieved collection flushes the original queue before its dependency resolves.</summary>
    /// <param name="resolve">Whether the original reference is registered before root completion.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EqualDistinctRetrievedCollectionFlushesSharedPendingQueue(bool resolve)
    {
        var root = new EqualCollectionsRoot();
        var names = new NameScope();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            ExternalNameScope = names,
        });
        try
        {
            var rootType = writer.SchemaContext.GetXamlType(typeof(EqualCollectionsRoot));
            writer.WriteStartObject(rootType);
            StartEqualCollection(writer, rootType, nameof(EqualCollectionsRoot.First));
            WriteCollectionReference(writer, RequestedName);
            var firstSibling = new object();
            writer.WriteValue(firstSibling);
            EndEqualCollection(writer);
            await Assert.That(root.First.Count).IsEqualTo(0);

            StartEqualCollection(writer, rootType, nameof(EqualCollectionsRoot.Second));
            var secondSibling = new object();
            writer.WriteValue(secondSibling);
            writer.WriteEndMember();
            await Assert.That(root.Second.Count).IsEqualTo(0);
            writer.WriteEndObject();
            writer.WriteEndMember();

            await Assert.That(root.First).IsNotSameReferenceAs(root.Second);
            await Assert.That(root.First.Equals(root.Second)).IsTrue();
            await Assert.That(root.First.Count).IsEqualTo(0);
            await Assert.That(root.Second.Count).IsEqualTo(EqualCollectionItemCount);

            // Keep the internal token opaque while asserting its position and public observations.
            await Assert.That(root.Second[0]).IsNotNull();
            await Assert.That(root.Second[0]).IsNotSameReferenceAs(firstSibling);
            await Assert.That(root.Second[0]).IsNotSameReferenceAs(secondSibling);
            await Assert.That(root.Second[1]).IsSameReferenceAs(firstSibling);
            await Assert.That(root.Second[EqualCollectionSecondSiblingIndex]).IsSameReferenceAs(secondSibling);
            if (resolve)
            {
                var resolved = new object();
                names.RegisterName(RequestedName, resolved);
                await Assert.That(() => writer.WriteEndObject()).Throws<KeyNotFoundException>();
                await Assert.That(root.Second[0]).IsNotSameReferenceAs(resolved);
            }
            else
            {
                await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            }

            await Assert.That(root.First.Count).IsEqualTo(0);
            await Assert.That(root.Second.Count).IsEqualTo(EqualCollectionItemCount);
            await Assert.That(root.Second[1]).IsSameReferenceAs(firstSibling);
            await Assert.That(root.Second[EqualCollectionSecondSiblingIndex]).IsSameReferenceAs(secondSibling);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Opens a retrieved collection and its items directive.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="rootType">The collection owner type.</param>
    /// <param name="member">The retrieved collection property.</param>
    private static void StartEqualCollection(XamlObjectWriter writer, XamlType rootType, string member)
    {
        writer.WriteStartMember(rootType.GetMember(member));
        writer.WriteGetObject();
        writer.WriteStartMember(XamlLanguage.Items);
    }

    /// <summary>Closes the items directive, retrieved object and owner member.</summary>
    /// <param name="writer">The active writer.</param>
    private static void EndEqualCollection(XamlObjectWriter writer)
    {
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
    }
}
