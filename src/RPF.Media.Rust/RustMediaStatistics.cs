// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Rust;

/// <summary>Immutable counters captured by the native owner, for measurement rather than WPF API behavior.</summary>
/// <param name="DroppedFrames">Native scheduling drops.</param>
/// <param name="AudioUnderruns">Audio-device callback underruns.</param>
/// <param name="RetainedVideoBytes">Native converted-frame allocations including outstanding leases.</param>
/// <param name="QueuedAudioFrames">Device-format audio frames awaiting consumption.</param>
/// <param name="PendingCommands">Native queued commands at this snapshot.</param>
/// <param name="AudioDeviceOpened">Whether a real audio-output device was successfully opened.</param>
/// <param name="AudioClockEstimated">Whether audio timing includes estimated device latency.</param>
/// <param name="LatePreviewFramesAcquired">Unique acquired late previews; this does not count on-time render presentation.</param>
public sealed record RustMediaStatistics(
    ulong DroppedFrames,
    ulong AudioUnderruns,
    ulong RetainedVideoBytes,
    ulong QueuedAudioFrames,
    uint PendingCommands,
    bool AudioDeviceOpened,
    bool AudioClockEstimated,
    ulong LatePreviewFramesAcquired = 0);
