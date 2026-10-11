# Vector animation

VectorAnimationBase, VectorAnimation, VectorKeyFrame, DiscreteVectorKeyFrame, LinearVectorKeyFrame, SplineVectorKeyFrame, EasingVectorKeyFrame, VectorKeyFrameCollection and VectorAnimationUsingKeyFrames target the WindowsDesktop 10.0.13 API.

The core supports nullable endpoints, easing, additive foundations and cumulative endpoint displacement. Assigned endpoints require finite coordinates. Only consumed implicit values are validated; subtraction-based interpolation retains computed overflow as WPF does. Keyframes retain the shared frozen spline default and separate CLR/direct-DP null contracts.

The nongeneric collection owns its Freezable graph. The timeline caches integer-tick resolution, preserves duplicate ordering, bypasses interpolation at exact boundaries and uses Euclidean pacing. Markup wrappers enforce null, mutation and thread guards before virtual dispatch; text is rejected, including whitespace.

Focused Linux tests cover endpoint modes, arithmetic extremes, interpolation, resource affinity, graph copies, timing, repeats and markup. These managed operations require no native bridge or SDK migration changes. Full WPF behavior and arbitrary prebuilt assembly binding remain separate work.
