# Object animation resources

ObjectAnimationBase, ObjectKeyFrame, DiscreteObjectKeyFrame and ObjectKeyFrameCollection preserve arbitrary object values, including null. Discrete interpolation returns the base value before the endpoint. Interpolation observes Freezable affinity even when it returns early.

The collection follows WPF's nongeneric IList API, owns Freezable children and preserves clone/freeze graph behavior. The base animation exposes its single object-valued evaluation entry point and canonical typed Clone. Focused Linux tests cover null values, interface validation, ownership, graph copies and foreign-thread access.

ObjectAnimationUsingKeyFrames resolves absolute, percentage, uniform and paced times, preserves duplicate ordering and delegates interpolation to custom ObjectKeyFrame subclasses between exact key times. Exact boundaries return stored values. The timeline caches resolved integer ticks until its graph changes and supplies the canonical markup and copy/freeze hooks. It has no additive or cumulative properties.

WPF assigns every object pair a segment length of one, including equal and null objects. This behavior follows [AnimatedTypeHelpers](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/AnimatedTypeHelpers.cs) and the [object timeline implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Animation/Generated/ObjectAnimationUsingKeyFrames.cs). Focused clock tests cover pacing, duplicate times, custom interpolation, natural duration and owned graph copies.
