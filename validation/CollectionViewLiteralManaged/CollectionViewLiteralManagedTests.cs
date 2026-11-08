// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Data;

namespace RPF.Validation;

/// <summary>Checks generated literal item registrations through the real collection view.</summary>
public sealed class CollectionViewLiteralManagedTests
{
    /// <summary>The enum item has no explicit parameterless constructor.</summary>
    public enum LiteralItem
    {
        /// <summary>A non-null boxed enum value.</summary>
        First,
    }

    /// <summary>An untyped source infers its literal item without enabling reflection fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiteralRepresentativeHasNoAddNewConstructor()
    {
        var view = new ListCollectionView(new ArrayList { LiteralItem.First });
        await Assert.That(view.CanAddNew).IsFalse();
    }

    /// <summary>A boxed integer literal also has no explicit parameterless constructor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BoxedIntegerLiteralHasNoAddNewConstructor()
    {
        var view = new ListCollectionView(new ArrayList { 1 });
        await Assert.That(view.CanAddNew).IsFalse();
    }
}
