// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Installs guarded oversampling support into Servo's wave shaper node.</summary>
internal static class ServoWaveShaperDspExtension
{
    /// <summary>The pinned media node source path.</summary>
    private const string WaveShaperNode = "components/media/audio/wave_shaper_node.rs";

    /// <summary>Gets the authored child module and its installed source path.</summary>
    internal static (string ExternalRelativePath, string RepositoryModuleName)[] Modules =>
    [
        ("components/media/audio/rpf_wave_shaper_dsp.rs", "engine-audio-waveshaper.rs"),
    ];

    /// <summary>Gets the pinned source files that require a reversible edit.</summary>
    internal static string[] TextPaths => [WaveShaperNode];

    /// <summary>Applies the wave shaper integration to one composed source snapshot.</summary>
    /// <param name="relativePath">The external source path.</param>
    /// <param name="text">The composed source snapshot.</param>
    /// <returns>The source snapshot with guarded oversampling changes applied.</returns>
    internal static string Transform(string relativePath, string text)
    {
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        relativePath = relativePath.Replace('\\', '/');
        return relativePath == WaveShaperNode ? TransformWaveShaperNode(text) : text;
    }

    /// <summary>Adds safe curve handling and oversampling messages.</summary>
    /// <param name="text">The normalized pinned wave shaper source.</param>
    /// <returns>The source with the authored child module connected.</returns>
    private static string TransformWaveShaperNode(string text)
    {
        text = ReplaceOnce(
            text,
            "const OVERSAMPLING_QUALITY: usize = 0;",
            "const OVERSAMPLING_QUALITY: usize = 3;\n\n#[path = \"rpf_wave_shaper_dsp.rs\"]\nmod rpf_dsp;");
        text = ReplaceOnce(text, "        shaped_val == 0.0", "        shaped_val != 0.0");
        text = ReplaceOnce(
            text,
            "    SetCurve(WaveShaperCurve),",
            "    SetCurve(WaveShaperCurve),\n    SetOversample(OverSampleType),");
        text = ReplaceOnce(
            text,
            "    #[allow(dead_code)]\n    oversample: OverSampleType,",
            "    oversample: OverSampleType,");
        text = ReplaceOnce(
            text,
            "                    panic!(\"InvalidStateError: cant set curve if it was already set\");",
            "                    return;");
        text = ReplaceOnce(
            text,
            "                self.curve_set = new_curve.is_some();",
            "                self.curve_set |= new_curve.is_some();");
        text = ReplaceOnce(
            text,
            "                self.curve = new_curve;\n            },",
            "                self.curve = new_curve;\n            },\n" +
            "            WaveShaperNodeMessage::SetOversample(value) => {\n" +
            "                rpf_dsp::rpf_set_oversample(self, value);\n            },");
        text = TransformResamplerStorage(text);
        return TransformOversamplingProcess(text);
    }

    /// <summary>Keeps independent channel histories and one reusable sample buffer.</summary>
    /// <param name="text">The normalized pinned wave shaper source.</param>
    /// <returns>The source with per-channel resampler storage.</returns>
    private static string TransformResamplerStorage(string text)
    {
        text = ReplaceOnce(text, "    upsampler: Option<SpeexResamplerState>,", "    upsampler: Vec<SpeexResamplerState>,");
        text = ReplaceOnce(
            text,
            "    downsampler: Option<SpeexResamplerState>,\n    tailtime_blocks_left: TailtimeBlocks,",
            "    downsampler: Vec<SpeexResamplerState>,\n    oversampled_buffer: Vec<f32>,\n    tailtime_blocks_left: TailtimeBlocks,");
        return ReplaceOnce(
            text,
            "            upsampler: None,\n            downsampler: None,\n            tailtime_blocks_left: TailtimeBlocks::Zero,",
            "            upsampler: Vec::new(),\n            downsampler: Vec::new(),\n" +
            "            oversampled_buffer: Vec::with_capacity(FRAMES_PER_BLOCK_USIZE * 4),\n" +
            "            tailtime_blocks_left: TailtimeBlocks::Zero,");
    }

    /// <summary>Routes each audio channel through its own mono resampler state.</summary>
    /// <param name="text">The source with per-channel resampler storage.</param>
    /// <returns>The source with independent resampling and reusable sample storage.</returns>
    private static string TransformOversamplingProcess(string text)
    {
        text = TransformResamplerInitialization(text);
        text = ReplaceOnce(
            text,
            "            let mut oversampled_buffer: Vec<f32> =\n" +
            "                vec![0.; FRAMES_PER_BLOCK_USIZE * sampling_factor];",
            "            self.oversampled_buffer.resize(FRAMES_PER_BLOCK_USIZE * sampling_factor, 0.0);");
        text = ReplaceOnce(
            text,
            "                    upsampler,\n                    chan,",
            "                    &mut self.upsampler[chan as usize],\n                    0,");
        text = ReplaceOnce(
            text,
            "                    downsampler,\n                    chan,",
            "                    &mut self.downsampler[chan as usize],\n                    0,");
        text = ReplaceOnce(text, "                    &mut oversampled_buffer,", "                    &mut self.oversampled_buffer,");
        text = ReplaceOnce(
            text,
            "                WaveShaperNode::apply_curve(&mut oversampled_buffer, curve);",
            "                WaveShaperNode::apply_curve(&mut self.oversampled_buffer, curve);");
        return ReplaceOnce(text, "&oversampled_buffer", "&self.oversampled_buffer");
    }

    /// <summary>Prepares cached mono states without borrowing the node's curve.</summary>
    /// <param name="text">The normalized pinned wave shaper source.</param>
    /// <returns>The source with rate-aware channel cache preparation.</returns>
    private static string TransformResamplerInitialization(string text) => ReplaceOnce(
        text,
        """
                    if self.upsampler.is_none() {
                        self.upsampler = Some(
                            SpeexResamplerState::new(
                                channels as usize,
                                rate,
                                rate * sampling_factor,
                                OVERSAMPLING_QUALITY,
                            )
                            .expect("Couldnt create upsampler"),
                        );
                    };

                    if self.downsampler.is_none() {
                        self.downsampler = Some(
                            SpeexResamplerState::new(
                                channels as usize,
                                rate * sampling_factor,
                                rate,
                                OVERSAMPLING_QUALITY,
                            )
                            .expect("Couldnt create downsampler"),
                        );
                    };

                    let upsampler = self.upsampler.as_mut().unwrap();
                    let downsampler = self.downsampler.as_mut().unwrap();
        """.Replace("\r\n", "\n", StringComparison.Ordinal),
        """
                    rpf_dsp::rpf_prepare_resamplers(
                        &mut self.upsampler,
                        channels as usize,
                        rate,
                        rate * sampling_factor,
                    );
                    rpf_dsp::rpf_prepare_resamplers(
                        &mut self.downsampler,
                        channels as usize,
                        rate * sampling_factor,
                        rate,
                    );
        """.Replace("\r\n", "\n", StringComparison.Ordinal));

    /// <summary>Requires an anchor to occur exactly once before replacing it.</summary>
    /// <param name="text">The source snapshot being edited.</param>
    /// <param name="anchor">The exact expected pinned source fragment.</param>
    /// <param name="replacement">The fragment that replaces the anchor.</param>
    /// <returns>The edited source snapshot.</returns>
    /// <exception cref="InvalidDataException">The anchor is absent or duplicated.</exception>
    private static string ReplaceOnce(string text, string anchor, string replacement)
    {
        var index = text.IndexOf(anchor, StringComparison.Ordinal);
        if (index < 0 || text.IndexOf(anchor, index + anchor.Length, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidDataException($"Pinned Servo wave shaper anchor is missing or duplicated: {anchor}");
        }

        return text.Replace(anchor, replacement, StringComparison.Ordinal);
    }
}
