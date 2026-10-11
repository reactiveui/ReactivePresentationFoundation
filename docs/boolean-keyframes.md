# Boolean animation

BooleanAnimationBase, BooleanAnimationUsingKeyFrames, BooleanKeyFrame, DiscreteBooleanKeyFrame and BooleanKeyFrameCollection expose WPF's typed Boolean animation family. Discrete interpolation retains the base value until completion. The collection follows the canonical nongeneric IList surface with Freezable ownership and graph copy/freeze behavior.

The timeline uses cached integer-tick resolution for absolute, percentage, uniform and paced times, stable duplicate ordering and exact-boundary selection. Equal Boolean values have zero paced distance; transitions have distance one. The canonical markup and copy hooks are retained without adding arithmetic composition properties.

Focused Linux tests exercise discrete interpolation, untyped values, progress validation, paced timing with repeated equal values, cloning and recursive freezing. The API target is WindowsDesktop 10.0.13. This managed family does not require platform-specific native code or migration changes.
