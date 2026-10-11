// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks actual ownership transfer and absence of retained user service roots.</summary>
public sealed partial class TypeExtensionPolicyTests
{
    /// <summary>Sequential handoff across physical threads uses explicit synchronization without a concurrent-mutation promise.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task SynchronizedPhysicalThreadHandoffUsesPublicState()
    {
        var extension = new TypeExtension(typeof(string));
        using var start = new ManualResetEventSlim();
        using var complete = new ManualResetEventSlim();
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                Require(start.Wait(TimeSpan.FromSeconds(WorkerSeconds)), "The owner explicitly transfers access.");
                State(extension, typeof(string), null);
                extension.TypeName = ChangedName;
                Require(ReferenceEquals(extension.ProvideValue(new Resolver(typeof(int))), typeof(int)), "The second physical thread can resolve after the synchronized transfer.");
            }
            catch (Exception error)
            {
                failure = error;
            }
            finally
            {
                complete.Set();
            }
        }) { IsBackground = true };
        var joined = false;
        worker.Start();
        try
        {
            start.Set();
            Require(complete.Wait(TimeSpan.FromSeconds(WorkerSeconds)), "The worker completes before ownership returns.");
            Require(failure is null, "The worker has no hidden dispatcher/thread failure.");
            State(extension, typeof(int), ChangedName);
        }
        finally
        {
            start.Set();
            joined = worker.Join(TimeSpan.FromSeconds(WorkerSeconds));
        }

        Require(joined, "The physical worker exits finitely.");
        return Task.CompletedTask;
    }

    /// <summary>A cached extension does not retain its user provider, while deliberate positive roots remain alive.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task CachedExtensionReleasesProviderWhileCreatingThreadRemainsIdle()
    {
        var state = new LifetimeState();
        using var ready = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var worker = new Thread(() => ObserveLifetime(state, ready, release)) { IsBackground = true };
        var joined = false;
        worker.Start();
        try
        {
            Require(ready.Wait(TimeSpan.FromSeconds(WorkerSeconds)), "The real creating thread produced both graphs.");
            Require(state.Error is null && state.Released is not null && state.Held is not null, "The lifetime setup succeeded.");
            var released = state.Released!;
            var held = state.Held!;
            CollectProviderGraph(released);

            Require(worker.IsAlive && !released.Provider.IsAlive && !released.Payload.IsAlive, "The cached product does not root a provider or payload through the still-live creating thread.");
            Require(
                held.Provider.IsAlive && held.Payload.IsAlive && held.Name.IsAlive && released.Name.IsAlive,
                "Deliberately held providers and current product names remain genuine positive controls.");
            ClearName(released.Extension);
            CollectOldName(released);

            Require(!released.Name.IsAlive, "Assigning a Type releases the old noninterned name while the extension remains held.");
            GC.KeepAlive(state.HeldProvider);
            GC.KeepAlive(released.Extension);
        }
        finally
        {
            release.Set();
            joined = worker.Join(TimeSpan.FromSeconds(WorkerSeconds));
        }

        Require(joined && state.Error is null, "The idle worker exits without masking an original assertion failure.");
        return Task.CompletedTask;
    }

    /// <summary>Creates graphs in separate frames, then retains no user service locals during the observation.</summary>
    /// <param name="state">The graph observations.</param>
    /// <param name="ready">Signals that graph construction completed.</param>
    /// <param name="release">Signals finite worker exit.</param>
    private static void ObserveLifetime(LifetimeState state, ManualResetEventSlim ready, ManualResetEventSlim release)
    {
        try
        {
            state.Released = CreateLifetimeGraph(state, holdProvider: false);
            state.Held = CreateLifetimeGraph(state, holdProvider: true);
            ready.Set();
            Require(release.Wait(TimeSpan.FromSeconds(WorkerSeconds)), "The observer releases the live worker.");
        }
        catch (Exception error)
        {
            state.Error = error;
            ready.Set();
        }
    }

    /// <summary>Provides a noninterned current name and a provider-owned payload without leaking construction-frame locals.</summary>
    /// <param name="state">Receives the explicit positive root.</param>
    /// <param name="holdProvider">Whether to preserve the positive provider root.</param>
    /// <returns>Only the extension and weak graph observations.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static LifetimeGraph CreateLifetimeGraph(LifetimeState state, bool holdProvider)
    {
        var name = new string('n', PayloadNameLength);
        var payload = new object();
        var provider = new Resolver(typeof(string)) { Payload = payload };
        var extension = new TypeExtension(name);
        _ = extension.ProvideValue(provider);
        if (holdProvider)
        {
            state.HeldProvider = provider;
        }

        return new(extension, new WeakReference(provider), new WeakReference(payload), new WeakReference(name));
    }

    /// <summary>Clears a product name in an isolated frame without holding an observed string temporary.</summary>
    /// <param name="extension">The retained extension.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ClearName(TypeExtension extension) => extension.Type = typeof(int);

    /// <summary>Observes both user-owned weak targets through a finite collection bound.</summary>
    /// <param name="graph">The actual resolved graph.</param>
    private static void CollectProviderGraph(LifetimeGraph graph)
    {
        for (var attempt = 0; attempt < CollectionAttempts && (graph.Provider.IsAlive || graph.Payload.IsAlive); attempt++)
        {
            CollectReleased();
        }
    }

    /// <summary>Observes the name released by the actual public setter.</summary>
    /// <param name="graph">The retained extension with its old weak name.</param>
    private static void CollectOldName(LifetimeGraph graph)
    {
        for (var attempt = 0; attempt < CollectionAttempts && graph.Name.IsAlive; attempt++)
        {
            CollectReleased();
        }
    }

    /// <summary>Forces the finite weak observations through both collection phases.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Forced GC distinguishes released service graphs from held positive controls while the creating physical thread remains idle.")]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void CollectReleased()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Contains synchronized observations and only the deliberately held service root.</summary>
    private sealed class LifetimeState
    {
        /// <summary>Gets or sets the released provider graph.</summary>
        public LifetimeGraph? Released { get; set; }

        /// <summary>Gets or sets the positive provider graph.</summary>
        public LifetimeGraph? Held { get; set; }

        /// <summary>Gets or sets the deliberately held provider.</summary>
        public Resolver? HeldProvider { get; set; }

        /// <summary>Gets or sets an actual worker failure.</summary>
        public Exception? Error { get; set; }
    }

    /// <summary>Separates a live product from weak user-service/name observations.</summary>
    /// <param name="Extension">The retained product.</param>
    /// <param name="Provider">The weak user provider.</param>
    /// <param name="Payload">The weak provider-owned payload.</param>
    /// <param name="Name">The weak noninterned name.</param>
    private sealed record LifetimeGraph(TypeExtension Extension, WeakReference Provider, WeakReference Payload, WeakReference Name);
}
