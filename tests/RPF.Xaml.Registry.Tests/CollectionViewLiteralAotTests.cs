// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Data;
using RPF;

namespace RPF.Validation;

/// <summary>Checks generated registration of a boxed literal without unrelated item registrations.</summary>
public sealed class CollectionViewLiteralAotTests
{
    /// <summary>A literal in an untyped source has its runtime item type registered.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BoxedLiteralRegistersItemType()
    {
        var view = new ListCollectionView(new ArrayList { 1 });
        await Assert.That(view).IsNotNull();
        await Assert.That(CollectionViewTypeRegistry.ResolveGenericItemType(typeof(ArrayList))).IsNull();
        await Assert.That(CollectionViewTypeRegistry.ResolveItemConstructor(typeof(int))).IsNull();
    }
}
