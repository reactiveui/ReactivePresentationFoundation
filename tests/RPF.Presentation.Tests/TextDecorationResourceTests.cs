// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Verifies decoration resource mutation, copies and collection contracts.</summary>
public sealed class TextDecorationResourceTests
{
    /// <summary>The custom pen width and offset.</summary>
    private const double CustomOffset = 2;

    /// <summary>The number of duplicate decorations.</summary>
    private const int DuplicateCount = 2;

    /// <summary>Verifies canonical defaults, recursive freezing and independent pen copies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecorationPropertiesCloneAndFreeze()
    {
        TextDecoration decoration = new();
        await Assert.That(decoration.Location).IsEqualTo(TextDecorationLocation.Underline);
        await Assert.That(decoration.Pen).IsNull();
        await Assert.That(decoration.PenOffsetUnit).IsEqualTo(TextDecorationUnit.FontRecommended);
        decoration.Pen = new(Brushes.Red, CustomOffset);
        decoration.PenOffset = CustomOffset;
        var clone = decoration.Clone();
        decoration.Pen.Thickness = 1;
        await Assert.That(clone.Pen?.Thickness).IsEqualTo(CustomOffset);
        await Assert.That(clone.PenOffset).IsEqualTo(CustomOffset);
        decoration.Freeze();
        await Assert.That(decoration.Pen.IsFrozen).IsTrue();
        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(() => clone.Location = (TextDecorationLocation)int.MaxValue).Throws<ArgumentException>();
        await Assert.That(() => clone.PenOffsetUnit = (TextDecorationUnit)int.MaxValue).Throws<ArgumentException>();
    }

    /// <summary>Verifies standard resources are shared and recursively frozen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StandardsAreSharedFrozenResources()
    {
        await Assert.That(ReferenceEquals(TextDecorations.Underline, TextDecorations.Underline)).IsTrue();
        await Assert.That(TextDecorations.Strikethrough.IsFrozen).IsTrue();
        await Assert.That(TextDecorations.Strikethrough[0].IsFrozen).IsTrue();
        await Assert.That(TextDecorations.Underline.Clear).Throws<InvalidOperationException>();
        var clone = TextDecorations.Underline.Clone();
        clone[0].Location = TextDecorationLocation.Baseline;
        await Assert.That(TextDecorations.Underline[0].Location).IsEqualTo(TextDecorationLocation.Underline);
    }

    /// <summary>Verifies clone-first value removal, duplicate matching and unchanged source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TryRemoveReturnsIndependentFilteredClone()
    {
        TextDecorationCollection source = [new TextDecoration(), new TextDecoration()];
        var removed = source.TryRemove([new TextDecoration()], out var result);
        await Assert.That(removed).IsTrue();
        await Assert.That(result.Count).IsEqualTo(0);
        await Assert.That(source.Count).IsEqualTo(DuplicateCount);
        var absent = source.TryRemove([new TextDecoration { Location = TextDecorationLocation.OverLine }], out var unchanged);
        await Assert.That(absent).IsFalse();
        await Assert.That(ReferenceEquals(source, unchanged)).IsFalse();
        unchanged[0].PenOffset = CustomOffset;
        await Assert.That(source[0].PenOffset).IsEqualTo(0);
        TextDecorationCollection penned = [new TextDecoration { Pen = new(Brushes.Red, CustomOffset) }];
        await Assert.That(penned.TryRemove(penned, out var pennedClone)).IsFalse();
        await Assert.That(pennedClone.Count).IsEqualTo(1);
    }

    /// <summary>Verifies notifications, versioning, nongeneric type guards and capacity validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionTracksChildChangesAndInvalidatesEnumeration()
    {
        TextDecorationCollection collection = [new TextDecoration()];
        var changes = 0;
        collection.Changed += (_, _) => changes++;
        collection[0].PenOffset = CustomOffset;
        await Assert.That(changes).IsGreaterThan(0);
        var enumerator = collection.GetEnumerator();
        _ = enumerator.MoveNext();
        collection.Add(new TextDecoration());
        await Assert.That(() => enumerator.MoveNext()).Throws<InvalidOperationException>();
        await Assert.That(() => ((IList)collection).Add(null)).Throws<ArgumentException>();
        await Assert.That(static () => new TextDecorationCollection(-1)).Throws<ArgumentOutOfRangeException>();
        collection.Freeze();
        await Assert.That(collection[0].IsFrozen).IsTrue();
    }
}
