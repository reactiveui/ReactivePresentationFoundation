// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks that property-group indexers follow the registered type metadata when reflection discovery is off.</summary>
[NotInParallel]
public sealed class PropertyGroupRegisteredIndexerTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>A type whose properties were registered finds its indexer without reflection discovery.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredTypeFindsItsIndexerWhenReflectionIsOff()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(RegisteredIndexedItem));
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var group = new PropertyGroupDescription("[token]");

            await Assert.That(group.GroupNameFromItem(new RegisteredIndexedItem(), 0, CultureInfo.InvariantCulture)).IsEqualTo((object)"token");
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A type that was never registered gives no group name when reflection discovery is off.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnregisteredTypeGivesNoGroupWhenReflectionIsOff()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var group = new PropertyGroupDescription("[token]");

            var name = group.GroupNameFromItem(new UnregisteredIndexedItem(), 0, CultureInfo.InvariantCulture);

            await Assert.That(ReferenceEquals(name, DependencyProperty.UnsetValue)).IsTrue();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>An object with a string indexer whose type is registered.</summary>
    public sealed class RegisteredIndexedItem
    {
        /// <summary>Returns the converted index text.</summary>
        /// <param name="key">The converted key.</param>
        /// <returns>The key text.</returns>
        public string this[string key] => key;
    }

    /// <summary>An object with a string indexer whose type is never registered.</summary>
    public sealed class UnregisteredIndexedItem
    {
        /// <summary>Returns the converted index text.</summary>
        /// <param name="key">The converted key.</param>
        /// <returns>The key text.</returns>
        public string this[string key] => key;
    }
}
