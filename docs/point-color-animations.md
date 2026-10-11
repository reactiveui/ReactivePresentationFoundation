# Point and color animations

PointAnimationBase, PointAnimation and PointAnimationUsingPath provide typed point animation evaluation, nullable endpoints, easing and additive/cumulative composition. Path animation samples managed geometry by normalized length and caches endpoint displacement until resource changes invalidate it. Clocks and resources retain their existing cloning and freezing behavior.

ColorAnimationBase and ColorAnimation interpolate all four scRGB channels with WPF's float arithmetic. Color endpoints accept unbounded and nonfinite channels; no additional clamping or finite-value validation is imposed. Point endpoints require finite coordinates.

Double and point interpolation use the canonical `from + ((to - from) * progress)` order, including computed overflow. Used implicit origins/destinations are validated before arithmetic; unused implicit values are ignored. A nonfinite computed output is not rejected by the animation itself. Focused regression tests distinguish subtraction overflow from a weighted-sum implementation.

The public declarations target WindowsDesktop 10.0.13. Focused Linux tests exercise endpoint precedence, implicit destinations, easing, repeated displacement, geometry transforms and clone/freeze behavior. These managed additions require no native platform bridge and preserve SDK/settings-only migration. They do not establish complete WPF API coverage, macOS operation, or arbitrary prebuilt WPF assembly compatibility.
