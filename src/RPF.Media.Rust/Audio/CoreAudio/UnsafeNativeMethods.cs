// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Audio.CoreAudio;

/// <summary>Declares the AudioToolbox audio queue calls.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>The AudioToolbox framework.</summary>
    private const string Library = "/System/Library/Frameworks/AudioToolbox.framework/AudioToolbox";

    /// <summary>Creates an output queue (AudioQueueNewOutput).</summary>
    /// <param name="format">The stream description.</param>
    /// <param name="callback">The buffer-finished callback.</param>
    /// <param name="userData">The callback state.</param>
    /// <param name="runLoop">The run loop; zero for an internal thread.</param>
    /// <param name="runLoopMode">The run loop mode; zero.</param>
    /// <param name="flags">The flags; zero.</param>
    /// <param name="queue">Receives the queue.</param>
    /// <returns>Zero or an OSStatus error.</returns>
    [LibraryImport(Library, EntryPoint = "AudioQueueNewOutput")]
    internal static partial int NewOutput(StreamDescription* format, nint callback, nint userData, nint runLoop, nint runLoopMode, uint flags, nint* queue);

    /// <summary>Allocates a buffer (AudioQueueAllocateBuffer).</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="bytes">The capacity.</param>
    /// <param name="buffer">Receives the buffer.</param>
    /// <returns>Zero or an error.</returns>
    [LibraryImport(Library, EntryPoint = "AudioQueueAllocateBuffer")]
    internal static partial int AllocateBuffer(nint queue, uint bytes, nint* buffer);

    /// <summary>Queues a buffer (AudioQueueEnqueueBuffer).</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="buffer">The buffer.</param>
    /// <param name="packetCount">The packet description count; zero.</param>
    /// <param name="packets">The packet descriptions; zero.</param>
    /// <returns>Zero or an error.</returns>
    [LibraryImport(Library, EntryPoint = "AudioQueueEnqueueBuffer")]
    internal static partial int EnqueueBuffer(nint queue, nint buffer, uint packetCount, nint packets);

    /// <summary>Starts the queue (AudioQueueStart).</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="startTime">The start time; zero for now.</param>
    /// <returns>Zero or an error.</returns>
    [LibraryImport(Library, EntryPoint = "AudioQueueStart")]
    internal static partial int Start(nint queue, nint startTime);

    /// <summary>Discards queued buffers (AudioQueueReset).</summary>
    /// <param name="queue">The queue.</param>
    /// <returns>Zero or an error.</returns>
    [LibraryImport(Library, EntryPoint = "AudioQueueReset")]
    internal static partial int Reset(nint queue);

    /// <summary>Disposes the queue (AudioQueueDispose).</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="immediate">Whether to stop at once.</param>
    /// <returns>Zero or an error.</returns>
    [LibraryImport(Library, EntryPoint = "AudioQueueDispose")]
    internal static partial int Dispose(nint queue, [MarshalAs(UnmanagedType.U1)] bool immediate);
}
