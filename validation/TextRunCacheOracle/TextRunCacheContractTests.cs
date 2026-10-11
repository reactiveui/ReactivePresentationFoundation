// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media.TextFormatting;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace TextRunCacheOracle;

/// <summary>Public cache operations that do not require a text formatter.</summary>
public sealed class TextRunCacheContractTests
{
    /// <summary>Construction creates an independent cache with the WPF public type shape.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConstructorCreatesIndependentPublicSealedObjects()
    {
        var first = new TextRunCache();
        var second = new TextRunCache();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(typeof(TextRunCache).IsPublic).IsTrue();
        await Assert.That(typeof(TextRunCache).IsSealed).IsTrue();
        await Assert.That(typeof(TextRunCache).BaseType).IsEqualTo(typeof(object));
    }

    /// <summary>An unpopulated cache accepts all edit indices and counts without validation.</summary>
    /// <param name="invalidateFirst">Whether to invalidate the fresh cache before each change.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ChangeOnEmptyCacheAcceptsExtremeArguments(bool invalidateFirst)
    {
        int[] values = [int.MinValue, -1, 0, 1, int.MaxValue];
        foreach (var index in values)
        {
            foreach (var addition in values)
            {
                foreach (var removal in values)
                {
                    var cache = new TextRunCache();
                    if (invalidateFirst)
                    {
                        cache.Invalidate();
                    }

                    await Assert.That(() => cache.Change(index, addition, removal)).ThrowsNothing();
                }
            }
        }
    }

    /// <summary>Repeated invalidation and changes remain safe throughout an empty cache lifetime.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RepeatedInvalidationAndChangesAreSafe()
    {
        const int iterations = 32;
        var cache = new TextRunCache();
        await Assert.That(() =>
        {
            for (var iteration = 0; iteration < iterations; iteration++)
            {
                cache.Invalidate();
                cache.Invalidate();
                cache.Change(int.MaxValue, int.MinValue, -1);
                cache.Change(int.MinValue, int.MaxValue, int.MaxValue);
                cache.Invalidate();
            }
        }).ThrowsNothing();
    }
}
