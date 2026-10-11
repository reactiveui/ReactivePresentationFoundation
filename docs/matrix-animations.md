# Matrix animation

MatrixAnimationBase, MatrixKeyFrame, DiscreteMatrixKeyFrame, MatrixKeyFrameCollection and MatrixAnimationUsingKeyFrames supply WPF's discrete matrix family. Default matrix values are Identity. The owned collection retains the nongeneric list surface and Freezable graph semantics. Cached key timing supports absolute, percentage, uniform and paced times; equal matrices have zero paced distance and unequal matrices have distance one, using WPF's matrix operator semantics.

MatrixAnimationUsingPath generates tangent rotation followed by translation, then multiplies the generated matrix by the implicit origin for additive composition. Offset accumulation uses endpoint displacement; angle accumulation uses the raw endpoint tangent-angle difference, without unwrapping. Resource changes invalidate cached endpoint measurements. Null geometry returns the implicit destination.

The implementation follows WPF's [matrix path source](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Animation/MatrixAnimationUsingPath.cs). Focused Linux tests cover identity defaults, discrete timing, graph copies, noncommutative composition, repeated angles/offsets and nested transform changes. The declaration target is WindowsDesktop 10.0.13; full platform and binary compatibility remain unverified.
