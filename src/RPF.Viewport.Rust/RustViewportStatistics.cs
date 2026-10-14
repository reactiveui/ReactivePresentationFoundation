// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust;

/// <summary>Reports the last live native capability/counter sample without loading a library from a diagnostic query.</summary>
/// <param name="DeviceGeneration">The last reported opaque device generation, or zero before startup and after complete retirement.</param>
/// <param name="Backend">The reported Vulkan/Metal/DX12 backend mask.</param>
/// <param name="DeviceKind">The actual adapter device kind; CPU is reported as four.</param>
/// <param name="ResidentBytes">The native payload-budget counter.</param>
/// <param name="SubmittedFrames">The live native image/texture/retirement count.</param>
/// <param name="MeshUploadBytes">The cumulative mesh-transfer counter.</param>
/// <param name="RenderedFrames">The cumulative actual submission counter.</param>
public sealed record RustViewportStatistics(
    ulong DeviceGeneration,
    uint Backend,
    uint DeviceKind,
    ulong ResidentBytes,
    ulong SubmittedFrames,
    ulong MeshUploadBytes,
    ulong RenderedFrames);
