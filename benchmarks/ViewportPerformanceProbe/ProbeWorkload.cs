// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace ViewportPerformanceProbe;

/// <summary>Names independently measured real-provider workloads.</summary>
internal enum ProbeWorkload
{
    /// <summary>Measures a live provider's idle native polling without owner calls.</summary>
    Idle,

    /// <summary>Acquires and disposes the unchanged current provider frame.</summary>
    IdlePoll,

    /// <summary>Prepares and verifies the unchanged immutable source snapshot.</summary>
    NoopSnapshot,

    /// <summary>Completes successive camera-only native readbacks.</summary>
    Camera,

    /// <summary>Completes transform-only updates using two instances of one frozen mesh.</summary>
    Transform,

    /// <summary>Replaces positions buffers on one mesh and verifies increasing resource revisions.</summary>
    GeometryBuffers,

    /// <summary>Retains and disposes independently counted native-image wrappers.</summary>
    Lease,
}
