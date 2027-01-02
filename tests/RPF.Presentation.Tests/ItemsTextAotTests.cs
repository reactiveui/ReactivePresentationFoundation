// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.ItemsTextAot.Tests;

/// <summary>Checks the compiled item text boundary metadata path through inherited attributes.</summary>
public sealed class ItemsTextAotTests
{
    /// <summary>Inherited trim metadata remains visible for statically named types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttributeChecksPreserveInheritedTrimBehavior()
    {
        await Assert.That(Attribute.IsDefined(typeof(Derived), typeof(TrimSurroundingWhitespaceAttribute), true)).IsTrue();
        await Assert.That(Attribute.IsDefined(typeof(Plain), typeof(TrimSurroundingWhitespaceAttribute), true)).IsFalse();
    }

    /// <summary>A type with a trim attribute.</summary>
    [TrimSurroundingWhitespace]
    public class Trimmed
    {
        /// <summary>Gets a stable marker.</summary>
        public int Marker => 1;
    }

    /// <summary>An indirectly attributed type.</summary>
    public sealed class Derived : Trimmed;

    /// <summary>An unannotated type.</summary>
    public sealed class Plain
    {
        /// <summary>Gets a stable marker.</summary>
        public int Marker => 1;
    }
}
