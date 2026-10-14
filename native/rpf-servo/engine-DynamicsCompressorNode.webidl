// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See the repository LICENSE file.

// Standard Web Audio compressor contract, independently described for Servo bindings.
dictionary DynamicsCompressorOptions : AudioNodeOptions {
  float threshold = -24;
  float knee = 30;
  float ratio = 12;
  float attack = 0.003;
  float release = 0.25;
};

[Exposed=Window]
interface DynamicsCompressorNode : AudioNode {
  [Throws] constructor(BaseAudioContext context, optional DynamicsCompressorOptions options = {});
  readonly attribute AudioParam threshold;
  readonly attribute AudioParam knee;
  readonly attribute AudioParam ratio;
  readonly attribute AudioParam attack;
  readonly attribute AudioParam release;
  readonly attribute float reduction;
};
