# Animation easing

RPF supplies `EasingFunctionBase`, `BackEase`, `BounceEase`, `CircleEase`, `CubicEase`, `ElasticEase`, `ExponentialEase`, `PowerEase`, `QuadraticEase`, `QuarticEase`, `QuinticEase`, and `SineEase` in `System.Windows.Media.Animation`.

Easing functions are Freezable resources. Their dependency properties participate in copying, freezing, child change propagation, and XAML property assignment. The default EasingMode is EaseOut. EaseIn applies the core curve; EaseOut reverses it; EaseInOut applies the curve over two half intervals. Custom functions can derive from EasingFunctionBase and implement EaseInCore and CreateInstanceCore.

DoubleAnimation now exposes EasingFunction and applies it to each iteration's progress before endpoint interpolation. Additive origins and cumulative iteration displacement retain their existing order. A null function preserves linear interpolation.

Parameter normalization occurs during evaluation rather than by rewriting dependency properties. Negative powers, retraction amplitudes, oscillation counts, and springiness use their curve-specific nonnegative limits. Bounce counts and bounciness retain the WPF parameter rules. Nonfinite values follow the individual mathematical curve; these resources do not introduce blanket finite-value validation.

This adds the easing family and scalar-double integration. Other animation value types, key-frame families, complete timing behavior, and arbitrary precompiled WPF application compatibility remain separate work. The public contracts are checked against WindowsDesktop reference 10.0.13; Linux tests check representative analytical values, modes, endpoints, cloning/freezing, and double animation integration.
