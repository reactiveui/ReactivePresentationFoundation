// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the public contract of <see cref="EventPrivateKey"/>.</summary>
public sealed class EventPrivateKeyTests
{
    /// <summary>Verifies that each key is a distinct instance.</summary>
    /// <returns>A task that completes when the checks pass.</returns>
    [Test]
    public async Task EachKeyIsDistinctInstance()
    {
        var first = new EventPrivateKey();
        var second = new EventPrivateKey();

        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(first.GetType()).IsEqualTo(typeof(EventPrivateKey));
    }

    /// <summary>Verifies that the type is an unsealed public class, as in WPF.</summary>
    /// <returns>A task that completes when the checks pass.</returns>
    [Test]
    public async Task TypeIsUnsealedPublicClass()
    {
        await Assert.That(typeof(EventPrivateKey).IsSealed).IsFalse();
        await Assert.That(typeof(EventPrivateKey).IsAbstract).IsFalse();
        await Assert.That(typeof(EventPrivateKey).IsClass).IsTrue();
    }
}
