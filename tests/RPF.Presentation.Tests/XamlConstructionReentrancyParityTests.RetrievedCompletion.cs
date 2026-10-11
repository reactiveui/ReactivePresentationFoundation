// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks retrieved completion side effects against the pinned WPF writer source.</summary>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The callback's live source line.</summary>
    private const int RetrievedCallbackLine = 47;

    /// <summary>The callback's live source column.</summary>
    private const int RetrievedCallbackColumn = 13;

    /// <summary>The queued reference and concrete sibling count.</summary>
    private const int RetrievedPendingCount = 2;

    /// <summary>Pending adds precede the live parent duplicate check in WPF WriteEndObject lines 506–525.</summary>
    /// <param name="replaceScope">Whether the first Add replaces the assigned parent with an unassigned parent.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetrievedCompletionFlushesBeforeCheckingLiveParent(bool replaceScope)
    {
        var root = new RetrievedCompletionRoot();
        var names = new NameScope();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            ExternalNameScope = names,
        });
        try
        {
            var original = PrepareRetrievedCompletion(writer, root, out var resolved, out var sibling);
            await Assert.That(original.Count).IsEqualTo(0);
            var beforeCompletion = writer.Result;
            var callbacks = 0;
            original.OnAdd = () =>
            {
                original.OnAdd = null;
                callbacks++;
                writer.SetLineInfo(RetrievedCallbackLine, RetrievedCallbackColumn);
                if (!replaceScope)
                {
                    return;
                }

                writer.Clear();
                root.ReplaceItems();
                var rootType = writer.SchemaContext.GetXamlType(typeof(RetrievedCompletionRoot));
                writer.WriteStartObject(rootType);
                writer.WriteStartMember(rootType.GetMember(nameof(RetrievedCompletionRoot.Items)));
                writer.WriteGetObject();
            };
            await AssertRetrievedCompletion(writer, root, replaceScope, beforeCompletion);
            await Assert.That(callbacks).IsEqualTo(1);
            await Assert.That(original.Count).IsEqualTo(RetrievedPendingCount);
            var items = new object[RetrievedPendingCount];
            original.CopyTo(items, 0);
            await Assert.That(items[0]).IsSameReferenceAs(resolved);
            await Assert.That(items[1]).IsSameReferenceAs(sibling);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Queues and resolves a reference while retaining its collection on the live stack.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="root">The supplied root.</param>
    /// <param name="resolved">The referenced object.</param>
    /// <param name="sibling">The concrete sibling.</param>
    /// <returns>The original pending collection.</returns>
    private static RetrievedCompletionCollection PrepareRetrievedCompletion(XamlObjectWriter writer, RetrievedCompletionRoot root, out object resolved, out object sibling)
    {
        var rootType = writer.SchemaContext.GetXamlType(typeof(RetrievedCompletionRoot));
        var collectionType = writer.SchemaContext.GetXamlType(typeof(RetrievedCompletionCollection));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(nameof(RetrievedCompletionRoot.Items)));
        writer.WriteStartObject(collectionType);
        writer.WriteEndObject();
        var original = root.Items;
        writer.WriteGetObject();
        writer.WriteStartMember(XamlLanguage.Items);
        var referenceType = writer.SchemaContext.GetXamlType(typeof(Reference));
        writer.WriteStartObject(referenceType);
        writer.WriteStartMember(referenceType.GetMember(nameof(Reference.Name)));
        writer.WriteValue("retrievedCompletionItem");
        writer.WriteEndMember();
        writer.WriteEndObject();
        sibling = new();
        writer.WriteValue(sibling);
        writer.WriteEndMember();

        // Completing the named child resolves the token while the collection stays live.
        writer.WriteStartMember(collectionType.GetMember(nameof(RetrievedCompletionCollection.Trigger)));
        writer.WriteStartObject(XamlLanguage.Object);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue("retrievedCompletionItem");
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        resolved = original.Trigger!;
        return original;
    }

    /// <summary>Checks completion or the duplicate failure against the callback's live scope.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="root">The supplied root.</param>
    /// <param name="replaceScope">Whether the callback replaced the scope.</param>
    /// <param name="beforeCompletion">The result retained when duplicate validation fails.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertRetrievedCompletion(XamlObjectWriter writer, RetrievedCompletionRoot root, bool replaceScope, object? beforeCompletion)
    {
        if (replaceScope)
        {
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsSameReferenceAs(root.Items);
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsSameReferenceAs(root);
            return;
        }

        var rootType = writer.SchemaContext.GetXamlType(typeof(RetrievedCompletionRoot));
        var failure = await Assert.That(() => writer.WriteEndObject()).Throws<XamlDuplicateMemberException>();
        await Assert.That(failure!.DuplicateMember).IsSameReferenceAs(rootType.GetMember(nameof(RetrievedCompletionRoot.Items)));
        await Assert.That(failure.ParentType).IsSameReferenceAs(rootType);
        await Assert.That(failure.LineNumber).IsEqualTo(RetrievedCallbackLine);
        await Assert.That(failure.LinePosition).IsEqualTo(RetrievedCallbackColumn);
        await Assert.That(writer.Result).IsSameReferenceAs(beforeCompletion);
        await Assert.That(() => writer.WriteEndObject()).Throws<XamlDuplicateMemberException>();
    }

    /// <summary>Supplies a writable collection to establish the parent's assigned-member flag.</summary>
    public sealed class RetrievedCompletionRoot
    {
        /// <summary>Gets the collection used by the retrieved frame.</summary>
        public RetrievedCompletionCollection Items { get; private set; } = new();

        /// <summary>Replaces the collection for callback-driven scope replacement.</summary>
        public void ReplaceItems() => Items = new();
    }

    /// <summary>Composes a list, an ordinary child property and an observable Add callback.</summary>
    public sealed class RetrievedCompletionCollection : ICollection<object>
    {
        /// <summary>The items inserted by completed pending adds.</summary>
        private readonly List<object> _items = [];

        /// <summary>Gets or sets the ordinary child that triggers reference resolution.</summary>
        public object? Trigger { get; set; }

        /// <summary>Gets or sets the callback invoked before adding an item.</summary>
        public Action? OnAdd { get; set; }

        /// <inheritdoc/>
        public int Count => _items.Count;

        /// <inheritdoc/>
        public bool IsReadOnly => false;

        /// <inheritdoc/>
        public void Add(object item)
        {
            OnAdd?.Invoke();
            _items.Add(item);
        }

        /// <inheritdoc/>
        public void Clear() => _items.Clear();

        /// <inheritdoc/>
        public bool Contains(object item) => _items.Contains(item);

        /// <inheritdoc/>
        public void CopyTo(object[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

        /// <inheritdoc/>
        public bool Remove(object item) => _items.Remove(item);

        /// <inheritdoc/>
        public IEnumerator<object> GetEnumerator() => _items.GetEnumerator();

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
