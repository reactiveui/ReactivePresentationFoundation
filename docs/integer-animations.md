# Integer animations

Byte, Int16, Int32 and Int64 each provide nine canonical WPF types: AnimationBase, Animation, KeyFrame, DiscreteKeyFrame, LinearKeyFrame, SplineKeyFrame, EasingKeyFrame, KeyFrameCollection and AnimationUsingKeyFrames. The reference target is WindowsDesktop 10.0.13.

Signed interpolation rounds the scaled displacement away from zero before adding the origin. Int16 narrows the displacement before adding; Int32 and Int64 subtract in their integer type before converting to double. Scaling multiplies in double precision before narrowing. Integer wrapping and Math.Abs minimum-value pacing exceptions remain observable.

Byte interpolation applies its half-unit offset before progress multiplication. Decreasing ordinary animation can therefore differ from an endpoint-guarded keyframe at completion. Byte add/subtract and cumulative composition narrow at the same steps as WPF. Tests distinguish these rules from conventional rounding and wider intermediate arithmetic.

The families retain nullable endpoints, easing, additive/cumulative modes, shared frozen spline defaults and separate CLR/direct-DP null contracts. Nongeneric collections own their Freezable graphs. Timelines cache integer ticks, preserve duplicate order, bypass interpolation at exact boundaries and retain markup wrapper guards.

Focused Linux tests cover positive/negative halves, extrema, nullable endpoint modes, repeated composition, pacing exceptions, custom boundary dispatch and graph copies. Operations follow WPF's [AnimatedTypeHelpers](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/AnimatedTypeHelpers.cs). Full framework/native/binary compatibility remains separate work.
