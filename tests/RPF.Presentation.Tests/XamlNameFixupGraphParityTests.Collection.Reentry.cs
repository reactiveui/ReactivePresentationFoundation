// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks independent pending collections and callback-driven fixup reentry.</summary>
/// <remarks>
/// WPF queues pending adds for each collection and consumes those entries once.
/// These checks apply that source contract to independent collections and
/// an Add callback that completes another object using the same writer.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>Two resolved references and their separate concrete siblings.</summary>
    private const int IndependentCollectionCount = 2;

    /// <summary>Separate collections retain their queues when Add callbacks reenter fixup resolution.</summary>
    /// <param name="reenter">Whether the first Add completes another object in the writer.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task IndependentCollectionsConsumePendingQueuesOnce(bool reenter)
    {
        var root = new IndependentCollectionRoot();
        var names = new NameScope();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            ExternalNameScope = names,
        });
        try
        {
            var rootType = writer.SchemaContext.GetXamlType(typeof(IndependentCollectionRoot));
            writer.WriteStartObject(rootType);
            var firstSibling = new object();
            var secondSibling = new object();
            WriteIndependentCollection(writer, rootType, nameof(IndependentCollectionRoot.First), RequestedName, firstSibling);
            WriteIndependentCollection(writer, rootType, nameof(IndependentCollectionRoot.Second), SecondCollectionName, secondSibling);
            await Assert.That(root.First).IsNotSameReferenceAs(root.Second);
            await Assert.That(root.First.Count).IsEqualTo(0);
            await Assert.That(root.Second.Count).IsEqualTo(0);
            var first = new object();
            var second = new object();
            names.RegisterName(RequestedName, first);
            names.RegisterName(SecondCollectionName, second);
            var callbacks = 0;
            if (reenter)
            {
                root.First.OnAdd = () =>
                {
                    root.First.OnAdd = null;
                    callbacks++;
                    writer.WriteStartMember(rootType.GetMember(nameof(IndependentCollectionRoot.Trigger)));
                    writer.WriteStartObject(XamlLanguage.Object);
                    writer.WriteEndObject();
                    writer.WriteEndMember();
                };
            }

            writer.WriteEndObject();
            await Assert.That(root.First.Count).IsEqualTo(IndependentCollectionCount);
            await Assert.That(root.Second.Count).IsEqualTo(IndependentCollectionCount);
            var firstItems = new List<object>(root.First);
            var secondItems = new List<object>(root.Second);
            await Assert.That(firstItems[0]).IsSameReferenceAs(first);
            await Assert.That(firstItems[^1]).IsSameReferenceAs(firstSibling);
            await Assert.That(secondItems[0]).IsSameReferenceAs(second);
            await Assert.That(secondItems[^1]).IsSameReferenceAs(secondSibling);
            await Assert.That(callbacks).IsEqualTo(reenter ? 1 : 0);
            await Assert.That(root.Trigger is not null).IsEqualTo(reenter);
            await Assert.That(writer.Result).IsSameReferenceAs(root);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Queues one direct reference and its ordinary sibling in a retrieved collection.</summary>
    /// <param name="writer">The writer under test.</param>
    /// <param name="rootType">The root's schema type.</param>
    /// <param name="member">The collection property.</param>
    /// <param name="name">The unresolved reference name.</param>
    /// <param name="sibling">The concrete sibling.</param>
    private static void WriteIndependentCollection(XamlObjectWriter writer, XamlType rootType, string member, string name, object sibling)
    {
        writer.WriteStartMember(rootType.GetMember(member));
        writer.WriteGetObject();
        writer.WriteStartMember(XamlLanguage.Items);
        WriteCollectionReference(writer, name);
        writer.WriteValue(sibling);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
    }

    /// <summary>Retains independent collections and a property used to trigger fixup reentry.</summary>
    public sealed class IndependentCollectionRoot
    {
        /// <summary>Gets the first pending collection.</summary>
        public PendingReentryCollection First { get; } = new();

        /// <summary>Gets the second pending collection.</summary>
        public PendingReentryCollection Second { get; } = new();

        /// <summary>Gets or sets the object completed from an Add callback.</summary>
        public object? Trigger { get; set; }
    }

    /// <summary>Composes a list with an optional Add callback.</summary>
    public sealed class PendingReentryCollection : ICollection<object>
    {
        /// <summary>The resolved items.</summary>
        private readonly List<object> _items = [];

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
