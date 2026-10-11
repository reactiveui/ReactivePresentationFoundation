# String animation resources

StringAnimationBase, StringKeyFrame, DiscreteStringKeyFrame and StringKeyFrameCollection provide WPF's typed string animation facade and discrete resources. Null strings remain valid values. The collection exposes the canonical nongeneric IList surface and Freezable graph ownership.

Focused Linux tests cover null values, discrete endpoints, mutable resource affinity, clone/freeze behavior and object-to-string facade validation. Declaration matching targets WindowsDesktop 10.0.13; these resources alone do not certify all animation behavior or prebuilt WPF assembly compatibility.

StringAnimationUsingKeyFrames supplies cached integer-tick timing, stable ordering, markup interfaces, natural duration and graph copy/freeze hooks. It supports uniform, percentage, absolute and paced times. Unlike objects, equal strings have zero paced distance; differing strings have distance one, using ordinal equality. This follows WPF's [AnimatedTypeHelpers](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/AnimatedTypeHelpers.cs). Exact boundaries return stored values without invoking custom interpolation.
