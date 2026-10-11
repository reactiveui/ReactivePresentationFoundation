// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF Logic_PendAssignmentToParentCollection descendant dependencies.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The concrete item and its descendant.</summary>
    private const int DependencyCollectionNodeCount = 2;

    /// <summary>A concrete item waits for its descendant before Add observes it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConcreteCollectionItemIsAddedAfterDescendantInitialization()
    {
        var names = new NameScope();
        var items = new DependencyCollection();
        var nodes = new List<DependencyNode>();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = items,
            ExternalNameScope = names,
            AfterBeginInitHandler = (_, args) =>
            {
                if (args.Instance is not DependencyNode node)
                {
                    return;
                }

                nodes.Add(node);
            },
        });
        try
        {
            WritePendingConcreteDependencyItem(writer);
            await Assert.That(items.Count).IsEqualTo(0);
            await Assert.That(nodes.Count).IsEqualTo(DependencyCollectionNodeCount);
            await Assert.That(nodes[0].EndCalls).IsEqualTo(0);
            await Assert.That(nodes[1].EndCalls).IsEqualTo(0);
            writer.WriteEndMember();
            var target = new object();
            names.RegisterName(RequestedName, target);
            writer.WriteEndObject();
            await Assert.That(items.Count).IsEqualTo(1);
            using var enumerator = items.GetEnumerator();
            await Assert.That(enumerator.MoveNext()).IsTrue();
            await Assert.That(enumerator.Current).IsSameReferenceAs(nodes[0]);
            await Assert.That(enumerator.MoveNext()).IsFalse();
            await Assert.That(items.ItemEndCallsAtAdd).IsEqualTo(1);
            await Assert.That(items.DescendantEndCallsAtAdd).IsEqualTo(1);
            await Assert.That(nodes[1].Value).IsSameReferenceAs(target);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Writes the concrete item with a pending descendant into the root collection.</summary>
    /// <param name="writer">The active collection writer.</param>
    private static void WritePendingConcreteDependencyItem(XamlObjectWriter writer)
    {
        var type = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(DependencyCollection)));
        writer.WriteStartMember(XamlLanguage.Items);
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Value)));
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Value)));
        WriteCollectionReference(writer, RequestedName);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
    }

    /// <summary>Composes a list with observations of object initialization at Add.</summary>
    public sealed class DependencyCollection : ICollection<object>
    {
        /// <summary>The composed list retaining initialized items.</summary>
        private readonly List<object> _items = [];

        /// <summary>Gets the item's completed initialization count observed by Add.</summary>
        public int ItemEndCallsAtAdd { get; private set; }

        /// <summary>Gets the descendant's initialization count observed by Add.</summary>
        public int DescendantEndCallsAtAdd { get; private set; }

        /// <inheritdoc/>
        public int Count => _items.Count;

        /// <inheritdoc/>
        public bool IsReadOnly => false;

        /// <inheritdoc/>
        public void Add(object item)
        {
            var node = (DependencyNode)item;
            ItemEndCallsAtAdd = node.EndCalls;
            DescendantEndCallsAtAdd = ((DependencyNode)node.Value!).EndCalls;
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
