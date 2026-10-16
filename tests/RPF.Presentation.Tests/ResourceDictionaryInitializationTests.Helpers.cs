// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

namespace RPF.Presentation.Tests;

/// <summary>Provides bounded thread and lifetime fixtures without adding product observation hooks.</summary>
public sealed partial class ResourceDictionaryInitializationTests
{
    /// <summary>The bounded background thread completion time.</summary>
    private const int ThreadTimeoutSeconds = 5;

    /// <summary>The bounded collection attempt count.</summary>
    private const int CollectionAttempts = 4;

    /// <summary>The six actual merged edits performed in the phase.</summary>
    private const int MergedMutationCount = 6;

    /// <summary>Concurrent callers share one phase flag rather than independent thread-local phases.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConcurrentBeginAdmitsExactlyOneCaller()
    {
        var dictionary = new ResourceDictionary();
        using var start = new ManualResetEventSlim();
        Exception? firstFailure = null;
        Exception? secondFailure = null;
        var first = new Thread(() => firstFailure = Capture(() => BeginAfterSignal(dictionary, start))) { IsBackground = true };
        var second = new Thread(() => secondFailure = Capture(() => BeginAfterSignal(dictionary, start))) { IsBackground = true };
        first.Start();
        second.Start();
        start.Set();
        var firstJoined = first.Join(TimeSpan.FromSeconds(ThreadTimeoutSeconds));
        var secondJoined = second.Join(TimeSpan.FromSeconds(ThreadTimeoutSeconds));
        if (!firstJoined || !secondJoined)
        {
            throw new TimeoutException("Concurrent initialization did not finish.");
        }

        dictionary.EndInit();
        var firstWon = firstFailure is null && secondFailure is InvalidOperationException;
        var secondWon = secondFailure is null && firstFailure is InvalidOperationException;
        await Assert.That(firstWon || secondWon).IsTrue();
    }

    /// <summary>Retaining the existing collection or synchronization object must not retain its dictionary owner.</summary>
    /// <param name="retainCollection">Whether to retain the merged collection instead of SyncRoot.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetainedStorageDoesNotKeepOwnerAlive(bool retainCollection)
    {
        var retention = CreateRetention(retainCollection);
        CollectReleasedFrames();
        var held = retention.WeakOwner.IsAlive;
        ReleaseOwner(retention);
        CollectReleasedFrames();
        var released = !retention.WeakOwner.IsAlive;
        GC.KeepAlive(retention.RetainedStorage);
        await Assert.That(held).IsTrue();
        await Assert.That(released).IsTrue();
    }

    /// <summary>Captures an exception without changing its identity.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>The original exception or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Runs a physical foreign operation with a finite wait and original error propagation.</summary>
    /// <param name="action">The operation to perform.</param>
    private static void OnForeign(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => failure = Capture(action)) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(ThreadTimeoutSeconds)))
        {
            throw new TimeoutException("The foreign resource operation did not finish.");
        }

        if (failure is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Begins only after both physical contenders have been started.</summary>
    /// <param name="dictionary">The shared dictionary.</param>
    /// <param name="start">The shared start signal.</param>
    private static void BeginAfterSignal(ResourceDictionary dictionary, ManualResetEventSlim start)
    {
        if (!start.Wait(TimeSpan.FromSeconds(ThreadTimeoutSeconds)))
        {
            throw new TimeoutException("The initialization start signal was not supplied.");
        }

        dictionary.BeginInit();
    }

    /// <summary>Returns the setup frame while deliberately holding the owner for a positive lifetime control.</summary>
    /// <param name="retainCollection">Whether to retain the merged collection.</param>
    /// <returns>The lifetime fixture.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static OwnerRetention CreateRetention(bool retainCollection)
    {
        var dictionary = new ResourceDictionary();
        dictionary.BeginInit();
        dictionary[ValueKey] = LastValue;
        return new()
        {
            Owner = dictionary,
            WeakOwner = new(dictionary),
            RetainedStorage = retainCollection ? dictionary.MergedDictionaries : ((ICollection)dictionary).SyncRoot,
        };
    }

    /// <summary>Returns the release frame before forced collection.</summary>
    /// <param name="retention">The held-root fixture.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ReleaseOwner(OwnerRetention retention) => retention.Owner = null;

    /// <summary>Runs bounded full collections after setup and release frames have returned.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [SuppressMessage("Performance", "PSH1021", Justification = "Forced collections verify owner release with a held-owner positive control.")]
    private static void CollectReleasedFrames()
    {
        for (var attempt = 0; attempt < CollectionAttempts; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    /// <summary>Uses real cacheable resource materialization whose result depends on the accepted Source identity.</summary>
    private sealed class SourceAwareDictionary : ResourceDictionary
    {
        /// <summary>Returns the current Source while allowing the actual consumer to cache it.</summary>
        /// <param name="key">The requested raw key.</param>
        /// <param name="value">The raw value replaced by the identity-dependent value.</param>
        /// <param name="canCache">Whether the consumer may cache this request.</param>
#nullable disable annotations
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
#nullable restore annotations
        {
            value = Source?.OriginalString ?? FirstValue;
            canCache = true;
        }
    }

    /// <summary>Retains only the deliberate positive-control owner and independently retained storage.</summary>
    private sealed class OwnerRetention
    {
        /// <summary>Gets or sets the deliberate owner root.</summary>
        internal ResourceDictionary? Owner { get; set; }

        /// <summary>Gets the owner observation without retaining its target.</summary>
        internal required WeakReference WeakOwner { get; init; }

        /// <summary>Gets the storage that remains held after releasing the owner.</summary>
        internal required object RetainedStorage { get; init; }
    }

    /// <summary>Observes the actual internal global publication event with deterministic unsubscription.</summary>
    private sealed class ChangeSubscription : IDisposable
    {
        /// <summary>The actual product event, observed without adding a public API.</summary>
        private static readonly EventInfo Changed = typeof(ResourceDictionary).GetEvent(nameof(Changed), BindingFlags.NonPublic | BindingFlags.Static)!;

        /// <summary>The observer while this fixture is subscribed.</summary>
        private EventHandler? _handler;

        /// <summary>Initializes a new instance of the <see cref="ChangeSubscription"/> class.</summary>
        /// <param name="handler">The callback.</param>
        internal ChangeSubscription(EventHandler handler)
        {
            _handler = handler;
            _ = Changed.GetAddMethod(true)!.Invoke(null, [handler]);
        }

        /// <summary>Releases the global callback and its captured fixture state.</summary>
        public void Dispose()
        {
            if (_handler is not { } handler)
            {
                return;
            }

            _handler = null;
            _ = Changed.GetRemoveMethod(true)!.Invoke(null, [handler]);
        }
    }
}
