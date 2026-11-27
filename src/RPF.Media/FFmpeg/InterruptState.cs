// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.FFmpeg;

/// <summary>Decides when FFmpeg's blocking I/O must give up: the epoch changed or a deadline passed.</summary>
internal sealed class InterruptState : IDisposable
{
    /// <summary>The initial deadline in milliseconds, which covers opening and probing a file.</summary>
    private const long InitialDeadlineMilliseconds = 30_000;

    /// <summary>The deadline after resuming, in milliseconds.</summary>
    private const long ResumeDeadlineMilliseconds = 10_000;

    /// <summary>The counter whose change cancels work.</summary>
    private readonly EpochCounter _epoch;

    /// <summary>The clock the deadline is measured on.</summary>
    private readonly long _origin = Environment.TickCount64;

    /// <summary>The pinned handle FFmpeg's callback uses to find this object.</summary>
    private GCHandle _handle;

    /// <summary>The expected epoch value.</summary>
    private long _expected;

    /// <summary>The deadline in milliseconds since the origin.</summary>
    private long _deadline = InitialDeadlineMilliseconds;

    /// <summary>Initializes a new instance of the <see cref="InterruptState"/> class.</summary>
    /// <param name="epoch">The cancelling counter.</param>
    /// <param name="expected">The value work is valid under.</param>
    internal InterruptState(EpochCounter epoch, long expected)
    {
        _epoch = epoch;
        _expected = expected;
        _handle = GCHandle.Alloc(this);
    }

    /// <summary>Gets the address of the callback FFmpeg should call.</summary>
    internal static unsafe nint CallbackAddress => (nint)(delegate* unmanaged[Cdecl]<nint, int>)&Callback;

    /// <summary>Gets the opaque pointer to hand to FFmpeg.</summary>
    internal nint Opaque => GCHandle.ToIntPtr(_handle);

    /// <summary>Gets a value indicating whether the epoch has moved on.</summary>
    internal bool Interrupted => _epoch.Value != Volatile.Read(ref _expected);

    /// <summary>Gets a value indicating whether blocking work must give up: the epoch moved on or the deadline passed.</summary>
    internal bool Expired => Interrupted || Environment.TickCount64 - _origin >= Volatile.Read(ref _deadline);

    /// <inheritdoc />
    public void Dispose()
    {
        if (!_handle.IsAllocated)
        {
            return;
        }

        _handle.Free();
    }

    /// <summary>Accepts a newer epoch and restarts the deadline.</summary>
    /// <param name="expected">The new expected value.</param>
    internal void Resume(long expected)
    {
        Volatile.Write(ref _expected, expected);
        SetDeadline(ResumeDeadlineMilliseconds);
    }

    /// <summary>Sets the deadline relative to now.</summary>
    /// <param name="milliseconds">The allowed time.</param>
    internal void SetDeadline(long milliseconds) => Volatile.Write(ref _deadline, Environment.TickCount64 - _origin + milliseconds);

    /// <summary>Called by FFmpeg while it blocks.</summary>
    /// <param name="opaque">The pointer from <see cref="Opaque"/>.</param>
    /// <returns>One to abort the operation.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int Callback(nint opaque)
    {
        var state = (InterruptState)GCHandle.FromIntPtr(opaque).Target!;
        return state.Expired ? 1 : 0;
    }
}
