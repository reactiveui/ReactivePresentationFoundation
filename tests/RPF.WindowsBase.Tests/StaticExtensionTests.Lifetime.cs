// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Separates static-value ownership from providers/results that should not be retained by an extension.</summary>
public sealed partial class StaticExtensionTests
{
    /// <summary>The bounded forced-collection attempts.</summary>
    private const int CollectionAttempts = 8;

    /// <summary>The finite synchronization budget.</summary>
    private static readonly TimeSpan ThreadBudget = TimeSpan.FromSeconds(10);

    /// <summary>A public value getter executes on the real calling thread without dispatcher affinity.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task PhysicalCallingThread()
    {
        var caller = Environment.CurrentManagedThreadId;
        var workerId = 0;
        var observed = 0;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                workerId = Environment.CurrentManagedThreadId;
                observed = (int)Typed(nameof(ThreadMember.Id), typeof(ThreadMember)).ProvideValue(null!);
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        worker.Start();
        Require(worker.Join(ThreadBudget), "The physical caller finishes within the bounded budget.");
        Require(failure is null && workerId != caller && observed == workerId, "The property ran on its actual caller thread.");
        return Task.CompletedTask;
    }

    /// <summary>Completed lookups release transient provider/result objects while the extension and owner thread stay alive.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ProviderAndResultReleaseWithLiveThread()
    {
        var ready = new ManualResetEventSlim();
        var release = new ManualResetEventSlim();
        var extension = new System.Windows.Markup.StaticExtension("probe:LifetimeMembers.Take");
        WeakReference? provider = null;
        WeakReference? result = null;
        WeakReference? heldProvider = null;
        WeakReference? heldResult = null;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                var held = CreateHeldLookup(extension);
                heldProvider = new(held.Provider);
                heldResult = new(held.Result);
                (provider, result) = CreateReleasedLookup(extension);
                ready.Set();
                Require(release.Wait(ThreadBudget), "Observer releases the live owner thread.");
                GC.KeepAlive(held.Provider);
                GC.KeepAlive(held.Result);
                GC.KeepAlive(extension);
            }
            catch (Exception error)
            {
                failure = error;
            }
            finally
            {
                ready.Set();
            }
        }) { IsBackground = true };
        worker.Start();
        try
        {
            Require(ready.Wait(ThreadBudget), "The creation frames returned on a live physical thread.");
            Require(failure is null, "The live owner did not report a creation failure.");
            Require(provider is not null && result is not null && heldProvider is not null && heldResult is not null, "All weak controls were created.");
            for (var attempt = 0; attempt < CollectionAttempts && (Alive(provider) || Alive(result)); attempt++)
            {
                CollectTransientValues();
            }

            Require(!Alive(provider) && !Alive(result), "The retained extension has no hidden provider/result cache.");
            Require(Alive(heldProvider) && Alive(heldResult) && worker.IsAlive, "Real held objects remain alive on the idle owner thread.");
            GC.KeepAlive(extension);
        }
        finally
        {
            CompleteOwnerThread(worker, ready, release);
        }

        Require(failure is null, "The physical owner completed without an application failure.");
        return Task.CompletedTask;
    }

    /// <summary>An explicit type is owned until replaced, without a hidden global root afterward.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ExplicitTypeOwnershipAndReplacement()
    {
        var observation = CreateOwnedType();
        CollectTransientValues();
        Require(Alive(observation.Type), "The retained extension intentionally owns its explicit type.");
        observation.Extension.MemberType = typeof(Members);
        for (var attempt = 0; attempt < CollectionAttempts && Alive(observation.Type); attempt++)
        {
            CollectTransientValues();
        }

        Require(!Alive(observation.Type), "Replacing the explicit type releases the old own wrapper.");
        GC.KeepAlive(observation.Extension);
        return Task.CompletedTask;
    }

    /// <summary>Releases the observer and disposes signals only after the finite background join.</summary>
    /// <param name="worker">The actual owner thread.</param>
    /// <param name="ready">The creation-completion signal.</param>
    /// <param name="release">The live-owner release signal.</param>
    private static void CompleteOwnerThread(Thread worker, ManualResetEventSlim ready, ManualResetEventSlim release)
    {
        release.Set();
        var joined = worker.Join(ThreadBudget);
        if (joined)
        {
            ready.Dispose();
            release.Dispose();
        }

        Require(joined, "The background owner thread finishes after release.");
    }

    /// <summary>Returns after the only strong creation frame for an own type wrapper ends.</summary>
    /// <returns>The retained extension and weak type observation.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (System.Windows.Markup.StaticExtension Extension, WeakReference Type) CreateOwnedType()
    {
        var type = new TypeDelegator(typeof(Members));
        var extension = Typed(nameof(Members.Reference), type);
        Require(ReferenceEquals(extension.MemberType, type) && ReferenceEquals(extension.ProvideValue(null!), Members.Reference), "The real wrapper was stored and used.");
        return (extension, new WeakReference(type));
    }

    /// <summary>Ends the only negative creation frame before collection begins.</summary>
    /// <param name="extension">The extension retained by the observer.</param>
    /// <returns>Weak observations of provider and result.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Provider, WeakReference Result) CreateReleasedLookup(System.Windows.Markup.StaticExtension extension)
    {
        var pair = CreateHeldLookup(extension);
        return (new WeakReference(pair.Provider), new WeakReference(pair.Result));
    }

    /// <summary>Creates a real provider and result through a clearing public getter.</summary>
    /// <param name="extension">The retained extension.</param>
    /// <returns>The intentionally strong pair used for positive controls.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (Services Provider, object Result) CreateHeldLookup(System.Windows.Markup.StaticExtension extension)
    {
        var provider = new Services(typeof(LifetimeMembers));
        var result = new object();
        LifetimeMembers.Prepare(result);
        Require(ReferenceEquals(extension.ProvideValue(provider), result), "Real lookup returns the transient value before its frame ends.");
        return (provider, result);
    }

    /// <summary>Keeps weak-target reads out of the collection observer's frame.</summary>
    /// <param name="reference">The weak object.</param>
    /// <returns>Whether its target is still alive.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool Alive(WeakReference reference) => reference.IsAlive;

    /// <summary>Distinguishes transient release from intentionally held positive roots.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Bounded forced collections test real provider/result release against held positive roots on a live thread.")]
    private static void CollectTransientValues()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Reports the actual synchronous property caller.</summary>
    public static class ThreadMember
    {
        /// <summary>Gets the actual physical thread identity.</summary>
        public static int Id => Environment.CurrentManagedThreadId;
    }

    /// <summary>Clears the fixture's own temporary root before returning its public value.</summary>
    public static class LifetimeMembers
    {
        /// <summary>The one pending value, cleared during the getter.</summary>
        private static object? _next;

        /// <summary>Gets and clears the own transient value.</summary>
        public static object? Take
        {
            get
            {
                var result = _next;
                _next = null;
                return result;
            }
        }

        /// <summary>Supplies the next result outside any collection interval.</summary>
        /// <param name="value">The own transient result.</param>
        public static void Prepare(object value) => _next = value;
    }
}
