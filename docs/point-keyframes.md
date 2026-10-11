# Point key frames

RPF provides PointKeyFrame, DiscretePointKeyFrame, LinearPointKeyFrame, SplinePointKeyFrame, EasingPointKeyFrame and PointKeyFrameCollection in System.Windows.Media.Animation. Their constructors, dependency properties, interpolation hooks and nongeneric collection surface follow the pinned WindowsDesktop 10.0.13 declarations.

Interpolation operates on both coordinates. Spline metadata uses a shared frozen KeySpline; mutable assigned splines participate in cloning and freezing. The CLR spline setter rejects null while direct dependency-property assignment retains WPF's separate contract. Progress evaluation observes Freezable thread affinity, including discrete early returns.

The collection owns its frames, propagates child changes, detaches removed children, preserves graph copy modes and detects enumeration invalidation. Its Empty value is frozen. Focused tests exercise these resource contracts; complete WPF rendering and timing parity require broader validation.

PointAnimationUsingKeyFrames supplies the canonical markup interfaces, owned KeyFrames property, natural duration and additive/cumulative composition. Resolved timing and stable chronological ordering are cached until resource changes. Absolute, percentage and uniform times are supported; paced runs use Euclidean point distances. Focused clock tests cover timing, duplicate ordering, pacing around corners, repeats, cache invalidation and graph copies.

Uniform divisions resolve to integer ticks. Exact boundaries return stored values without invoking custom frame interpolation, including when another frame follows the boundary.
