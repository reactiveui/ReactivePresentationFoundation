# Double key frames

DoubleKeyFrame and its discrete, linear, spline and easing variants provide target Value and KeyTime properties and progress-checked InterpolateValue. The four concrete classes retain the canonical constructors and Freezable creation hooks. Spline defaults are shared frozen resources; assigned mutable splines participate in the owner graph, and easing functions are optional.

DoubleKeyFrameCollection follows WPF's nongeneric IList/ICollection surface and Freezable ancestry. It remains derivable, supplies its canonical typed Clone method, and exposes frozen Empty. Child changes propagate; replacement/removal detach ownership; copying uses the active Freezable graph copy mode. Enumeration detects list mutation.

Focused Linux tests cover default and constructor values, untyped IKeyFrame access, all four interpolation methods, progress limits, shared frozen spline defaults and independent assigned spline copies, child changes and detachment, cloning/freezing, collection copying and iterator invalidation. The six class contracts match the pinned WindowsDesktop10.0.13 reference declarations.

Other value-type key-frame families remain separate work. Resource interpolation checks do not alone establish complete animation timing behavior.

## DoubleAnimationUsingKeyFrames

The double timeline supplies its canonical markup interfaces, serializable KeyFrames property, additive/cumulative settings, graph clone/freeze hooks and natural duration. Absolute and percentage times are resolved alongside uniform runs and value-distance paced runs. Duplicate times retain collection order; timing resolution does not reorder the collection.

Resolved times and their stable ordering are cached per resource revision. Child/property changes invalidate the cache; the shared immutable clock snapshot can reuse it on subsequent ticks. Interpolation delegates to each concrete frame. Completed iterations contribute the final frame value before the additive underlying value is applied.

Uniform resolution uses integer ticks, including durations that cannot divide evenly. Exact key times select stored values without calling custom interpolation. Two shared double/point regression tests cover odd tick durations and custom frames whose zero-progress result differs from their stored value.

Eight deterministic Linux clock tests cover the timing forms, unsorted and duplicate times, natural duration, additive/cumulative output, markup, empty animations and clone/freeze behavior. Six resource tests additionally cover interpolation affinity, including a mutable discrete frame's early-return path and frozen access from a dedicated foreign thread. This remains bounded managed timing evidence, not a complete WPF timing-system certification.
