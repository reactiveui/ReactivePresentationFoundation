# Single and Decimal animation

RPF supplies the canonical nine-type family for each scalar: AnimationBase, Animation, KeyFrame, DiscreteKeyFrame, LinearKeyFrame, SplineKeyFrame, EasingKeyFrame, KeyFrameCollection and AnimationUsingKeyFrames, prefixed Single or Decimal. The declaration target is WindowsDesktop 10.0.13.

Single interpolation multiplies the single-precision difference by double progress before casting the product to float. Scaling similarly multiplies in double precision before the final cast. Endpoint metadata rejects nonfinite floats; only consumed implicit inputs are validated, and computed overflow remains observable.

Decimal interpolation converts progress to decimal before multiplication. Scaling and addition retain decimal arithmetic and its overflow exceptions. Paced distances subtract and take the absolute value in decimal before converting to double, preserving the source operation order and exceptions.

Both families retain nullable endpoints, easing, additive/cumulative behavior, shared frozen spline defaults, separate CLR/direct-DP null contracts, owned nongeneric collections and cached integer-tick timelines. Timing preserves stable duplicate ordering and exact-boundary values. Markup wrappers guard before virtual dispatch and reject text in the protected base implementation.

Focused Linux tests distinguish float cast placement, exercise decimal precision/overflow, and cover interpolation, graph copies, pacing and repeated composition. The arithmetic follows WPF's [AnimatedTypeHelpers](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/AnimatedTypeHelpers.cs). These managed additions preserve SDK/settings-only migration; complete framework and prebuilt-library compatibility remain open.
