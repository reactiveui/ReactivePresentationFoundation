// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See the repository LICENSE file.

// Independently described Web Audio wave shaping contract for Servo bindings.
enum OverSampleType { "none", "2x", "4x" };

dictionary WaveShaperOptions : AudioNodeOptions {
  sequence<float> curve;
  OverSampleType oversample = "none";
};

[Exposed=Window]
interface WaveShaperNode : AudioNode {
  [Throws] constructor(BaseAudioContext context, optional WaveShaperOptions options = {});
  [Throws] attribute Float32Array? curve;
  attribute OverSampleType oversample;
};
