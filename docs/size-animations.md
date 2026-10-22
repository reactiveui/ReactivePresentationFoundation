# Size animation

SizeAnimationBase, SizeAnimation, SizeKeyFrame, DiscreteSizeKeyFrame, LinearSizeKeyFrame, SplineSizeKeyFrame, EasingSizeKeyFrame, SizeKeyFrameCollection and SizeAnimationUsingKeyFrames target the canonical WindowsDesktop 10.0.13 declarations.

WPF's Size arithmetic has distinct rules: interpolation converts through Vector and takes absolute components when converting back, while cumulative displacement constructs a Size from raw differences before scaling. A decreasing dimension can therefore throw during cumulative repetition. The implementation preserves these operations rather than silently normalizing them. Assigned animation endpoints require finite dimensions; keyframe values retain their separate validation contract, including Size.Empty.

The collection owns its Freezable resources. The timeline caches integer ticks, preserves duplicate order, selects stored values at exact boundaries and uses Euclidean dimension distances for pacing. Spline defaults and markup guards follow the shared WPF resource contracts. Focused Linux tests cover arithmetic, endpoints, interpolation, graph ownership and timing; complete WPF runtime certification remains open.
