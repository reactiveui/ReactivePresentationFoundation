// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DesktopControlLab;

/// <summary>Reads actual optional backend diagnostics only in the portable executable configuration.</summary>
public sealed partial class MediaViewportLabWindow
{
#if RPF_RUST_MEDIA || RPF_RUST_VIEWPORT
    /// <summary>Reads actual public provider snapshots without starting a native worker or treating counters as presentation rates.</summary>
    private static string ReadPortableBackendObservation()
    {
        var observations = new List<string>();
#if RPF_RUST_MEDIA
        var media = global::RPF.Media.MediaServices.Provider;
        observations.Add(media is global::RPF.Media.Rust.RustMediaProvider rustMedia
            ? $"Media native-client actors: {rustMedia.ActiveNativeClientThreads}; decoder/audio workers are outside this count."
            : $"Media provider: {media?.GetType().Name ?? "absent"}; no Rust diagnostics available.");
#endif
#if RPF_RUST_VIEWPORT
        var viewport = global::RPF.Presentation.ViewportServices.Provider;
        if (viewport is global::RPF.Viewport.Rust.RustViewportProvider rustViewport)
        {
            var statistics = rustViewport.Statistics;
            observations.Add($"Viewport actors: {rustViewport.ActiveNativeClientThreads}; last native device generation {statistics.DeviceGeneration}, " +
                $"backend mask {statistics.Backend}, device kind {statistics.DeviceKind} (4 = CPU); " +
                $"payload-budget snapshot {statistics.ResidentBytes} bytes; live image/texture/retirement count {statistics.SubmittedFrames}; " +
                $"cumulative mesh-upload bytes {statistics.MeshUploadBytes}, native submissions {statistics.RenderedFrames}. " +
                "These are sampled native counters, not rendered FPS, hardware certification or peak GPU memory.");
        }
        else
        {
            observations.Add($"Viewport provider: {viewport?.GetType().Name ?? "absent"}; no Rust diagnostics available.");
        }
#endif
        return string.Join(Environment.NewLine, observations);
    }
#endif
}
