// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Presentation.Tests;

/// <summary>Verifies portable dictionary composition and compiled sources.</summary>
public sealed class ResourceDictionaryTests
{
    /// <summary>Source factory recursion fails without overflowing the stack.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SourceRejectsRecursiveFactories()
    {
        var uri = new Uri("recursive-resource-test.xaml", UriKind.Relative);
        ResourceDictionary.RegisterSource(uri, () => new() { Source = uri });
        await Assert.That(() => new ResourceDictionary { Source = uri }).Throws<InvalidOperationException>();
    }

    /// <summary>Local resources win over the last merged dictionary.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MergedDictionariesUseReverseOrderAndLocalPrecedence()
    {
        const string ResourceKey = "color";
        var resources = new ResourceDictionary();
        resources.MergedDictionaries.Add(new() { [ResourceKey] = "first" });
        resources.MergedDictionaries.Add(new() { [ResourceKey] = "last" });
        var merged = resources[ResourceKey];
        resources[ResourceKey] = "local";
        var local = resources[ResourceKey];
        await Assert.That(merged).IsEqualTo("last");
        await Assert.That(local).IsEqualTo("local");
        await Assert.That(resources.Count).IsEqualTo(1);
    }

    /// <summary>Compiled sources load through explicit factories while unregistered app resources use URI resolution.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SourceLoadsRegisteredFactoryAndRejectsMissingSource()
    {
        const int Answer = 42;
        var uri = new Uri("resource-test.xaml", UriKind.Relative);
        ResourceDictionary.RegisterSource(uri, static () => new() { ["answer"] = Answer });
        var resources = new ResourceDictionary { Source = uri };
        await Assert.That(resources["answer"]).IsEqualTo(Answer);
        await Assert.That(static () => new ResourceDictionary { Source = new("unregistered.xaml", UriKind.Relative) }).Throws<IOException>();
    }

    /// <summary>Cycles are rejected and shared merged dictionaries remain valid.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LookupDetectsCyclesWithoutRejectingSharedDictionaries()
    {
        var shared = new ResourceDictionary();
        var first = new ResourceDictionary();
        var second = new ResourceDictionary();
        first.MergedDictionaries.Add(shared);
        second.MergedDictionaries.Add(shared);
        var root = new ResourceDictionary();
        root.MergedDictionaries.Add(first);
        root.MergedDictionaries.Add(second);
        var missing = root.ContainsKey("missing");
        shared.MergedDictionaries.Add(root);
        await Assert.That(missing).IsFalse();
        await Assert.That(() => root.ContainsKey("missing")).Throws<InvalidOperationException>();
    }

    /// <summary>Source replacement replaces merged entries and explicit clearing removes loaded resources.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SourceReplacementLoadsMergedResourcesAndExplicitClearRemovesEntries()
    {
        const string ResourceKey = "source-entry";
        var source = new Uri("merged-source-resource-test.xaml", UriKind.Relative);
        ResourceDictionary.RegisterSource(source, static () =>
        {
            var dictionary = new ResourceDictionary();
            dictionary.MergedDictionaries.Add(new() { [ResourceKey] = "merged" });
            return dictionary;
        });
        var resources = new ResourceDictionary { ["obsolete"] = "old" };
        resources.Source = source;
        var merged = resources[ResourceKey];
        var sourceIdentity = resources.Source;
        var obsolete = resources.ContainsKey("obsolete");
        resources.Clear();
        resources.MergedDictionaries.Clear();
        var removed = resources.ContainsKey(ResourceKey);
        await Assert.That(merged).IsEqualTo("merged");
        await Assert.That(sourceIdentity).IsEqualTo(source);
        await Assert.That(obsolete).IsFalse();
        await Assert.That(removed).IsFalse();
        await Assert.That(resources.Source).IsSameReferenceAs(source);
    }
}
