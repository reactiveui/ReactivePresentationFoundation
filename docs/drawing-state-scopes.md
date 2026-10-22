# Drawing state scopes

`DrawingContext.PushTransform(Transform)` retains a live transform resource.
`PushOpacity(double)` and `PushOpacity(double, AnimationClock)` enclose a composed
group. Each push establishes a scope, including null transforms, identity
transforms and opacity one. `Pop` restores the most recent state; popping an empty
stack is invalid. Closing a recording balances remaining scopes.

Null geometry clips also establish an identity scope. Recorder bookkeeping uses
only a depth counter beside its existing retained commands, avoiding a second
stack allocation. Transient render/bounds walkers close the recording before
consuming it so automatically balanced scopes cannot leak to child playback.

Nested transforms apply inner coordinates through the enclosing transforms.
Clips retain the coordinate system active when pushed, so moving a transform
across a clip changes the result. Bounds and point hits must use the same ordering
as rendering. Mutable transforms refresh retained content and stop observing when
that content is replaced.

Point tests invert captured matrices before testing the original shape and stroke.
Bounds transform enclosing rectangles and can be conservative for rotated curves
and complex clip intersections. Singular area is excluded. Composite DrawDrawing
hits retain their existing enclosing-bounds limitation; this delivery does not
certify complete WPF bounds or hit-test equivalence.

Group opacity applies after composing children. Two overlapping opaque red shapes
inside a half-opacity group should have the same color in their overlap as in the
non-overlapping area. Nested half-opacity groups produce quarter opacity. Stopping
an opacity animation restores its base opacity.

Recording preserves raw opacity values. Playback clamps NaN and negative values
to zero and positive infinity/values above one to one, matching WPF's ClampAlpha
policy. Opacity one uses a save-only scope; fractional opacity uses a composition
layer. Query conversion preserves transform identities and base opacity/clock
values in nested DrawingGroups.

The added tests exercise canonical abstract signatures, no-op scope pairing,
underflow, automatic balancing, dispatcher access, coordinate order, clip order,
retained resource identity, live updates, observer retirement, overlap composition,
nested opacity, stopped opacity clocks and canvas restoration. Validation results
are recorded in the [validation receipt](validation/drawing-state-scopes-2026-10-22/README.md).
