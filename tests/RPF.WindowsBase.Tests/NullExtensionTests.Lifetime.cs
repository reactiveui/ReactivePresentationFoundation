// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks provider release after the actual call frame returns while its physical owner stays alive.</summary>
public sealed partial class NullExtensionTests
{
    /// <summary>The finite collection attempt limit.</summary>
    private const int CollectionAttempts = 12;

    /// <summary>Providers and their payloads are released without collecting the retained extension or held controls.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1021", Justification = "Finite GC lifetime test verifies weak controls and strong positive roots while the physical owner remains alive.")]
    public Task LiveIdleOwnerDoesNotRetainServices()
    {
        var state = new LifetimeState();
        var thread = new Thread(() => RunIdleOwner(state)) { IsBackground = true };
        thread.Start();
        var joined = false;
        try
        {
            Require(state.Ready.Wait(TimeSpan.FromSeconds(ThreadTimeoutSeconds)), "Owner initialization finishes.");
            Require(state.Failure is null, "Owner setup succeeds.");
            for (var attempt = 0; attempt < CollectionAttempts && AnyTransientAlive(state); attempt++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }

            Require(thread.IsAlive && !AnyTransientAlive(state), "Both unused transient provider and payload collect while owner remains alive.");
            Require(state.HeldProviderWeak!.IsAlive && state.HeldPayloadWeak!.IsAlive, "Explicit positive roots remain live.");
            Require(state.Extension!.ProvideValue(null!) is null, "Retained extension remains usable.");
            GC.KeepAlive(state.HeldProvider);
            GC.KeepAlive(state.HeldPayload);
        }
        finally
        {
            state.Release.Set();
            joined = thread.Join(TimeSpan.FromSeconds(ThreadTimeoutSeconds));
            if (joined)
            {
                state.Dispose();
            }
        }

        Require(joined, "Idle physical owner exits within the bound.");
        return Task.CompletedTask;
    }

    /// <summary>Reads weak references in a returned frame so probes do not root transient controls across collections.</summary>
    /// <param name="state">The lifetime controls.</param>
    /// <returns>Whether either transient is still alive.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool AnyTransientAlive(LifetimeState state) => state.ProviderWeak!.IsAlive || state.PayloadWeak!.IsAlive;

    /// <summary>Retains the physical owner after its allocation frame returns.</summary>
    /// <param name="state">The signaling and lifetime state.</param>
    private static void RunIdleOwner(LifetimeState state)
    {
        try
        {
            InitializeLifetime(state);
        }
        catch (Exception error)
        {
            state.Failure = error;
        }
        finally
        {
            state.Ready.Set();
        }

        _ = state.Release.Wait(TimeSpan.FromSeconds(OwnerHoldSeconds));
        GC.KeepAlive(state.Extension);
        GC.KeepAlive(state.HeldProvider);
        GC.KeepAlive(state.HeldPayload);
    }

    /// <summary>Returns from the actual provider creation/call frame before any collection assertion.</summary>
    /// <param name="state">The controls published to the waiting test.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void InitializeLifetime(LifetimeState state)
    {
        var extension = new NullExtension();
        var payload = new object();
        var provider = new Services(payload);
        Require(extension.ProvideValue(provider) is null, "Actual transient provider is unused.");
        state.Extension = extension;
        state.ProviderWeak = new(provider);
        state.PayloadWeak = new(payload);
        state.HeldPayload = new();
        state.HeldProvider = new(state.HeldPayload);
        Require(extension.ProvideValue(state.HeldProvider) is null, "Actual held provider is unused.");
        state.HeldProviderWeak = new(state.HeldProvider);
        state.HeldPayloadWeak = new(state.HeldPayload);
    }

    /// <summary>Owns only explicit positive roots, weak transient probes and bounded coordination.</summary>
    private sealed class LifetimeState : IDisposable
    {
        /// <summary>Gets the initialization signal.</summary>
        public ManualResetEventSlim Ready { get; } = new();

        /// <summary>Gets the owner release signal.</summary>
        public ManualResetEventSlim Release { get; } = new();

        /// <summary>Gets or sets an actual setup error.</summary>
        public Exception? Failure { get; set; }

        /// <summary>Gets or sets the retained extension.</summary>
        public NullExtension? Extension { get; set; }

        /// <summary>Gets or sets the transient provider probe.</summary>
        public WeakReference? ProviderWeak { get; set; }

        /// <summary>Gets or sets the transient payload probe.</summary>
        public WeakReference? PayloadWeak { get; set; }

        /// <summary>Gets or sets the positive provider root.</summary>
        public Services? HeldProvider { get; set; }

        /// <summary>Gets or sets the positive payload root.</summary>
        public object? HeldPayload { get; set; }

        /// <summary>Gets or sets the positive provider probe.</summary>
        public WeakReference? HeldProviderWeak { get; set; }

        /// <summary>Gets or sets the positive payload probe.</summary>
        public WeakReference? HeldPayloadWeak { get; set; }

        /// <summary>Releases owned signals only after their physical user has joined.</summary>
        public void Dispose()
        {
            Ready.Dispose();
            Release.Dispose();
        }
    }
}
