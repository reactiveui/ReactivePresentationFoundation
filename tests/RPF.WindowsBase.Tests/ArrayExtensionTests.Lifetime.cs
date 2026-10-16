// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks physical calling threads and lifetime ownership without imposing concurrent mutation guarantees.</summary>
public sealed partial class ArrayExtensionTests
{
    /// <summary>The finite collection attempt limit.</summary>
    private const int CollectionAttempts = 12;

    /// <summary>The finite caller and join bound.</summary>
    private const int JoinSeconds = 10;

    /// <summary>The finite idle release bound.</summary>
    private const int ReleaseSeconds = 30;

    /// <summary>Sequential cross-thread calls are ordinary CLR operations without dispatcher ownership.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task PhysicalThread()
    {
        var extension = new ArrayExtension(typeof(int));
        extension.AddChild(FirstNumber);
        var owner = Environment.CurrentManagedThreadId;
        var actual = owner;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                actual = Environment.CurrentManagedThreadId;
                Require(
            extension.ProvideValue(null!) is int[] { Length: 1 } values && values[0] == FirstNumber,
            "Physical foreign caller copies values.");
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        thread.Start();
        Require(
            thread.Join(TimeSpan.FromSeconds(JoinSeconds)),
            "Physical caller completes within the bound.");
        Require(
            failure is null && actual != owner,
            "Foreign call succeeds on an actual distinct thread.");
        return Task.CompletedTask;
    }

    /// <summary>Only explicit list/result owners retain values; no global cache retains abandoned conversions or unused providers.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1021", Justification = "Bounded lifetime evidence needs actual collections while a positive owner thread remains alive.")]
    public Task LiveIdleOwnerLifetime()
    {
        var state = new LifetimeState();
        var thread = new Thread(() => RunIdleOwner(state)) { IsBackground = true };
        thread.Start();
        var joined = false;
        try
        {
            Require(
            state.Ready.Wait(TimeSpan.FromSeconds(JoinSeconds)) && state.Failure is null,
            "Returned setup frame publishes real successful conversions.");
            for (var attempt = 0; attempt < CollectionAttempts && AnyTransientAlive(state); attempt++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }

            Require(
            thread.IsAlive && !AnyTransientAlive(state),
            "Abandoned extension, list item, result and unused provider collect while physical owner remains alive.");
            Require(
            state.HeldItem!.IsAlive && state.HeldExtension is not null && state.HeldResult is not null,
            "Explicit list and result positive roots retain their item.");
            GC.KeepAlive(state.HeldExtension);
            GC.KeepAlive(state.HeldResult);
        }
        finally
        {
            state.Release.Set();
            joined = thread.Join(TimeSpan.FromSeconds(JoinSeconds));
            if (joined)
            {
                state.Dispose();
            }
        }

        Require(
            joined,
            "Idle physical owner exits within the bound.");
        return Task.CompletedTask;
    }

    /// <summary>Reads weak probes from a returned frame without carrying target roots across collections.</summary>
    /// <param name="state">The lifetime controls.</param>
    /// <returns>Whether any abandoned object remains alive.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool AnyTransientAlive(LifetimeState state)
    {
        foreach (var weak in state.Transient)
        {
            if (weak.IsAlive)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Keeps the owner alive after the actual allocation/conversion frame returns.</summary>
    /// <param name="state">The shared coordination controls.</param>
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

        _ = state.Release.Wait(TimeSpan.FromSeconds(ReleaseSeconds));
        GC.KeepAlive(state.HeldExtension);
        GC.KeepAlive(state.HeldResult);
    }

    /// <summary>Creates actual conversions and returns from all transient creation/call frames.</summary>
    /// <param name="state">The positive and weak controls.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void InitializeLifetime(LifetimeState state)
    {
        var extension = new ArrayExtension(typeof(object));
        var item = new object();
        var provider = new ThrowingProvider();
        extension.AddChild(item);
        var result = extension.ProvideValue(provider);
        state.Transient = [new WeakReference(extension), new WeakReference(item), new WeakReference(result), new WeakReference(provider)];
        var heldItem = new object();
        state.HeldExtension = new(typeof(object));
        state.HeldExtension.AddChild(heldItem);
        state.HeldResult = state.HeldExtension.ProvideValue(null!);
        state.HeldItem = new(heldItem);
    }

    /// <summary>Owns only explicit positive roots, transient weak probes and bounded signals.</summary>
    private sealed class LifetimeState : IDisposable
    {
        /// <summary>Gets the initialization signal.</summary>
        public ManualResetEventSlim Ready { get; } = new();

        /// <summary>Gets the release signal.</summary>
        public ManualResetEventSlim Release { get; } = new();

        /// <summary>Gets or sets a real setup error.</summary>
        public Exception? Failure { get; set; }

        /// <summary>Gets or sets the weak transient controls.</summary>
        public WeakReference[] Transient { get; set; } = [];

        /// <summary>Gets or sets the explicit list owner.</summary>
        public ArrayExtension? HeldExtension { get; set; }

        /// <summary>Gets or sets the explicit result owner.</summary>
        public object? HeldResult { get; set; }

        /// <summary>Gets or sets the positive item probe.</summary>
        public WeakReference? HeldItem { get; set; }

        /// <summary>Releases signals after the worker has joined.</summary>
        public void Dispose()
        {
            Ready.Dispose();
            Release.Dispose();
        }
    }
}
