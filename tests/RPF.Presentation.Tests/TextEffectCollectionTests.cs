// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks text effect collection interfaces, enumerators and Freezable ownership.</summary>
public sealed class TextEffectCollectionTests
{
    /// <summary>An incompatible collection item.</summary>
    private const string InvalidItem = "invalid";

    /// <summary>The smaller text effect range length.</summary>
    private const int SmallCount = 5;

    /// <summary>The larger text effect range length.</summary>
    private const int LargeCount = 20;

    /// <summary>Preserves the declared localization metadata used by WPF tooling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclaresCanonicalLocalizationMetadata()
    {
        var attribute = (LocalizabilityAttribute)Attribute.GetCustomAttribute(typeof(TextEffectCollection), typeof(LocalizabilityAttribute), false)!;
        await Assert.That(attribute.Category).IsEqualTo(LocalizationCategory.None);
        await Assert.That(attribute.Readability).IsEqualTo(Readability.Unreadable);
    }

    /// <summary>Typed and untyped mutation preserve distinct null contracts and fail-fast enumeration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutationAndEnumeration()
    {
        TextEffect child = new();
        TextEffectCollection collection = new([child]);
        await Assert.That(() => collection.Add(null!)).Throws<ArgumentException>();
        IList untyped = collection;
        await Assert.That(() => untyped.Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => untyped.Add(InvalidItem)).Throws<ArgumentException>();
        var enumerator = collection.GetEnumerator();
        await Assert.That(() => enumerator.Current).Throws<InvalidOperationException>();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(ReferenceEquals(enumerator.Current, child)).IsTrue();
        collection[0] = child;
        await Assert.That(enumerator.MoveNext).Throws<InvalidOperationException>();
        enumerator = collection.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.MoveNext()).IsFalse();
        await Assert.That(() => enumerator.Current).Throws<InvalidOperationException>();
        enumerator.Reset();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(collection.Remove(new())).IsFalse();
        TextEffect[] copied = new TextEffect[1];
        collection.CopyTo(copied, 0);
        await Assert.That(ReferenceEquals(copied[0], child)).IsTrue();
    }

    /// <summary>Copies own independent mutable children and frozen copies can share frozen resources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GraphCopiesAndFreezing()
    {
        TextEffect child = new() { PositionCount = LargeCount };
        TextEffectCollection collection = new([child]);
        var clone = collection.Clone();
        var current = collection.CloneCurrentValue();
        child.PositionCount = 0;
        await Assert.That(clone[0].PositionCount).IsEqualTo(LargeCount);
        await Assert.That(current[0].PositionCount).IsEqualTo(LargeCount);
        child.Freeze();
        var frozen = (TextEffectCollection)collection.GetCurrentValueAsFrozen();
        await Assert.That(ReferenceEquals(frozen[0], child)).IsTrue();
        await Assert.That(frozen.IsFrozen).IsTrue();
        await Assert.That(() => frozen.Add(new())).Throws<InvalidOperationException>();
        await Assert.That(((IList)frozen).IsReadOnly).IsTrue();
        await Assert.That(((ICollection)frozen).IsSynchronized).IsTrue();
    }

    /// <summary>Duplicate references retain child notifications until the last owning entry is removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateChildOwnership()
    {
        TextEffect child = new();
        TextEffectCollection collection = new([child, child]);
        var notifications = 0;
        collection.Changed += (_, _) => notifications++;
        _ = collection.Remove(child);
        notifications = 0;
        child.PositionCount = LargeCount;
        await Assert.That(notifications > 0).IsTrue();
        _ = collection.Remove(child);
        notifications = 0;
        child.PositionCount = 0;
        await Assert.That(notifications).IsEqualTo(0);
    }

    /// <summary>Untyped lookup tolerates other types, while array copying validates bounds and element types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UntypedLookupAndCopyValidation()
    {
        TextEffect child = new();
        TextEffectCollection collection = new([child]);
        IList list = collection;
        await Assert.That(list.Contains(InvalidItem)).IsFalse();
        await Assert.That(list.IndexOf(InvalidItem)).IsEqualTo(-1);
        list.Remove(InvalidItem);
        await Assert.That(collection.Count).IsEqualTo(1);
        await Assert.That(() => collection.CopyTo(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => collection.CopyTo(new TextEffect[1], -1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => collection.CopyTo([], 0)).Throws<ArgumentOutOfRangeException>();
        ICollection untyped = collection;
        await Assert.That(() => untyped.CopyTo(Array.CreateInstance(typeof(TextEffect), 1, 1), 0)).Throws<ArgumentException>();
        await Assert.That(() => untyped.CopyTo(new string[1], 0)).Throws<ArgumentException>();
        object[] copied = new object[2];
        untyped.CopyTo(copied, 1);
        await Assert.That(ReferenceEquals(copied[1], child)).IsTrue();
        await Assert.That(ReferenceEquals(untyped.SyncRoot, collection)).IsTrue();
    }

    /// <summary>Child changes and unsuccessful removals preserve enumeration, but empty Clear invalidates it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumerationTracksSlotsRatherThanChildValues()
    {
        TextEffect child = new();
        TextEffectCollection collection = new([child]);
        var enumerator = collection.GetEnumerator();
        child.PositionCount = SmallCount;
        await Assert.That(collection.Remove(new())).IsFalse();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        collection.Clear();
        await Assert.That(ReferenceEquals(enumerator.Current, child)).IsTrue();
        await Assert.That(enumerator.Reset).Throws<InvalidOperationException>();
        enumerator = collection.GetEnumerator();
        collection.Clear();
        await Assert.That(enumerator.MoveNext).Throws<InvalidOperationException>();
    }

    /// <summary>Mutable copies duplicate slots independently and frozen copies freeze every child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndependentSlotsAndFrozenGraphs()
    {
        TextEffect child = new() { PositionCount = SmallCount };
        TextEffectCollection collection = new([child, child]);
        var clone = collection.Clone();
        await Assert.That(ReferenceEquals(clone[0], clone[1])).IsFalse();
        await Assert.That(ReferenceEquals(clone[0], child)).IsFalse();
        var frozen = (TextEffectCollection)collection.GetAsFrozen();
        await Assert.That(frozen.IsFrozen).IsTrue();
        await Assert.That(frozen[0].IsFrozen).IsTrue();
        await Assert.That(child.IsFrozen).IsFalse();
        collection.Freeze();
        await Assert.That(child.IsFrozen).IsTrue();
        await Assert.That(((IList)collection).IsFixedSize).IsTrue();
        await Assert.That(() => collection.Remove(new())).Throws<InvalidOperationException>();
    }

    /// <summary>Constructors retain order and all insertion paths enforce their typed validation contracts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructionAndInsertionValidation()
    {
        await Assert.That(static () => new TextEffectCollection((IEnumerable<TextEffect>)null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new TextEffectCollection([null!])).Throws<ArgumentException>();
        TextEffect first = new();
        TextEffect second = new();
        TextEffectCollection collection = new();
        IList list = collection;
        await Assert.That(list.Add(first)).IsEqualTo(0);
        list.Insert(0, second);
        await Assert.That(ReferenceEquals(collection[0], second)).IsTrue();
        await Assert.That(ReferenceEquals(collection[1], first)).IsTrue();
        await Assert.That(() => collection.Insert(0, null!)).Throws<ArgumentException>();
        await Assert.That(() => collection[0] = null!).Throws<ArgumentException>();
        await Assert.That(() => list.Insert(0, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => list[0] = InvalidItem).Throws<ArgumentException>();
        collection.RemoveAt(0);
        await Assert.That(ReferenceEquals(collection[0], first)).IsTrue();
        TextEffectCollection empty = new(0);
        empty.CopyTo([], 0);
        await Assert.That(empty.Count).IsEqualTo(0);
    }
}
