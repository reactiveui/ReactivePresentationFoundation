// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Servo.Native;

/// <summary>Tracks owner-thread native resources without managed TLS destructors.</summary>
internal static unsafe partial class Adapter
{
    /// <summary>Reports failure to allocate native thread cleanup storage.</summary>
    private const int ThreadCleanupFailure = -11;

    /// <summary>Identifies a tracked engine view and its callback token.</summary>
    private const int ViewResource = 1;

    /// <summary>Identifies a tracked engine runtime.</summary>
    private const int RuntimeResource = 2;

    /// <summary>Identifies a pending script callback token.</summary>
    private const int ScriptResource = 3;

    /// <summary>Routes load notifications through the native lifetime guard.</summary>
    private static readonly nint GuardedLoad = NativeMethods.GuardCallback(0, (nint)(delegate* unmanaged[Cdecl]<nint, int, nint, void>)&LoadCallback);

    /// <summary>Routes frame notifications through the native lifetime guard.</summary>
    private static readonly nint GuardedFrame = NativeMethods.GuardCallback(1, (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&FrameCallback);

    /// <summary>Routes capture results through the native lifetime guard.</summary>
    private static readonly nint GuardedCapture = NativeMethods.GuardCallback(2, (nint)(delegate* unmanaged[Cdecl]<byte*, uint, uint, int, nint, void>)&CaptureCallback);

    /// <summary>Routes script completions through the native lifetime guard.</summary>
    private static readonly nint GuardedScript = NativeMethods.GuardCallback(
        ScriptResource,
        (nint)(delegate* unmanaged[Cdecl]<ulong, int, uint, uint, double, byte*, nuint, void>)&CompleteScript);

    /// <summary>Records the most recent native thread retirement observed by managed calls.</summary>
    private static long _retirementGeneration;

    /// <summary>Retains managed sessions and mailboxes on their owning thread.</summary>
    [ThreadStatic]
    private static ThreadState? _threadState;

    /// <summary>Gets the managed state of the current owner thread.</summary>
    private static ThreadState State => _threadState ??= new();

    /// <summary>Registers native cleanup before transferring ownership.</summary>
    /// <param name="id">The resource identifier.</param>
    /// <param name="kind">The resource category.</param>
    /// <param name="resource">The resource value.</param>
    /// <param name="release">The release value.</param>
    private static void Track(ulong id, int kind, nint resource = 0, nint release = 0)
    {
        if (NativeMethods.TrackNative(id, kind, resource, release) != 0)
        {
            return;
        }

        throw Fail(ThreadCleanupFailure, "Cannot register Servo thread cleanup storage");
    }

    /// <summary>Removes stale session and script registrations after native thread cleanup.</summary>
    private static void RetireExitedOwners()
    {
        var generation = (long)NativeMethods.RetirementGeneration();
        if (Volatile.Read(ref _retirementGeneration) == generation)
        {
            return;
        }

        lock (RegistryLock)
        {
            foreach (var id in new List<ulong>(Owners.Keys))
            {
                if (NativeMethods.NativeAlive(id, ViewResource) == 0)
                {
                    _ = Owners.Remove(id);
                }
            }
        }

        lock (ScriptRegistryLock)
        {
            foreach (var token in new List<ulong>(ScriptRegistry.Keys))
            {
                if (NativeMethods.NativeAlive(token, ScriptResource) == 0)
                {
                    _ = ScriptRegistry.Remove(token);
                }
            }
        }

        Volatile.Write(ref _retirementGeneration, generation);
    }

    /// <summary>Declares statically linked native lifetime operations.</summary>
    internal static partial class NativeMethods
    {
        /// <summary>Reads the native owner-thread retirement generation.</summary>
        /// <returns>The monotonically increasing retirement generation.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("__Internal", EntryPoint = "rpf_lifetime_generation")]
        internal static partial ulong RetirementGeneration();

        /// <summary>Registers a resource for native cleanup on the owning thread.</summary>
        /// <param name="id">The id value.</param>
        /// <param name="kind">The kind value.</param>
        /// <param name="resource">The resource value.</param>
        /// <param name="release">The release value.</param>
        /// <returns>The native tracking result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("__Internal", EntryPoint = "rpf_lifetime_add")]
        internal static partial int TrackNative(ulong id, int kind, nint resource, nint release);

        /// <summary>Records the native handle after resource construction succeeds.</summary>
        /// <param name="id">The id value.</param>
        /// <param name="kind">The kind value.</param>
        /// <param name="resource">The resource value.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("__Internal", EntryPoint = "rpf_lifetime_update")]
        internal static partial void UpdateNative(ulong id, int kind, nint resource);

        /// <summary>Removes a resource after explicit release or callback retirement.</summary>
        /// <param name="id">The id value.</param>
        /// <param name="kind">The kind value.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("__Internal", EntryPoint = "rpf_lifetime_remove")]
        internal static partial void UntrackNative(ulong id, int kind);

        /// <summary>Checks whether a resource still belongs to a live native owner.</summary>
        /// <param name="id">The id value.</param>
        /// <param name="kind">The kind value.</param>
        /// <returns>The native tracking result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("__Internal", EntryPoint = "rpf_lifetime_alive")]
        internal static partial int NativeAlive(ulong id, int kind);

        /// <summary>Installs a managed callback behind its native lifetime guard.</summary>
        /// <param name="index">The index value.</param>
        /// <param name="callback">The callback value.</param>
        /// <returns>The native tracking result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("__Internal", EntryPoint = "rpf_lifetime_callback")]
        internal static partial nint GuardCallback(int index, nint callback);
    }

    /// <summary>Stores sessions, mailboxes and runtimes for one managed thread.</summary>
    private sealed class ThreadState
    {
        /// <summary>Gets the owner thread LocalSessions table.</summary>
        internal Dictionary<ulong, Session> LocalSessions { get; } = [];

        /// <summary>Gets the owner thread LocalInboxes table.</summary>
        internal Dictionary<ulong, Inbox> LocalInboxes { get; } = [];

        /// <summary>Gets the owner thread LocalRuntimes table.</summary>
        internal Dictionary<nint, Runtime> LocalRuntimes { get; } = [];
    }
}
