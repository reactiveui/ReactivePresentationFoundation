# Character animation

CharAnimationBase, CharAnimationUsingKeyFrames, CharKeyFrame, DiscreteCharKeyFrame and CharKeyFrameCollection expose WPF's typed character animation family. Values are UTF-16 code units. Discrete interpolation retains the base value until completion; no invented numeric character interpolation is exposed.

The collection retains WPF's nongeneric list surface, child ownership and Freezable copy/freeze behavior. The timeline resolves cached integer ticks, preserves stable duplicate order, selects stored values at exact boundaries and provides canonical markup/copy hooks. Equal characters have zero paced distance and differing characters have distance one.

Focused Linux tests cover interpolation, interface values, progress limits, pacing across repeated values, clone isolation and graph freezing. The declaration target is WindowsDesktop 10.0.13. SDK/settings-only migration remains unchanged.
