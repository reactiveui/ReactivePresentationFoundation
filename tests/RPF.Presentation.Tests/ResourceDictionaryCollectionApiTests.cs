// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Verifies canonical merged collection identity and operational mutations.</summary>
public sealed class ResourceDictionaryCollectionApiTests
{
    /// <summary>The actual resource key.</summary>
    private const string ValueKey = "value";

    /// <summary>The first merged resource value.</summary>
    private const string FirstValue = "first";

    /// <summary>The dynamic width resource key.</summary>
    private const string WidthKey = "width";

    /// <summary>The initial actual consumer width.</summary>
    private const double FirstWidth = 11D;

    /// <summary>The replacement actual consumer width.</summary>
    private const double SecondWidth = 22D;

    /// <summary>The bounded lifetime collection attempts.</summary>
    private const int CollectionAttempts = 4;

    /// <summary>The bounded foreign mutation completion time.</summary>
    private const int ForeignMutationTimeoutSeconds = 5;

    /// <summary>Publishes the canonical getter signature while retaining one owned collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterUsesCanonicalCollectionReturnTypeAsync()
    {
        var property = typeof(ResourceDictionary).GetProperty(nameof(ResourceDictionary.MergedDictionaries))!;
        var owner = new ResourceDictionary();
        Collection<ResourceDictionary> collection = owner.MergedDictionaries;
        var stable = ReferenceEquals(collection, owner.MergedDictionaries);
        await Assert.That(property.PropertyType).IsEqualTo(typeof(Collection<ResourceDictionary>));
        await Assert.That(property.GetMethod!.ReturnType).IsEqualTo(typeof(Collection<ResourceDictionary>));
        await Assert.That(stable).IsTrue();
    }

    /// <summary>Generic and non-generic operations preserve the published reverse-precedence snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage(
        "Performance",
        "CA1859",
        Justification = "Intentional ICollection dispatch verifies the canonical collection contract.")]
    public async Task CanonicalInterfacesMutateActualLookupAsync()
    {
        var owner = new ResourceDictionary();
        Collection<ResourceDictionary> collection = owner.MergedDictionaries;
        ICollection<ResourceDictionary> generic = collection;
        IList untyped = collection;
        var first = new ResourceDictionary { [ValueKey] = FirstValue };
        var second = new ResourceDictionary { [ValueKey] = "second" };
        generic.Add(first);
        var inserted = untyped.Add(second);
        var lastWins = owner[ValueKey];
        collection[1] = first;
        var replaced = owner[ValueKey];
        collection.RemoveAt(1);
        var afterRemoval = owner[ValueKey];
        var copied = new ResourceDictionary[1];
        generic.CopyTo(copied, 0);
        var firstCopied = ReferenceEquals(copied[0], first);
        generic.Clear();
        var missing = owner.ContainsKey(ValueKey);
        await Assert.That(inserted).IsEqualTo(1);
        await Assert.That(lastWins).IsEqualTo("second");
        await Assert.That(replaced).IsEqualTo(FirstValue);
        await Assert.That(afterRemoval).IsEqualTo(FirstValue);
        await Assert.That(firstCopied).IsTrue();
        await Assert.That(missing).IsFalse();
    }

    /// <summary>Failed and absent mutations preserve actual contents and notification count.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedMutationsAndMissingRemovalDoNotPublishChangesAsync()
    {
        var owner = new ResourceDictionary();
        Collection<ResourceDictionary> collection = owner.MergedDictionaries;
        IList untyped = collection;
        var actual = new ResourceDictionary();
        collection.Add(actual);
        var notifications = 0;
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, _) => notifications++;
        var missingRemoved = collection.Remove(new());
        await Assert.That(() => untyped.Add("wrong type")).Throws<ArgumentException>();
        await Assert.That(() => collection.RemoveAt(1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(missingRemoved).IsFalse();
        await Assert.That(notifications).IsEqualTo(0);
        await Assert.That(collection.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(collection[0], actual)).IsTrue();
    }

    /// <summary>Canonical mutations refresh an actual dynamic consumer across foreign dictionary mutation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignMutationInvalidatesActualOwnerReadAsync()
    {
        var target = new FrameworkElement();
        target.SetResourceReference(FrameworkElement.WidthProperty, WidthKey);
        Collection<ResourceDictionary> collection = target.Resources.MergedDictionaries;
        collection.Add(new() { [WidthKey] = FirstWidth });
        var before = target.Width;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                collection.Add(new() { [WidthKey] = SecondWidth });
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(ForeignMutationTimeoutSeconds)))
        {
            throw new TimeoutException("The foreign resource collection mutation did not finish.");
        }

        var after = target.Width;
        collection.Clear();
        var cleared = double.IsNaN(target.Width);
        await Assert.That(failure).IsNull();
        await Assert.That(before).IsEqualTo(FirstWidth);
        await Assert.That(after).IsEqualTo(SecondWidth);
        await Assert.That(cleared).IsTrue();
    }

    /// <summary>Cycles remain errors and recovery preserves actual lookup snapshots.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanonicalCollectionPreservesCycleDetectionAndRecoveryAsync()
    {
        var root = new ResourceDictionary();
        var child = new ResourceDictionary();
        Collection<ResourceDictionary> collection = root.MergedDictionaries;
        collection.Add(child);
        child.MergedDictionaries.Add(root);
        await Assert.That(() => root.ContainsKey("missing")).Throws<InvalidOperationException>();
        child.MergedDictionaries.Clear();
        child[ValueKey] = "restored";
        await Assert.That(root[ValueKey]).IsEqualTo("restored");
    }

    /// <summary>Source replacement retains the canonical collection object and publishes new merged scopes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceReplacementRetainsOwnedCollectionAsync()
    {
        var source = new Uri("collection-api-source.xaml", UriKind.Relative);
        ResourceDictionary.RegisterSource(source, static () =>
        {
            var loaded = new ResourceDictionary();
            loaded.MergedDictionaries.Add(new() { [ValueKey] = "loaded" });
            return loaded;
        });
        var owner = new ResourceDictionary();
        Collection<ResourceDictionary> collection = owner.MergedDictionaries;
        collection.Add(new() { [ValueKey] = "old" });
        owner.Source = source;
        var loadedValue = owner[ValueKey];
        var sameCollection = ReferenceEquals(collection, owner.MergedDictionaries);
        owner.Clear();
        collection.Clear();
        await Assert.That(loadedValue).IsEqualTo("loaded");
        await Assert.That(sameCollection).IsTrue();
        await Assert.That(collection.Count).IsEqualTo(0);
        await Assert.That(owner.ContainsKey(ValueKey)).IsFalse();
    }

    /// <summary>Long-lived merged scopes do not retain an abandoned dynamic consumer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MergedScopeDoesNotRetainAbandonedConsumerAsync()
    {
        var scope = new ResourceDictionary { [WidthKey] = FirstWidth };
        var consumer = CreateConsumer(scope);
        for (var attempt = 0; attempt < CollectionAttempts && consumer.IsAlive; attempt++)
        {
            CollectAbandonedConsumer();
        }

        scope[WidthKey] = SecondWidth;
        var released = !consumer.IsAlive;
        GC.KeepAlive(scope);
        await Assert.That(released).IsTrue();
    }

    /// <summary>Establishes that only a weak subscription remains to the abandoned consumer.</summary>
    [SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "Deterministic collection verifies actual weak resource-consumer lifetime in this test.")]
    private static void CollectAbandonedConsumer()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Creates and abandons a real resource consumer outside the collection assertion frame.</summary>
    /// <param name="scope">The separately retained resource scope.</param>
    /// <returns>The consumer's weak identity.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateConsumer(ResourceDictionary scope)
    {
        var target = new FrameworkElement();
        target.Resources.MergedDictionaries.Add(scope);
        target.SetResourceReference(FrameworkElement.WidthProperty, WidthKey);
        _ = target.Width;
        return new(target);
    }
}
