// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Browser.Servo.Engine;

/// <summary>Implements the native Servo adapter state.</summary>
internal static unsafe partial class Adapter
{
    /// <summary>Identifies a failed native callback.</summary>
    private const int StateCallbackFailure = -11;

    /// <summary>Identifies a full event mailbox.</summary>
    private const int StateOverflowFailure = -10;

    /// <summary>Stores the native Event ABI packet.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal record struct Event
    {
        /// <summary>Gets or sets the Version value.</summary>
        internal uint Version { get; set; }

        /// <summary>Gets or sets the Kind value.</summary>
        internal uint Kind { get; set; }

        /// <summary>Gets or sets the Status value.</summary>
        internal int Status { get; set; }

        /// <summary>Gets or sets the Width value.</summary>
        internal uint Width { get; set; }

        /// <summary>Gets or sets the Height value.</summary>
        internal uint Height { get; set; }

        /// <summary>Gets or sets the Sequence value.</summary>
        internal uint Sequence { get; set; }

        /// <summary>Gets or sets the ByteLength value.</summary>
        internal ulong ByteLength { get; set; }
    }

    /// <summary>Stores native callback addresses and the opaque mailbox identifier.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly struct Delegate : IEquatable<Delegate>
    {
        /// <summary>Stores the callback mailbox identifier.</summary>
        private readonly nint _userData;

        /// <summary>Stores the load completion callback.</summary>
        private readonly delegate* unmanaged[Cdecl]<nint, int, nint, void> _load;

        /// <summary>Stores the frame availability callback.</summary>
        private readonly delegate* unmanaged[Cdecl]<nint, nint, void> _frame;

        /// <summary>Initializes a new instance of the <see cref = "Delegate"/> struct.</summary>
        /// <param name = "id">The session mailbox identifier.</param>
        internal Delegate(ulong id)
        {
            _userData = (nint)id;
            _load = (delegate* unmanaged[Cdecl]<nint, int, nint, void>)GuardedLoad;
            _frame = (delegate* unmanaged[Cdecl]<nint, nint, void>)GuardedFrame;
        }

        /// <summary>Compares callback packets.</summary>
        /// <param name = "left">The first packet.</param>
        /// <param name = "right">The second packet.</param>
        /// <returns>Whether all native addresses match.</returns>
        public static bool operator ==(Delegate left, Delegate right) => left.Equals(right);

        /// <summary>Compares callback packets.</summary>
        /// <param name = "left">The first packet.</param>
        /// <param name = "right">The second packet.</param>
        /// <returns>Whether any native address differs.</returns>
        public static bool operator !=(Delegate left, Delegate right) => !left.Equals(right);

        /// <inheritdoc/>
        public bool Equals(Delegate other) => _userData == other._userData && (nint)_load == (nint)other._load && (nint)_frame == (nint)other._frame;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is Delegate other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(_userData, (nint)_load, (nint)_frame);
    }

    /// <summary>Implements the native Inbox adapter state.</summary>
    private sealed class Inbox
    {
        /// <summary>Stores the retained Pixels bytes.</summary>
        private byte[]? _pixels;

        /// <summary>Gets or sets the Closed value.</summary>
        internal bool Closed { get; set; }

        /// <summary>Gets or sets the InitialReady value.</summary>
        internal bool InitialReady { get; set; }

        /// <summary>Gets or sets the Dirty value.</summary>
        internal bool Dirty { get; set; }

        /// <summary>Gets or sets the Overflow value.</summary>
        internal bool Overflow { get; set; }

        /// <summary>Gets or sets the CallbackPanic value.</summary>
        internal bool CallbackPanic { get; set; }

        /// <summary>Gets or sets the Sequence value.</summary>
        internal uint Sequence { get; set; }

        /// <summary>Gets or sets the Events value.</summary>
        internal List<Event> Events { get; } = [];

        /// <summary>Gets or sets the Pixels value.</summary>
        internal byte[]? Pixels => _pixels;

        /// <summary>Executes the Event operation.</summary>
        /// <param name = "kind">The kind argument.</param>
        /// <param name = "status">The status argument.</param>
        /// <param name = "width">The width argument.</param>
        /// <param name = "height">The height argument.</param>
        /// <param name = "length">The length argument.</param>
        internal void Event(
            uint kind,
            int status,
            uint width,
            uint height,
            nuint length)
        {
            if (Events.Count >= MaxEvents)
            {
                Overflow = true;
                return;
            }

            Sequence = unchecked(Sequence + 1);
            Events.Add(new()
            {
                Version = 1,
                Kind = kind,
                Status = status,
                Width = width,
                Height = height,
                Sequence = Sequence,
                ByteLength = length
            });
        }

        /// <summary>Executes the Check operation.</summary>
        internal void Check()
        {
            if (CallbackPanic)
            {
                CallbackPanic = false;
                throw Fail(StateCallbackFailure, "Adapter callback panicked");
            }

            if (!Overflow)
            {
                return;
            }

            Overflow = false;
            throw Fail(StateOverflowFailure, "Servo event queue overflow; notifications were lost");
        }

        /// <summary>Replaces the retained Pixels storage.</summary>
        /// <param name = "value">The replacement storage.</param>
        internal void SetPixels(byte[]? value) => _pixels = value;
    }

    /// <summary>Implements the native Session adapter state.</summary>
    private sealed class Session
    {
        /// <summary>Stores the retained PendingHeaders bytes.</summary>
        private byte[]? _pendingHeaders;

        /// <summary>Stores the retained PendingUrl bytes.</summary>
        private byte[]? _pendingUrl;

        /// <summary>Gets or sets the Api value.</summary>
        internal required Api Api { get; init; }

        /// <summary>Gets or sets the Id value.</summary>
        internal ulong Id { get; set; }

        /// <summary>Gets or sets the Runtime value.</summary>
        internal required Runtime Runtime { get; init; }

        /// <summary>Gets or sets the View value.</summary>
        internal nint View { get; set; }

        /// <summary>Gets or sets the Inbox value.</summary>
        internal Inbox Inbox { get; set; } = new();

        /// <summary>Gets or sets the Scripts value.</summary>
        internal ScriptMailbox Scripts { get; set; } = new();

        /// <summary>Gets or sets the PendingUrl value.</summary>
        internal byte[]? PendingUrl => _pendingUrl;

        /// <summary>Gets or sets the PendingHeaders value.</summary>
        internal byte[]? PendingHeaders => _pendingHeaders;

        /// <summary>Gets or sets the PendingNavigation value.</summary>
        internal PendingRequest? PendingNavigation { get; set; }

        /// <summary>Replaces the retained PendingUrl storage.</summary>
        /// <param name = "value">The replacement storage.</param>
        internal void SetPendingUrl(byte[]? value) => _pendingUrl = value;

        /// <summary>Replaces the retained PendingHeaders storage.</summary>
        /// <param name = "value">The replacement storage.</param>
        internal void SetPendingHeaders(byte[]? value) => _pendingHeaders = value;
    }

    /// <summary>Implements the native Runtime adapter state.</summary>
    private sealed class Runtime
    {
        /// <summary>Gets or sets the Api value.</summary>
        internal required Api Api { get; init; }

        /// <summary>Gets or sets the Servo value.</summary>
        internal nint Servo { get; set; }

        /// <summary>Executes the Pump operation.</summary>
        internal void Pump() => ((delegate* unmanaged[Cdecl]<nint, void>)Api.Spin)(Servo);
    }
}
