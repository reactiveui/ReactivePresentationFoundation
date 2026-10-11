// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks collection direct-reference ordering against pinned WPF source.</summary>
/// <remarks>
/// Logic_PendAssignmentToParentCollection queues all siblings after the first pending add;
/// ExecutePendingAdds replays those entries in insertion order. Expectations derive from
/// validation/COHORTS.md (cohort XamlMarkupReceiverParityV1172); license: third-party/dotnet-wpf/LICENSE.TXT,
/// dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
/// These are source-derived checks rather than native runtime receipts.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The second name requested by the collection.</summary>
    private const string SecondCollectionName = "secondCollectionItem";

    /// <summary>The two references followed by one concrete sibling.</summary>
    private const int CollectionItemCount = 3;

    /// <summary>The concrete sibling's index following both references.</summary>
    private const int ConcreteSiblingIndex = 2;

    /// <summary>Pending collection values retain their source order regardless of registration order.</summary>
    /// <param name="retrieved">Whether items populate a retrieved read-only collection.</param>
    /// <param name="reverse">Whether the second reference is registered before the first.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CollectionReferencesKeepConcreteSiblingAndReferenceOrder(bool retrieved, bool reverse)
    {
        var holder = new CollectionFixupRoot();
        var names = new NameScope();
        using var writer = CreateCollectionWriter(holder, names, retrieved);
        try
        {
            StartCollectionItems(writer, retrieved);
            WriteCollectionReference(writer, RequestedName);
            WriteCollectionReference(writer, SecondCollectionName);
            var sibling = new object();
            writer.WriteValue(sibling);
            writer.WriteEndMember();
            await Assert.That(holder.Items.Count).IsEqualTo(0);
            var first = new object();
            var second = new object();
            names.RegisterName(reverse ? SecondCollectionName : RequestedName, reverse ? second : first);
            names.RegisterName(reverse ? RequestedName : SecondCollectionName, reverse ? first : second);
            CompleteCollectionRoot(writer, retrieved);
            await Assert.That(holder.Items.Count).IsEqualTo(CollectionItemCount);
            await Assert.That(holder.Items[0]).IsSameReferenceAs(first);
            await Assert.That(holder.Items[1]).IsSameReferenceAs(second);
            await Assert.That(holder.Items[ConcreteSiblingIndex]).IsSameReferenceAs(sibling);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>An unresolved collection reference prevents its later siblings from being added.</summary>
    /// <param name="retrieved">Whether items populate a retrieved read-only collection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnresolvedCollectionReferenceDoesNotAddConcreteSibling(bool retrieved)
    {
        var holder = new CollectionFixupRoot();
        using var writer = CreateCollectionWriter(holder, new(), retrieved);
        try
        {
            StartCollectionItems(writer, retrieved);
            WriteCollectionReference(writer, RequestedName);
            writer.WriteValue(new());
            writer.WriteEndMember();
            await Assert.That(holder.Items.Count).IsEqualTo(0);
            await Assert.That(() => CompleteCollectionRoot(writer, retrieved)).Throws<XamlObjectWriterException>();
            await Assert.That(holder.Items.Count).IsEqualTo(0);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates a writer with a supplied collection or collection owner.</summary>
    /// <param name="holder">The owner retaining the observable collection.</param>
    /// <param name="names">The live external name dictionary.</param>
    /// <param name="retrieved">Whether the owner is the supplied root.</param>
    /// <returns>The configured writer.</returns>
    private static XamlObjectWriter CreateCollectionWriter(CollectionFixupRoot holder, NameScope names, bool retrieved) =>
        new(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = retrieved ? holder : holder.Items,
            ExternalNameScope = names,
        });

    /// <summary>Opens the selected collection's items directive.</summary>
    /// <param name="writer">The writer under test.</param>
    /// <param name="retrieved">Whether to retrieve a property collection.</param>
    private static void StartCollectionItems(XamlObjectWriter writer, bool retrieved)
    {
        var type = writer.SchemaContext.GetXamlType(retrieved ? typeof(CollectionFixupRoot) : typeof(List<object>));
        writer.WriteStartObject(type);
        if (retrieved)
        {
            writer.WriteStartMember(type.GetMember(nameof(CollectionFixupRoot.Items)));
            writer.WriteGetObject();
        }

        writer.WriteStartMember(XamlLanguage.Items);
    }

    /// <summary>Writes one unresolved direct reference as a collection item.</summary>
    /// <param name="writer">The writer under test.</param>
    /// <param name="name">The name requested by the extension.</param>
    private static void WriteCollectionReference(XamlObjectWriter writer, string name)
    {
        var type = writer.SchemaContext.GetXamlType(typeof(Reference));
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(Reference.Name)));
        writer.WriteValue(name);
        writer.WriteEndMember();
        writer.WriteEndObject();
    }

    /// <summary>Closes the collection and its optional containing root.</summary>
    /// <param name="writer">The writer under test.</param>
    /// <param name="retrieved">Whether the collection belongs to a root property.</param>
    private static void CompleteCollectionRoot(XamlObjectWriter writer, bool retrieved)
    {
        writer.WriteEndObject();
        if (!retrieved)
        {
            return;
        }

        writer.WriteEndMember();
        writer.WriteEndObject();
    }

    /// <summary>Retains a retrieved collection so tests can observe deferred assignments.</summary>
    public sealed class CollectionFixupRoot
    {
        /// <summary>Gets the collection populated by the writer.</summary>
        public List<object> Items { get; } = [];
    }
}
