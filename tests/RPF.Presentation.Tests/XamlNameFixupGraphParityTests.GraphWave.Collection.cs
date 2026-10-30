// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks independent collection and ordinary property dependencies.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>Collection additions wait until ordinary property dependencies also resolve.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionPendingItemsDoNotCompletePendingOrdinaryProperty()
    {
        GraphWaveCollection? collection = null;
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            AfterBeginInitHandler = (_, args) =>
            {
                if (args.Instance is not GraphWaveCollection instance)
                {
                    return;
                }

                collection = instance;
            },
        });
        try
        {
            var rootType = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
            var collectionType = writer.SchemaContext.GetXamlType(typeof(GraphWaveCollection));
            writer.WriteStartObject(rootType);
            writer.WriteStartMember(rootType.GetMember(nameof(DependencyNode.Value)));
            writer.WriteStartObject(collectionType);
            writer.WriteStartMember(collectionType.GetMember(nameof(GraphWaveCollection.Value)));
            WriteCollectionReference(writer, "graphWaveLate");
            writer.WriteEndMember();
            writer.WriteStartMember(XamlLanguage.Items);
            WriteCollectionReference(writer, "graphWaveItem");
            writer.WriteEndMember();
            writer.WriteEndObject();
            writer.WriteEndMember();

            writer.WriteStartMember(rootType.GetMember(nameof(DependencyNode.Trigger)));
            WriteGraphWaveNode(writer, "graphWaveItem", null);
            await Assert.That(collection).IsNotNull();
            await Assert.That(collection!.Count).IsEqualTo(0);
            await Assert.That(collection.Value).IsNull();
            await Assert.That(collection.EndCalls).IsEqualTo(0);
            writer.WriteEndMember();

            writer.WriteStartMember(rootType.GetMember(nameof(DependencyNode.Probe)));
            WriteGraphWaveNode(writer, "graphWaveLate", null);
            await Assert.That(collection.Count).IsEqualTo(1);
            await Assert.That(collection.Value).IsNotNull();
            await Assert.That(collection.EndCalls).IsEqualTo(1);
            await Assert.That(collection.ValueAtEnd).IsSameReferenceAs(collection.Value);
            await Assert.That(collection.CountAtEnd).IsEqualTo(1);
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(collection.EndCalls).IsEqualTo(1);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Composes collection storage with an ordinary property and initialization observations.</summary>
    public sealed class GraphWaveCollection : ICollection<object>, ISupportInitialize
    {
        /// <summary>The stored collection items.</summary>
        private readonly List<object> _items = [];

        /// <summary>Gets or sets the independently unresolved ordinary property.</summary>
        public object? Value { get; set; }

        /// <summary>Gets the ordinary value observed during initialization completion.</summary>
        public object? ValueAtEnd { get; private set; }

        /// <summary>Gets the number of initialization completions.</summary>
        public int EndCalls { get; private set; }

        /// <summary>Gets the item count observed during initialization completion.</summary>
        public int CountAtEnd { get; private set; }

        /// <inheritdoc/>
        public int Count => _items.Count;

        /// <inheritdoc/>
        public bool IsReadOnly => false;

        /// <inheritdoc/>
        public void Add(object item) => _items.Add(item);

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

        /// <inheritdoc/>
        public void BeginInit()
        {
        }

        /// <inheritdoc/>
        public void EndInit()
        {
            EndCalls++;
            ValueAtEnd = Value;
            CountAtEnd = Count;
        }
    }
}
