// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Presentation.Tests;

/// <summary>Verifies accepted raw Source commits before a later dictionary-key failure.</summary>
public sealed partial class ResourceDictionaryInitializationTests
{
    /// <summary>A failed Source retains accepted raw edits and their generation without publishing a completed load.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PartialSourceFailureRetainsAcceptedPrefixAndInvalidatesActualConsumer()
    {
        const string oldKey = "removed-before-source-failure";
        var oldSource = new Uri($"resource-initialization/old-{Guid.NewGuid():N}.xaml", UriKind.Relative);
        var oldContent = new ResourceDictionary { [ValueKey] = FirstValue, [oldKey] = FirstValue };
        ResourceDictionary.RegisterSource(oldSource, () => oldContent);
        var dictionary = new ResourceDictionary { Source = oldSource };
        var consumer = new TextBlock();
        consumer.Resources.MergedDictionaries.Add(dictionary);
        consumer.SetResourceReference(TextBlock.TextProperty, ValueKey);
        var initial = consumer.Text;
        var expected = new InvalidOperationException("Expected late Source key failure.");
        var key = new SourceFailureKey(expected);
        var loaded = new ResourceDictionary { [ValueKey] = LastValue };
        loaded.Add(key, new());
        var source = new Uri($"resource-initialization/failing-{Guid.NewGuid():N}.xaml", UriKind.Relative);
        ResourceDictionary.RegisterSource(source, () =>
        {
            key.Armed = true;
            return loaded;
        });
        var notifications = 0;
        using var subscription = new ChangeSubscription((_, _) => notifications++);
        dictionary.BeginInit();
        var failure = Capture(() => dictionary.Source = source);
        var observed = consumer.Text;
        var acceptedPrefix = dictionary[ValueKey];
        var oldRemoved = !dictionary.Contains(oldKey);
        var remainingCount = dictionary.Count;
        var previousIdentity = dictionary.Source;
        var during = notifications;
        var stillActive = Capture(dictionary.BeginInit);
        dictionary.EndInit();
        await Assert.That(initial).IsEqualTo(FirstValue);
        await Assert.That(ReferenceEquals(failure, expected)).IsTrue();
        await Assert.That(observed).IsEqualTo(LastValue);
        await Assert.That(acceptedPrefix).IsEqualTo(LastValue);
        await Assert.That(oldRemoved).IsTrue();
        await Assert.That(remainingCount).IsEqualTo(1);
        await Assert.That(ReferenceEquals(previousIdentity, oldSource)).IsTrue();
        await Assert.That(during).IsEqualTo(0);
        await Assert.That(stillActive is InvalidOperationException).IsTrue();
        await Assert.That(notifications).IsEqualTo(1);
    }

    /// <summary>Throws its original error only after the factory arms the already populated dictionary.</summary>
    /// <param name="failure">The exact error to propagate from the subsequent receiving dictionary write.</param>
    private sealed class SourceFailureKey(Exception failure)
    {
        /// <summary>The stable unarmed hash used to populate the source fixture.</summary>
        private const int UnarmedHash = 7;

        /// <summary>Gets or sets whether a later raw dictionary insertion fails.</summary>
        internal bool Armed { get; set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => ReferenceEquals(this, obj);

        /// <inheritdoc/>
        [SuppressMessage("Design", "SST1482", Justification = "The adversarial key intentionally arms a later insertion failure after source population.")]
        [SuppressMessage("Design", "SST1485", Justification = "The original hash exception is the real partial-Source failure this test must preserve.")]
        public override int GetHashCode() => Armed ? throw failure : UnarmedHash;
    }
}
