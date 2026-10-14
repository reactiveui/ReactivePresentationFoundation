// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See the repository LICENSE file.

dictionary DelayOptions : AudioNodeOptions {
  double maxDelayTime = 1;
  double delayTime = 0;
};

[Exposed=Window]
interface DelayNode : AudioNode {
  [Throws] constructor(BaseAudioContext context, optional DelayOptions options = {});
  readonly attribute AudioParam delayTime;
};
