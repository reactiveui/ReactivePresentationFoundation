// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport;

/// <summary>Defers native frame release to the actor even when finalized on another OS thread.</summary>
internal sealed class NativeFrameHandle : SafeHandle
{
    /// <summary>Stores actor for the retained viewport.</summary>
    private readonly SoftwareViewportActor _actor;

    /// <summary>Stores context for the retained viewport.</summary>
    private readonly ulong _context;

    /// <summary>Stores frame for the retained viewport.</summary>
    private readonly ulong _frame;

    /// <summary>Initializes a new instance of the <see cref="NativeFrameHandle"/> class.</summary>
    /// <param name="actor">The actor.</param>
    /// <param name="context">The context.</param>
    /// <param name="frame">The frame.</param>
    internal NativeFrameHandle(SoftwareViewportActor actor, ulong context, ulong frame)
        : base(0, true)
    {
        _actor = actor;
        _context = context;
        _frame = frame;
        SetHandle(unchecked((nint)frame));
    }

    /// <inheritdoc/>
    public override bool IsInvalid => handle == 0;

    /// <inheritdoc/>
    protected override bool ReleaseHandle() => _actor.EnqueueFrameRelease(_context, _frame);
}
