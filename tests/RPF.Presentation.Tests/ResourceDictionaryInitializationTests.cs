// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies owner-scoped resource publication without implying transaction or URI support.</summary>
[NotInParallel]
public sealed partial class ResourceDictionaryInitializationTests
{
    /// <summary>The number of two completed notifications.</summary>
    private const int TwoNotifications = 2;

    /// <summary>The outer Source, merged and later End publications.</summary>
    private const int ThreeNotifications = 3;

    /// <summary>The actual resource expression key.</summary>
    private const string ValueKey = "initialization-value";

    /// <summary>The first accepted resource value.</summary>
    private const string FirstValue = "first";

    /// <summary>The latest accepted resource value.</summary>
    private const string LastValue = "last";

    /// <summary>Direct and interface calls reject duplicate phases and settle empty phases.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "CA1859", Justification = "Verifies canonical ISupportInitialize interface dispatch.")]
    public async Task DirectAndInterfacePhasesSettleAndRejectInvalidTransitions()
    {
        var dictionary = new ResourceDictionary();
        ISupportInitialize initialization = dictionary;
        var notifications = 0;
        using var subscription = new ChangeSubscription((_, _) => notifications++);
        dictionary.BeginInit();
        var duplicate = Capture(initialization.BeginInit);
        initialization.EndInit();
        var unmatched = Capture(dictionary.EndInit);
        initialization.BeginInit();
        dictionary.EndInit();
        await Assert.That(duplicate is InvalidOperationException).IsTrue();
        await Assert.That(unmatched is InvalidOperationException).IsTrue();
        await Assert.That(notifications).IsEqualTo(TwoNotifications);
    }

    /// <summary>All accepted local operations remain visible while their publication is deferred.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalMutationsRemainVisibleAndPublishOnceAtEnd()
    {
        var dictionary = new ResourceDictionary();
        var notifications = 0;
        using var subscription = new ChangeSubscription((_, _) => notifications++);
        dictionary.BeginInit();
        dictionary.Add(ValueKey, FirstValue);
        var first = dictionary[ValueKey];
        dictionary[ValueKey] = LastValue;
        var latest = dictionary[ValueKey];
        var removed = ((ICollection<KeyValuePair<object, object>>)dictionary).Remove(new(ValueKey, LastValue));
        dictionary.Add(ValueKey, FirstValue);
        dictionary.Remove(ValueKey);
        dictionary.Add(ValueKey, LastValue);
        dictionary.Clear();
        var cleared = dictionary.Count == 0;
        var during = notifications;
        dictionary.EndInit();
        await Assert.That(first).IsEqualTo(FirstValue);
        await Assert.That(latest).IsEqualTo(LastValue);
        await Assert.That(removed && cleared).IsTrue();
        await Assert.That(during).IsEqualTo(0);
        await Assert.That(notifications).IsEqualTo(1);
    }

    /// <summary>Failed writes retain earlier accepted edits and do not leave initialization stuck.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedBodyRetainsAcceptedEditsAndCanBeSettled()
    {
        var dictionary = new ResourceDictionary();
        var notifications = 0;
        using var subscription = new ChangeSubscription((_, _) => notifications++);
        dictionary.BeginInit();
        dictionary.Add(ValueKey, FirstValue);
        var failure = Capture(() => dictionary.Add(ValueKey, LastValue));
        var beforeEnd = notifications;
        dictionary.EndInit();
        await Assert.That(failure is ArgumentException).IsTrue();
        await Assert.That(dictionary[ValueKey]).IsEqualTo(FirstValue);
        await Assert.That(beforeEnd).IsEqualTo(0);
        await Assert.That(notifications).IsEqualTo(1);
    }

    /// <summary>Merged snapshots and collection extension callbacks remain visible inside a phase.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MergedMutationsPublishSnapshotsAndImmediateCollectionCallbacks()
    {
        var dictionary = new ResourceDictionary();
        var first = new ResourceDictionary { [ValueKey] = FirstValue };
        var last = new ResourceDictionary { [ValueKey] = LastValue };
        var notifications = 0;
        var callbacks = 0;
        var changes = new List<NotifyCollectionChangedEventArgs>();
        var collection = (ObservableCollection<ResourceDictionary>)dictionary.MergedDictionaries;
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, arguments) =>
        {
            callbacks++;
            changes.Add(arguments);
        };
        using var subscription = new ChangeSubscription((_, _) => notifications++);
        dictionary.BeginInit();
        collection.Add(first);
        collection.Add(last);
        var beforeMove = dictionary[ValueKey];
        collection.Move(1, 0);
        var afterMove = dictionary[ValueKey];
        collection[0] = first;
        collection.RemoveAt(1);
        collection.Clear();
        var callbacksDuring = callbacks;
        var publicationsDuring = notifications;
        dictionary.EndInit();
        await Assert.That(beforeMove).IsEqualTo(LastValue);
        await Assert.That(afterMove).IsEqualTo(FirstValue);
        await Assert.That(callbacksDuring).IsEqualTo(MergedMutationCount);
        await Assert.That(publicationsDuring).IsEqualTo(0);
        await Assert.That(notifications).IsEqualTo(1);
        await Assert.That(dictionary.Contains(ValueKey)).IsFalse();
        await AssertAddedChange(changes[0], first);
        await AssertMovedChange(OnlyChange(changes, NotifyCollectionChangedAction.Move), last);
        await AssertReplacedChange(OnlyChange(changes, NotifyCollectionChangedAction.Replace), first, last);
        await AssertRemovedChange(OnlyChange(changes, NotifyCollectionChangedAction.Remove), first);
        await AssertResetChange(OnlyChange(changes, NotifyCollectionChangedAction.Reset));
    }

    /// <summary>Normal merged publication stays between property and collection notifications.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MergedCallbackOrderingRemainsPropertyThenGlobalThenCollection()
    {
        var dictionary = new ResourceDictionary();
        var collection = dictionary.MergedDictionaries;
        var order = new List<string>();
        ((INotifyPropertyChanged)collection).PropertyChanged += (_, _) => order.Add("property");
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, _) => order.Add("collection");
        using var subscription = new ChangeSubscription((_, _) => order.Add("global"));
        collection.Add(new());
        await Assert.That(string.Join(',', order)).IsEqualTo("property,property,global,collection");
    }

    /// <summary>The original internal listener still participates in ObservableCollection reentrancy checks.</summary>
    /// <param name="externalListener">Whether an external listener makes reentrant edits unsupported.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GlobalCallbackRetainsOriginalCollectionReentrancyPolicy(bool externalListener)
    {
        var dictionary = new ResourceDictionary();
        var collection = dictionary.MergedDictionaries;
        var first = new ResourceDictionary();
        var nested = new ResourceDictionary();
        var externalCalls = 0;
        if (externalListener)
        {
            ((INotifyCollectionChanged)collection).CollectionChanged += (_, _) => externalCalls++;
        }

        var attempted = false;
        Exception? nestedFailure = null;
        using var subscription = new ChangeSubscription((_, _) =>
        {
            if (attempted)
            {
                return;
            }

            attempted = true;
            nestedFailure = Capture(() => collection.Add(nested));
        });
        collection.Add(first);
        await Assert.That(attempted).IsTrue();
        await Assert.That(externalListener ? nestedFailure is InvalidOperationException : nestedFailure is null).IsTrue();
        await Assert.That(collection.Count).IsEqualTo(externalListener ? 1 : TwoNotifications);
        await Assert.That(externalCalls).IsEqualTo(externalListener ? 1 : 0);
        if (externalListener)
        {
            return;
        }

        await Assert.That(ReferenceEquals(collection[1], nested)).IsTrue();
    }

    /// <summary>A property callback cannot retroactively change the accepted mutation's publication decision.</summary>
    /// <param name="closeDuringCallback">Whether the callback closes an existing phase instead of opening a new one.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PropertyCallbackPhaseChangePreservesCommitTimeDecision(bool closeDuringCallback)
    {
        var dictionary = new ResourceDictionary();
        var collection = dictionary.MergedDictionaries;
        var notifications = 0;
        var changedPhase = false;
        ((INotifyPropertyChanged)collection).PropertyChanged += (_, _) =>
        {
            if (changedPhase)
            {
                return;
            }

            changedPhase = true;
            if (closeDuringCallback)
            {
                dictionary.EndInit();
            }
            else
            {
                dictionary.BeginInit();
            }
        };
        using var subscription = new ChangeSubscription((_, _) => notifications++);
        if (closeDuringCallback)
        {
            dictionary.BeginInit();
        }

        collection.Add(new());
        var afterCallbacks = notifications;
        if (!closeDuringCallback)
        {
            dictionary.EndInit();
        }

        await Assert.That(changedPhase).IsTrue();
        await Assert.That(afterCallbacks).IsEqualTo(1);
        await Assert.That(notifications).IsEqualTo(closeDuringCallback ? 1 : TwoNotifications);
    }

    /// <summary>Source raw and late identity commits each retain their phase decision across merged callbacks.</summary>
    /// <param name="closeDuringCallback">Whether the callback ends the phase instead of beginning one.</param>
    /// <param name="clearSource">Whether Source clears storage instead of loading a registered factory.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task SourceCommitDecisionsSurviveMergedPhaseChanges(bool closeDuringCallback, bool clearSource)
    {
        var dictionary = new ResourceDictionary { [ValueKey] = FirstValue };
        var loaded = new ResourceDictionary { [ValueKey] = LastValue };
        var source = new Uri($"resource-initialization/{Guid.NewGuid():N}.xaml", UriKind.Relative);
        ResourceDictionary.RegisterSource(source, () => loaded);
        var notifications = 0;
        var changedPhase = false;
        ((INotifyPropertyChanged)dictionary.MergedDictionaries).PropertyChanged += (_, _) =>
        {
            if (changedPhase)
            {
                return;
            }

            changedPhase = true;
            if (closeDuringCallback)
            {
                dictionary.EndInit();
            }
            else
            {
                dictionary.BeginInit();
            }
        };
        using var subscription = new ChangeSubscription((_, _) => notifications++);
        if (closeDuringCallback)
        {
            dictionary.BeginInit();
        }

        dictionary.Source = clearSource ? null : source;
        var afterSource = notifications;
        var sourceRetained = ReferenceEquals(dictionary.Source, clearSource ? null : source);
        var valueRetained = clearSource ? !dictionary.Contains(ValueKey) : Equals(dictionary[ValueKey], LastValue);
        if (!closeDuringCallback)
        {
            dictionary.EndInit();
        }

        await Assert.That(changedPhase && sourceRetained && valueRetained).IsTrue();
        await Assert.That(afterSource).IsEqualTo(TwoNotifications);
        await Assert.That(notifications).IsEqualTo(closeDuringCallback ? TwoNotifications : ThreeNotifications);
    }

    /// <summary>A late accepted Source identity invalidates a cache refreshed by an earlier End callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceIdentityAfterReentrantEndRefreshesActualValueHookConsumer()
    {
        var dictionary = new SourceAwareDictionary { [ValueKey] = FirstValue };
        var loaded = new ResourceDictionary { [ValueKey] = LastValue };
        var source = new Uri($"resource-initialization/{Guid.NewGuid():N}.xaml", UriKind.Relative);
        ResourceDictionary.RegisterSource(source, () => loaded);
        var consumer = new TextBlock();
        consumer.Resources.MergedDictionaries.Add(dictionary);
        consumer.SetResourceReference(TextBlock.TextProperty, ValueKey);
        var initial = consumer.Text;
        var ended = false;
        string? duringEnd = null;
        ((INotifyPropertyChanged)dictionary.MergedDictionaries).PropertyChanged += (_, _) =>
        {
            if (ended)
            {
                return;
            }

            ended = true;
            dictionary.EndInit();
            duringEnd = consumer.Text;
        };
        dictionary.BeginInit();
        dictionary.Source = source;
        var latest = consumer.Text;
        await Assert.That(ended).IsTrue();
        await Assert.That(initial).IsEqualTo(FirstValue);
        await Assert.That(duringEnd).IsEqualTo(FirstValue);
        await Assert.That(latest).IsEqualTo(source.OriginalString);
    }

    /// <summary>An unrelated owner still publishes and actual dynamic resources see accepted intermediate edits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnrelatedDictionaryPublishesDuringAnotherOwnersPhase()
    {
        var dictionary = new ResourceDictionary { [ValueKey] = FirstValue };
        var other = new ResourceDictionary();
        var consumer = new TextBlock();
        consumer.Resources.MergedDictionaries.Add(dictionary);
        consumer.SetResourceReference(TextBlock.TextProperty, ValueKey);
        var initial = consumer.Text;
        var notifications = 0;
        using var subscription = new ChangeSubscription((_, _) => notifications++);
        dictionary.BeginInit();
        dictionary[ValueKey] = LastValue;
        var afterOwnEdit = notifications;
        other.Add("unrelated", new());
        var afterOtherEdit = notifications;
        var intermediate = consumer.Text;
        dictionary.EndInit();
        var latest = consumer.Text;
        await Assert.That(initial).IsEqualTo(FirstValue);
        await Assert.That(afterOwnEdit).IsEqualTo(0);
        await Assert.That(afterOtherEdit).IsEqualTo(1);
        await Assert.That(intermediate).IsEqualTo(LastValue);
        await Assert.That(latest).IsEqualTo(LastValue);
        await Assert.That(notifications).IsEqualTo(TwoNotifications);
    }

    /// <summary>Application's independent global publication is not suppressed by a dictionary phase.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationResourceReplacementKeepsIndependentPublication()
    {
        var dictionary = new ResourceDictionary();
        var application = new Application();
        var replacement = new ResourceDictionary();
        var notifications = 0;
        using var subscription = new ChangeSubscription((_, _) => notifications++);
        dictionary.BeginInit();
        application.Resources = replacement;
        var during = notifications;
        dictionary.EndInit();
        await Assert.That(ReferenceEquals(application.Resources, replacement)).IsTrue();
        await Assert.That(during).IsEqualTo(1);
        await Assert.That(notifications).IsEqualTo(TwoNotifications);
    }

    /// <summary>A callback can start a newer phase even when publication of the old phase throws.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingEndCallbackCannotClearReentrantNewPhase()
    {
        var dictionary = new ResourceDictionary();
        var expected = new InvalidOperationException("Expected resource callback failure.");
        var notifications = 0;
        using var subscription = new ChangeSubscription((_, _) =>
        {
            notifications++;
            if (notifications != 1)
            {
                return;
            }

            dictionary.BeginInit();
            dictionary[ValueKey] = LastValue;
            throw expected;
        });
        dictionary.BeginInit();
        dictionary[ValueKey] = FirstValue;
        var failure = Capture(dictionary.EndInit);
        var stillActive = Capture(dictionary.BeginInit);
        dictionary.EndInit();
        await Assert.That(ReferenceEquals(failure, expected)).IsTrue();
        await Assert.That(stillActive is InvalidOperationException).IsTrue();
        await Assert.That(dictionary[ValueKey]).IsEqualTo(LastValue);
        await Assert.That(notifications).IsEqualTo(TwoNotifications);
    }

    /// <summary>Throwing collection handlers leave their accepted snapshot available for End publication.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingMergedCallbackRetainsAcceptedSnapshot()
    {
        var dictionary = new ResourceDictionary();
        var merged = new ResourceDictionary { [ValueKey] = LastValue };
        var expected = new InvalidOperationException("Expected collection callback failure.");
        ((INotifyCollectionChanged)dictionary.MergedDictionaries).CollectionChanged += (_, _) => throw expected;
        var notifications = 0;
        using var subscription = new ChangeSubscription((_, _) => notifications++);
        dictionary.BeginInit();
        var failure = Capture(() => dictionary.MergedDictionaries.Add(merged));
        dictionary.EndInit();
        await Assert.That(ReferenceEquals(failure, expected)).IsTrue();
        await Assert.That(dictionary[ValueKey]).IsEqualTo(LastValue);
        await Assert.That(notifications).IsEqualTo(1);
    }

    /// <summary>Foreign phase completion invokes callbacks outside the storage gate and preserves owner reads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignMutationAndEndHaveNoInventedDispatcherAffinity()
    {
        var dictionary = new ResourceDictionary { [ValueKey] = FirstValue };
        var consumer = new TextBlock();
        consumer.Resources.MergedDictionaries.Add(dictionary);
        consumer.SetResourceReference(TextBlock.TextProperty, ValueKey);
        _ = consumer.Text;
        var syncRoot = ((ICollection)dictionary).SyncRoot;
        var ownerThread = Environment.CurrentManagedThreadId;
        var callbackThread = ownerThread;
        var callbackHeldGate = false;
        using var subscription = new ChangeSubscription((_, _) =>
        {
            callbackThread = Environment.CurrentManagedThreadId;
            callbackHeldGate |= Monitor.IsEntered(syncRoot);
        });
        dictionary.BeginInit();
        OnForeign(() =>
        {
            dictionary[ValueKey] = LastValue;
            dictionary.EndInit();
        });
        var latest = consumer.Text;
        await Assert.That(callbackThread != ownerThread).IsTrue();
        await Assert.That(callbackHeldGate).IsFalse();
        await Assert.That(latest).IsEqualTo(LastValue);
    }

    /// <summary>Names remain unsupported even for malformed or null inputs through either canonical entry point.</summary>
    /// <param name="name">The ignored name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("not a name")]
    [Arguments("valid")]
    [SuppressMessage("Performance", "CA1859", Justification = "Verifies canonical INameScope interface dispatch.")]
    public async Task UnsupportedNamesDoNotValidateOrCreateRegistrations(string? name)
    {
        var dictionary = new ResourceDictionary();
        INameScope names = dictionary;
        var directResult = dictionary.FindName(name);
        var interfaceResult = names.FindName(name);
        var directRegister = Capture(() => dictionary.RegisterName(name, null));
        var interfaceRegister = Capture(() => names.RegisterName(name, new()));
        var directRemove = Capture(() => dictionary.UnregisterName(name));
        var interfaceRemove = Capture(() => names.UnregisterName(name));
        await Assert.That(directResult).IsNull();
        await Assert.That(interfaceResult).IsNull();
        await Assert.That(directRegister is NotSupportedException && interfaceRegister is NotSupportedException).IsTrue();
        await Assert.That(directRemove is NotSupportedException && interfaceRemove is NotSupportedException).IsTrue();
        await Assert.That(dictionary.Count).IsEqualTo(0);
    }
}
