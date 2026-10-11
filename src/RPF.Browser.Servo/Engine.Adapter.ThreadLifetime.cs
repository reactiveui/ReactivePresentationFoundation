// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine;

/// <summary>Stores deterministic owner-thread engine state and static callback entry points.</summary>
internal static unsafe partial class Adapter
{
    /// <summary>Reports an invalid owner-thread reentrant operation.</summary>
    private const int BridgeFailure = -11;

    /// <summary>Routes load notifications through the owner-thread mailbox guard.</summary>
    private static readonly nint GuardedLoad = (nint)(delegate* unmanaged[Cdecl]<nint, int, nint, void>)&LoadCallback;

    /// <summary>Routes frame notifications through the owner-thread mailbox guard.</summary>
    private static readonly nint GuardedFrame = (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&FrameCallback;

    /// <summary>Routes capture results through the owner-thread mailbox guard.</summary>
    private static readonly nint GuardedCapture = (nint)(delegate* unmanaged[Cdecl]<byte*, uint, uint, int, nint, void>)&CaptureCallback;

    /// <summary>Routes script completions through the owner-thread mailbox guard.</summary>
    private static readonly nint GuardedScript = (nint)(delegate* unmanaged[Cdecl]<ulong, int, uint, uint, double, byte*, nuint, void>)&CompleteScript;

    /// <summary>Retains managed resources until deterministic owner-thread shutdown.</summary>
    [ThreadStatic]
    private static ThreadState? _threadState;

    /// <summary>Gets the current owner-thread state.</summary>
    private static ThreadState State => _threadState ??= new();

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
