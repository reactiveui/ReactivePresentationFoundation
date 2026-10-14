// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Rust;

/// <summary>Shares one native lease among independently disposable render/current-frame references.</summary>
internal sealed class NativeFrameLease : IMediaFrameLease
{
    /// <summary>The native allocation shared by exactly counted independent leases.</summary>
    private readonly Allocation _allocation;

    /// <summary>Whether this individual reference was already relinquished.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="NativeFrameLease"/> class.</summary>
    /// <param name="allocation">The allocation whose independent reference this lease owns.</param>
    private NativeFrameLease(Allocation allocation) => _allocation = allocation;

    /// <summary>Finalizes an instance of the <see cref="NativeFrameLease"/> class.</summary>
    ~NativeFrameLease() => Dispose();

    /// <inheritdoc/>
    public MediaFrameDescriptor Descriptor
    {
        get
        {
            lock (_allocation.Gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                return _allocation.Descriptor;
            }
        }
    }

    /// <inheritdoc/>
    [SuppressMessage(
        "Interop",
        "SST2328",
        Justification = "Implements IMediaFrameLease: immutable native pixels remain protected by this independently retained disposable lease.")]
    public nint PixelAddress
    {
        get
        {
            lock (_allocation.Gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                return _allocation.PixelAddress;
            }
        }
    }

    /// <inheritdoc/>
    public IMediaFrameLease Retain()
    {
        lock (_allocation.Gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _allocation.References = checked(_allocation.References + 1);
            return new NativeFrameLease(_allocation);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        bool release;
        lock (_allocation.Gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _allocation.References--;
            release = _allocation.References == 0;
        }

        if (release)
        {
            _allocation.Dispose();
        }

        GC.SuppressFinalize(this);
    }

    /// <summary>Takes ownership of exactly one acquired native lease.</summary>
    /// <param name="session">The native session identity, valid for frame release after session close.</param>
    /// <param name="lease">The acquired lease identity.</param>
    /// <param name="descriptor">Validated allocation metadata.</param>
    /// <param name="pixels">The native pixel pointer protected by the native lease.</param>
    /// <returns>The first independently disposable reference.</returns>
    internal static IMediaFrameLease Create(ulong session, ulong lease, in MediaFrameDescriptor descriptor, nint pixels) =>
        new NativeFrameLease(new Allocation(session, lease, in descriptor, pixels));

    /// <summary>Owns one SafeHandle until the final independent managed lease relinquishes its reference.</summary>
    private sealed class Allocation : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="Allocation"/> class.</summary>
        /// <param name="session">The releasing native session identity.</param>
        /// <param name="lease">The independently acquired allocation identity.</param>
        /// <param name="descriptor">The immutable pixel geometry.</param>
        /// <param name="pixels">The native pixels protected by the acquired identity.</param>
        internal Allocation(ulong session, ulong lease, in MediaFrameDescriptor descriptor, nint pixels)
        {
            Handle = new(session, lease);
            Descriptor = descriptor;
            PixelAddress = pixels;
        }

        /// <summary>Gets the short reference-count ownership gate.</summary>
        internal MediaAdapterLock Gate { get; } = new();

        /// <summary>Gets the independently owned native allocation retirement handle.</summary>
        internal FrameHandle Handle { get; }

        /// <summary>Gets the immutable validated pixel geometry.</summary>
        internal MediaFrameDescriptor Descriptor { get; }

        /// <summary>Gets the protected immutable allocation address.</summary>
        internal nint PixelAddress { get; }

        /// <summary>Gets or sets the exact independent lease count under the ownership gate.</summary>
        internal int References { get; set; } = 1;

        /// <inheritdoc/>
        public void Dispose() => Handle.Dispose();
    }

    /// <summary>Releases a native frame through the independent lease registry after session retirement.</summary>
    private sealed class FrameHandle : SafeHandle
    {
        /// <summary>The native session identity accepted by cross-thread release.</summary>
        private readonly ulong _session;

        /// <summary>The never-reused acquired frame lease identity.</summary>
        private readonly ulong _lease;

        /// <summary>Initializes a new instance of the <see cref="FrameHandle"/> class.</summary>
        /// <param name="session">The original native session identity.</param>
        /// <param name="lease">The independently registered native lease.</param>
        internal FrameHandle(ulong session, ulong lease)
            : base(0, true)
        {
            _session = session;
            _lease = lease;
            SetHandle(unchecked((nint)lease));
        }

        /// <inheritdoc/>
        public override bool IsInvalid => handle == 0;

        /// <inheritdoc/>
        protected override bool ReleaseHandle()
        {
            try
            {
                return NativeMethods.ReleaseFrame(_session, _lease) == NativeMethods.Ok;
            }
            catch (Exception)
            {
                // Native retirement never runs user callbacks; finalization cannot propagate loader failures.
                return false;
            }
        }
    }
}
