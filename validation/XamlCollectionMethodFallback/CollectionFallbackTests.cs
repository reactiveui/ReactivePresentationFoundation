// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF;

namespace RPF.XamlCollectionMethodFallback.Tests;

/// <summary>Checks the default unrestricted collection lookup.</summary>
public sealed class CollectionFallbackTests
{
    /// <summary>The default path finds methods without registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultReflectionDoesNotRequireRegistration()
    {
        await Assert.That(XamlCollectionMethodRegistry.ReflectionFallbackEnabled).IsTrue();
        await Assert.That(XamlCollectionMethodRegistry.HasAddMethod(typeof(Unregistered), 1)).IsTrue();
        await Assert.That(XamlCollectionMethodRegistry.HasAddMethod(typeof(Unregistered), 0)).IsFalse();
    }

    /// <summary>A collection type deliberately not registered.</summary>
    public sealed class Unregistered
    {
        /// <summary>Adds a value.</summary>
        /// <param name="value">The value.</param>
        public void Add(string value) => ArgumentNullException.ThrowIfNull(value);
    }
}
