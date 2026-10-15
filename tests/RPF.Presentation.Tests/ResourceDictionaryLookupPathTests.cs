// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises lookup-local paths across inline storage, overflow, graph sharing and reentry.</summary>
public sealed class ResourceDictionaryLookupPathTests
{
    /// <summary>The populated resource key.</summary>
    private const string PresentKey = "present";

    /// <summary>The absent resource key.</summary>
    private const string MissingKey = "missing";

    /// <summary>The inline path boundary.</summary>
    private const int InlineDepth = 8;

    /// <summary>The first overflow path depth.</summary>
    private const int OverflowDepth = InlineDepth + 1;

    /// <summary>A larger fallback path.</summary>
    private const int DeepDepth = 32;

    /// <summary>A substantially deeper cycle path.</summary>
    private const int VeryDeepDepth = 128;

    /// <summary>The shared leaf visits after both DAG branches miss.</summary>
    private const int ExpectedDagMissVisits = 2;

    /// <summary>Preserves local hits before cycles and restores an acyclic lookup after an actual failure.</summary>
    /// <param name="depth">The number of active dictionaries.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(InlineDepth)]
    [Arguments(OverflowDepth)]
    [Arguments(DeepDepth)]
    [Arguments(VeryDeepDepth)]
    public async Task DeepAndBoundaryCyclesPreserveLookupSemantics(int depth)
    {
        var root = Chain(depth, out var leaf);
        var expected = new object();
        leaf[PresentKey] = expected;
        var found = root[PresentKey];
        var missing = root.ContainsKey(MissingKey);
        leaf.MergedDictionaries.Add(root);
        var localBeforeCycle = root[PresentKey];
        await Assert.That(() => root.ContainsKey(MissingKey)).Throws<InvalidOperationException>();
        leaf.MergedDictionaries.Clear();
        var restored = root.ContainsKey(MissingKey);
        await Assert.That(ReferenceEquals(found, expected)).IsTrue();
        await Assert.That(ReferenceEquals(localBeforeCycle, expected)).IsTrue();
        await Assert.That(missing).IsFalse();
        await Assert.That(restored).IsFalse();
    }

    /// <summary>A shared DAG may revisit an already completed deep branch and still resolve reverse/local precedence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeepSharedDagPreservesReverseAndLocalPrecedence()
    {
        var shared = Chain(DeepDepth, out _);
        var first = new ResourceDictionary { [PresentKey] = "first" };
        var last = new ResourceDictionary();
        first.MergedDictionaries.Add(shared);
        last.MergedDictionaries.Add(shared);
        var root = new ResourceDictionary();
        root.MergedDictionaries.Add(first);
        root.MergedDictionaries.Add(last);
        var missing = root.ContainsKey(MissingKey);
        var throughMiss = root[PresentKey];
        last[PresentKey] = "last";
        var reverse = root[PresentKey];
        root[PresentKey] = "local";
        var local = root[PresentKey];
        await Assert.That(missing).IsFalse();
        await Assert.That(throughMiss).IsEqualTo("first");
        await Assert.That(reverse).IsEqualTo("last");
        await Assert.That(local).IsEqualTo("local");
    }

    /// <summary>Retains original ancestor-path visit counts instead of caching completed DAG nodes globally.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SharedDagHashVisitsMatchOriginalAncestorTraversal()
    {
        var shared = new ResourceDictionary { ["occupancy"] = new() };
        var first = new ResourceDictionary();
        var last = new ResourceDictionary();
        first.MergedDictionaries.Add(shared);
        last.MergedDictionaries.Add(shared);
        var root = new ResourceDictionary();
        root.MergedDictionaries.Add(first);
        root.MergedDictionaries.Add(last);
        var visits = 0;
        var key = new HashKey(() => visits++);
        var missing = root.ContainsKey(key);
        var missedVisits = visits;
        shared[key] = new();
        visits = 0;
        var hit = root.ContainsKey(key);
        var hitVisits = visits;
        _ = shared.Remove(key);
        shared.MergedDictionaries.Add(root);
        visits = 0;
        await Assert.That(() => root.ContainsKey(key)).Throws<InvalidOperationException>();
        await Assert.That(missing).IsFalse();
        await Assert.That(hit).IsTrue();
        await Assert.That(missedVisits).IsEqualTo(ExpectedDagMissVisits);
        await Assert.That(hitVisits).IsEqualTo(1);
        await Assert.That(visits).IsEqualTo(1);
    }

    /// <summary>An actual hash callback may reenter lookup or throw without corrupting another lookup's path.</summary>
    /// <param name="depth">The active path depth.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(InlineDepth)]
    [Arguments(DeepDepth)]
    public async Task HashCallbackReentryAndExactFailureLeavePathsIndependent(int depth)
    {
        var root = Chain(depth, out var leaf);
        Action? onHash = null;
        var key = new HashKey(() => onHash?.Invoke());
        var expected = new object();
        leaf[key] = expected;
        leaf["nested"] = expected;
        var nested = false;
        onHash = () =>
        {
            onHash = null;
            nested = ReferenceEquals(root["nested"], expected);
        };
        var outer = root[key];
        var failure = new InvalidOperationException("The actual key hash failed.");
        onHash = () => throw failure;
        Exception? actual = null;
        try
        {
            _ = root[key];
        }
        catch (Exception error)
        {
            actual = error;
        }

        onHash = null;
        var afterFailure = root[key];
        await Assert.That(nested).IsTrue();
        await Assert.That(ReferenceEquals(outer, expected)).IsTrue();
        await Assert.That(ReferenceEquals(actual, failure)).IsTrue();
        await Assert.That(ReferenceEquals(afterFailure, expected)).IsTrue();
    }

    /// <summary>Creates an actual merged path ending at a separately available leaf.</summary>
    /// <param name="depth">The number of active dictionaries.</param>
    /// <param name="leaf">The deepest scope.</param>
    /// <returns>The outermost scope.</returns>
    private static ResourceDictionary Chain(int depth, out ResourceDictionary leaf)
    {
        leaf = new();
        var root = leaf;
        for (var index = 1; index < depth; index++)
        {
            var parent = new ResourceDictionary();
            parent.MergedDictionaries.Add(root);
            root = parent;
        }

        return root;
    }

    /// <summary>Runs the supplied real callback when dictionary storage hashes this exact key.</summary>
    /// <param name="onHash">The readonly callback; its mutable test state is held outside the key.</param>
    private sealed class HashKey(Action onHash)
    {
        /// <inheritdoc/>
        public override bool Equals(object? obj) => ReferenceEquals(this, obj);

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            onHash();
            return 1;
        }
    }
}
