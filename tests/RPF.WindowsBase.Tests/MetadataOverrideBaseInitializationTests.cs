// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

namespace RPF.WindowsBase.Tests;

/// <summary>
/// Verifies a type that overrides metadata in its static constructor merges with what its base type overrides in its own static
/// constructor, although the runtime runs the constructor of the derived type first.
/// </summary>
public sealed class MetadataOverrideBaseInitializationTests
{
    /// <summary>The default the middle type gives the property.</summary>
    private const int MiddleDefault = 7;

    /// <summary>Verifies the default of the base type is inherited by an override that only adds a callback, when the derived type is used first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverrideSeesTheMetadataOfItsBaseType()
    {
        var leaf = new Leaf();
        var metadata = Root.LevelProperty.GetMetadata(typeof(Leaf));

        await Assert.That(leaf.GetValue(Root.LevelProperty)).IsEqualTo(MiddleDefault);
        await Assert.That(metadata.DefaultValue).IsEqualTo(MiddleDefault);
        await Assert.That(metadata.CoerceValueCallback).IsNotNull();
        await Assert.That(Root.LevelProperty.GetMetadata(typeof(Root)).DefaultValue).IsEqualTo(0);
    }

    /// <summary>The type that registers the property.</summary>
    private class Root : DependencyObject
    {
        /// <summary>Identifies the property.</summary>
        internal static readonly DependencyProperty LevelProperty =
            DependencyProperty.Register("Level", typeof(int), typeof(Root), new(0));
    }

    /// <summary>A type that changes the default of the property in its static constructor.</summary>
    private class Middle : Root
    {
        /// <summary>Initializes static members of the <see cref="Middle"/> class.</summary>
        static Middle() => LevelProperty.OverrideMetadata(typeof(Middle), new(MiddleDefault));
    }

    /// <summary>A type that only adds a coercion to the property in its static constructor, which runs before the one of its base type.</summary>
    private sealed class Leaf : Middle
    {
        /// <summary>Initializes static members of the <see cref="Leaf"/> class.</summary>
        static Leaf() => LevelProperty.OverrideMetadata(typeof(Leaf), new PropertyMetadata { CoerceValueCallback = static (_, value) => value });
    }
}
