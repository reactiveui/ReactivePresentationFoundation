// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the source coordinates retained for deferred collection initialization.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The nested collection's completion line captured by the fixup target.</summary>
    private const int DeferredCollectionLine = 23;

    /// <summary>The nested collection's completion column captured by the fixup target.</summary>
    private const int DeferredCollectionColumn = 7;

    /// <summary>The root's later completion line.</summary>
    private const int DeferredRootLine = 61;

    /// <summary>The root's later completion column.</summary>
    private const int DeferredRootColumn = 13;

    /// <summary>The exception thrown by the collection's initialization callback.</summary>
    private const string DeferredEndInitFailure = "deferred collection EndInit";

    /// <summary>Deferred EndInit uses target coordinates after pending adds complete.</summary>
    /// <returns>The assertion task.</returns>
    /// <remarks>
    /// Pinned WPF CompleteDeferredInitialization sets Runtime.LineInfo to the saved FixupTarget
    /// around InitializationGuard, then restores it before OnAfterEndInit.
    /// </remarks>
    [Test]
    public async Task DeferredCollectionEndInitFailureRetainsTargetCoordinates()
    {
        var names = new NameScope();
        DeferredEndInitCollection? collection = null;
        var completedCollections = 0;
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            ExternalNameScope = names,
            AfterBeginInitHandler = (_, args) =>
            {
                if (args.Instance is not DeferredEndInitCollection instance)
                {
                    return;
                }

                collection = instance;
            },
            AfterEndInitHandler = (_, args) =>
            {
                if (args.Instance is not DeferredEndInitCollection)
                {
                    return;
                }

                completedCollections++;
            },
        });
        try
        {
            WriteDeferredCollectionRoot(writer);
            await Assert.That(collection).IsNotNull();
            await Assert.That(collection!.EndCalls).IsEqualTo(0);
            await Assert.That(collection.Count).IsEqualTo(0);

            var expected = new object();
            names.RegisterName(RequestedName, expected);
            writer.SetLineInfo(DeferredRootLine, DeferredRootColumn);
            var error = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(error!.LineNumber).IsEqualTo(DeferredCollectionLine);
            await Assert.That(error.LinePosition).IsEqualTo(DeferredCollectionColumn);
            await Assert.That(error.InnerException).IsTypeOf<InvalidOperationException>();
            await Assert.That(error.InnerException!.Message).IsEqualTo(DeferredEndInitFailure);
            await Assert.That(collection.EndCalls).IsEqualTo(1);
            await Assert.That(collection.Count).IsEqualTo(1);
            using var items = collection.GetEnumerator();
            await Assert.That(items.MoveNext()).IsTrue();
            await Assert.That(items.Current).IsSameReferenceAs(expected);
            await Assert.That(completedCollections).IsEqualTo(0);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Writes a nested collection whose initialization waits for a direct reference.</summary>
    /// <param name="writer">The writer retaining the deferred collection target.</param>
    private static void WriteDeferredCollectionRoot(XamlObjectWriter writer)
    {
        var rootType = writer.SchemaContext.GetXamlType(typeof(FixupRoot));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(nameof(FixupRoot.Value)));
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(DeferredEndInitCollection)));
        writer.WriteStartMember(XamlLanguage.Items);
        WriteCollectionReference(writer, RequestedName);
        writer.WriteEndMember();
        writer.SetLineInfo(DeferredCollectionLine, DeferredCollectionColumn);
        writer.WriteEndObject();
        writer.WriteEndMember();
    }

    /// <summary>Composes an ordinary list with a failing initialization callback.</summary>
    public sealed class DeferredEndInitCollection : ICollection<object>, ISupportInitialize
    {
        /// <summary>The collection storing resolved items.</summary>
        private readonly List<object> _items = [];

        /// <summary>Gets the number of initialization completion attempts.</summary>
        public int EndCalls { get; private set; }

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
            throw new InvalidOperationException(DeferredEndInitFailure);
        }
    }
}
