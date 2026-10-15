// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises the canonical namescope collection and attached property contract.</summary>
public sealed class NameScopeTests
{
    /// <summary>The Absent test registration.</summary>
    private const string AbsentName = "Absent";

    /// <summary>The First test registration.</summary>
    private const string FirstName = "First";

    /// <summary>The number of valid case-sensitive registrations.</summary>
    private const int ValidNameCount = 3;

    /// <summary>The notification count after registration and unregistration.</summary>
    private const int TwoNotifications = 2;

    /// <summary>Verifies the public collection interfaces resolve the same mappings.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DictionaryInterfacesShareRegistrationsAsync()
    {
        INameScopeDictionary scope = CreateScope();
        var first = new object();
        scope.RegisterName(FirstName, first);
        var copy = new KeyValuePair<string, object>[2];
        scope.CopyTo(copy, 1);
        var enumerator = ((IEnumerable)scope).GetEnumerator();
        var moved = enumerator.MoveNext();
        var current = (KeyValuePair<string, object>)enumerator.Current;
        var keys = scope.Keys;

        await Assert.That(scope.Count).IsEqualTo(1);
        await Assert.That(scope.IsReadOnly).IsFalse();
        await Assert.That(scope.TryGetValue(FirstName, out var found)).IsTrue();
        await Assert.That(ReferenceEquals(found, first)).IsTrue();
        await Assert.That(ReferenceEquals(scope[FirstName], first)).IsTrue();
        await Assert.That(copy[1].Key).IsEqualTo(FirstName);
        await Assert.That(ReferenceEquals(copy[1].Value, first)).IsTrue();
        await Assert.That(moved && current.Key == FirstName).IsTrue();
        await Assert.That(keys.Contains(FirstName)).IsTrue();
        await Assert.That(scope.Values.Contains(first)).IsTrue();
    }

    /// <summary>Verifies names use ordinal comparison and support the documented identifier grammar.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamesAreCaseSensitiveAndValidatedAsync()
    {
        var scope = new NameScope();
        var value = new object();
        scope.RegisterName("_À9", value);
        scope.RegisterName("Name", value);
        scope.RegisterName("name", value);
        await Assert.That(scope.Count).IsEqualTo(ValidNameCount);
        await Assert.That(() => scope.RegisterName(string.Empty, value)).Throws<ArgumentException>();
        await Assert.That(() => scope.RegisterName("9Name", value)).Throws<ArgumentException>();
        await Assert.That(() => scope.RegisterName("Name-Other", value)).Throws<ArgumentException>();
        await Assert.That(() => scope.RegisterName("Name.Other", value)).Throws<ArgumentException>();
        await Assert.That(() => scope.RegisterName(null!, value)).Throws<ArgumentNullException>();
        await Assert.That(() => scope.RegisterName("Null", null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies duplicate registrations cannot replace an existing object's identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateRegistrationIsIdempotentForSameObjectAsync()
    {
        var scope = new NameScope();
        var first = new object();
        scope.RegisterName(FirstName, first);
        scope.RegisterName(FirstName, first);
        await Assert.That(() => scope.RegisterName(FirstName, new())).Throws<ArgumentException>();
        await Assert.That(() => scope[FirstName] = new()).Throws<ArgumentException>();
        await Assert.That(scope.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(scope.FindName(FirstName), first)).IsTrue();
    }

    /// <summary>Verifies lookup distinguishes missing names from invalid dictionary arguments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingLookupsReturnNullAsync()
    {
        var scope = new NameScope();
        await Assert.That(scope.FindName(null!)).IsNull();
        await Assert.That(scope.FindName(string.Empty)).IsNull();
        await Assert.That(scope.FindName(AbsentName)).IsNull();
        await Assert.That(scope[AbsentName]).IsNull();
        await Assert.That(scope.TryGetValue(AbsentName, out var missing)).IsFalse();
        await Assert.That(missing).IsNull();
        await Assert.That(() => scope.ContainsKey(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => scope.TryGetValue(null!, out _)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies collection removal compares the supplied value and leaves unmatched mappings intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PairRemovalComparesValueAsync()
    {
        var scope = new NameScope();
        var value = new object();
        scope.Add(FirstName, value);
        var removedWrong = scope.Remove(KeyValuePair.Create(FirstName, new object()));
        var containsRight = scope.Contains(KeyValuePair.Create(FirstName, value));
        var removedRight = scope.Remove(KeyValuePair.Create(FirstName, value));
        await Assert.That(removedWrong).IsFalse();
        await Assert.That(containsRight).IsTrue();
        await Assert.That(removedRight).IsTrue();
        await Assert.That(scope.Count).IsEqualTo(0);
    }

    /// <summary>Verifies collection and namescope removal expose their distinct missing-key behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingUnregistrationThrowsAndMissingRemovalReturnsFalseAsync()
    {
        var scope = new NameScope();
        await Assert.That(scope.Remove(AbsentName)).IsFalse();
        await Assert.That(() => scope.UnregisterName(AbsentName)).Throws<ArgumentException>();
        await Assert.That(() => scope.UnregisterName(string.Empty)).Throws<ArgumentException>();
        await Assert.That(() => scope.UnregisterName(null!)).Throws<ArgumentNullException>();
        scope.Add(KeyValuePair.Create(FirstName, new object()));
        scope.UnregisterName(FirstName);
        scope.Clear();
        await Assert.That(scope.Count).IsEqualTo(0);
    }

    /// <summary>Verifies collection validation does not depend on whether storage has been allocated.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyAndPopulatedCopyValidateDestinationAsync()
    {
        var scope = new NameScope();
        await Assert.That(() => scope.CopyTo(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => scope.CopyTo([], -1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => scope.CopyTo([], 1)).Throws<ArgumentException>();
        scope.RegisterName(FirstName, new());
        await Assert.That(() => scope.CopyTo([], 0)).Throws<ArgumentException>();
        await Assert.That(() => scope.Add(default(KeyValuePair<string, object>))).Throws<ArgumentException>();
        await Assert.That(() => scope.Contains(default)).Throws<ArgumentException>();
    }

    /// <summary>Verifies attached services use the canonical dependency property and allow removal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachedScopeCanBeSetAndClearedAsync()
    {
        var owner = new DependencyObject();
        var scope = new NameScope();
        var original = NameScope.GetNameScope(owner);
        NameScope.SetNameScope(owner, scope);
        var attached = NameScope.GetNameScope(owner);
        owner.ClearValue(NameScope.NameScopeProperty);
        var cleared = NameScope.GetNameScope(owner);
        await Assert.That(original).IsNull();
        await Assert.That(ReferenceEquals(attached, scope)).IsTrue();
        await Assert.That(cleared).IsNull();
        await Assert.That(static () => NameScope.GetNameScope(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => NameScope.SetNameScope(null!, scope)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies a standalone scope is usable on another thread without imposing dispatcher affinity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StandaloneScopeDoesNotInventDispatcherAffinityAsync()
    {
        var scope = new NameScope();
        var value = new object();
        await Task.Run(() => scope.RegisterName("Worker", value));
        await Assert.That(ReferenceEquals(scope.FindName("Worker"), value)).IsTrue();
    }

    /// <summary>Verifies value equality callbacks cannot remove a later authoritative replacement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantPairComparisonPreservesReplacementAsync()
    {
        var scope = new NameScope();
        var replacement = new object();
        var original = new ReentrantValue
        {
            OnEquals = () =>
            {
                scope.UnregisterName(FirstName);
                scope.RegisterName(FirstName, replacement);
            },
        };
        scope.RegisterName(FirstName, original);
        var removed = scope.Remove(KeyValuePair.Create(FirstName, new object()));
        await Assert.That(removed).IsFalse();
        await Assert.That(ReferenceEquals(scope.FindName(FirstName), replacement)).IsTrue();
    }

    /// <summary>Verifies failing callbacks preserve mappings and notify the remaining owners.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailingNotificationDoesNotSkipOtherOwnersAsync()
    {
        var scope = new NameScope();
        var original = new InvalidOperationException("Notification failed.");
        var notifications = 0;
        EventHandler healthy = (_, _) => notifications++;
        EventHandler failing = (_, _) => throw original;
        scope.AddChangedListener(healthy);
        scope.AddChangedListener(failing);
        var value = new object();
        Exception? failure = null;
        try
        {
            scope.RegisterName(FirstName, value);
        }
        catch (Exception error)
        {
            failure = error;
        }

        var committed = scope.FindName(FirstName);
        var afterFailure = notifications;
        scope.RemoveChangedListener(failing);
        scope.UnregisterName(FirstName);
        GC.KeepAlive(healthy);
        GC.KeepAlive(failing);
        await Assert.That(ReferenceEquals(failure, original)).IsTrue();
        await Assert.That(ReferenceEquals(committed, value)).IsTrue();
        await Assert.That(afterFailure).IsEqualTo(1);
        await Assert.That(notifications).IsEqualTo(TwoNotifications);
    }

    /// <summary>Returns the canonical interface without reducing the interface dispatch coverage.</summary>
    /// <returns>The namescope dictionary contract.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "CA1859",
        Justification = "Exercises canonical interface dispatch, including consumers compiled against System.Xaml.")]
    private static INameScopeDictionary CreateScope() => new NameScope();

    /// <summary>Exercises application reentry from collection value equality.</summary>
    private sealed class ReentrantValue
    {
        /// <summary>Gets or sets the callback that changes the collection during comparison.</summary>
        public Action? OnEquals { get; set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            OnEquals?.Invoke();
            return true;
        }

        /// <inheritdoc/>
        public override int GetHashCode() => 0;
    }
}
