# Color key frames

ColorKeyFrame, DiscreteColorKeyFrame, LinearColorKeyFrame, SplineColorKeyFrame, EasingColorKeyFrame and ColorKeyFrameCollection provide the canonical WPF resource API. Linear, spline and easing interpolation operate on all four scRGB channels with a float progress factor. Endpoints retain unbounded and nonfinite channels.

Spline defaults are shared frozen resources; mutable assigned splines participate in graph copying and freezing. CLR null guards remain separate from direct dependency-property assignment. The collection has WPF's nongeneric IList surface, child ownership, copy/freeze hooks, frozen Empty and mutation-aware enumeration.

Focused Linux tests cover channels, easing, discrete boundaries, nonfinite values, spline defaults/null contracts, child propagation/detachment and graph copies. The API target is WindowsDesktop 10.0.13; this is bounded managed resource coverage.

ColorAnimationUsingKeyFrames adds cached integer-tick timing, stable duplicate ordering, exact-boundary dispatch, markup interfaces and owned clone/freeze hooks. Uniform, absolute and percentage times share the managed timing path. Paced times use WPF's sum of absolute alpha/red/green/blue scRGB differences, preserving its float arithmetic. Completed iterations add the final frame value before the additive origin. Focused timeline tests cover channel-distance pacing, repeat composition and graph copies.
