# Thickness animations

The nine-type Thickness animation family belongs to PresentationFramework, matching WPF's owner and avoiding a dependency from PresentationCore to the Thickness value type. It supplies typed animation evaluation, discrete/linear/spline/easing keyframes, a nongeneric Freezable collection and a cached keyframe timeline.

Interpolation, additive and cumulative values operate independently on the four sides. Paced key times use Euclidean distance over all four components. Uniform timing uses integer ticks, duplicate times retain collection order, and freezing resolves nonempty timelines before sampling.

WPF's endpoint validity rule accepts a Thickness when **any** side is finite. Mixed finite/nonfinite values therefore remain valid; rejecting every partially nonfinite Thickness would change behavior. Keyframe interpolation preserves its separate endpoint and progress contracts.

Cloning honors current-value and frozen-copy modes across assembly boundaries. Frozen children can be shared by frozen copies. The managed behavior requires no platform-specific bridge and leaves SDK/settings-only migration unchanged. This family does not certify native rendering or full framework compatibility.
