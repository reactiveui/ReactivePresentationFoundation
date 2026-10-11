# Rectangle animation

RectAnimationBase, RectAnimation, RectKeyFrame, DiscreteRectKeyFrame, LinearRectKeyFrame, SplineRectKeyFrame, EasingRectKeyFrame, RectKeyFrameCollection and RectAnimationUsingKeyFrames target the pinned WindowsDesktop 10.0.13 declarations.

Interpolation includes location and size, with WPF's subtraction-based arithmetic. Assigned animation endpoints reject empty and nonfinite rectangles; unused implicit values remain ignored. Repeated cumulative animation retains WPF's size-subtraction constraints, including exceptions when a dimension difference is negative. Keyframe values retain their distinct validation contract.

The timeline supplies cached integer-tick resolution, stable duplicates, exact-boundary dispatch and four-component pacing. The collection retains nongeneric Freezable ownership/copy semantics. Spline defaults and markup wrapper guards follow the shared compatibility rules. Focused Linux tests exercise component interpolation, validation, cumulative shrinking, duplicate boundaries, graph copies and text rejection. Full runtime and prebuilt assembly parity remain separate work.
