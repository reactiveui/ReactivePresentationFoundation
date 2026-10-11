# Visual state transitions

`VisualStateManager.GoToState` and `GoToElementState` move a group of a control's template to a state. They follow the WPF 11.0.0 `VisualStateManager`, `VisualStateGroup` and `VisualTransition` sources.

## What a state change does

1. The manager looks for the state in the groups of the state groups root: the root of the control's template, the content of a `UserControl`, or the control itself when it has no template. An element given to `GoToElementState` is its own root. A group that is already in the state is left alone and the call returns true.
2. When `useTransitions` is true, `VisualStateGroup.Transitions` is searched for the transition that fits the change. A transition that names both states ranks highest, one that names only the new state next, one that names only the old state after it, and the first transition that names neither state is the default. A transition that names a different state is ignored.
3. With no transition, or a transition whose `GeneratedDuration` is zero and whose storyboard has no duration, the state storyboard starts at once, the storyboards of the previous change are removed, `CurrentStateChanging` and `CurrentStateChanged` are raised one after the other, and `CurrentState` is set.
4. Otherwise the manager generates a storyboard. For every property that the new state animates, a `DoubleAnimation`, `ColorAnimation` or `PointAnimation` moves the property from its current value to the value of the first key frame (or `From`, or `To`) of the state's animation, over `GeneratedDuration` and with `GeneratedEasingFunction`. For every property that only the previous change animated, an animation moves it back to its base value. Animations that the transition's own storyboard already contains are not generated. Animations of other types are not generated and take effect when the state storyboard starts. The names of the targets are kept, so a generated animation finds the same element as the animation it stands for.
5. The explicit transition storyboard and the generated one run first. `CurrentStateChanging` is raised and `CurrentState` is set at once. When both have finished the state storyboard starts, provided the control and the state groups root are still in a presentation source and the group is still in that state, and `CurrentStateChanged` is raised.

The event sender is the state groups root, and `VisualStateChangedEventArgs.Control` is null when the change was requested with `GoToElementState`.

## Custom managers

`VisualStateManager.CustomVisualStateManager` is read from the state groups root. A custom manager's `GoToStateCore` is called even when no group holds the state: `group` and `state` are then null and the manager decides the result. The base `GoToStateCore` runs the behaviour above and throws `ArgumentNullException` for a null state.

## RPF notes

- The groups collection keeps the RPF behaviour of `GetVisualStateGroups`, which creates an empty list the first time it is read, and `VisualStateGroupsProperty` stays a plain attached property.
- A control without a template that holds its groups itself is found because the manager falls back to the control. WPF finds no groups in that case.
- When no transition applies and `useTransitions` is false, no generated storyboard is built, so a state change without transitions allocates nothing for generation.
- `GetTransition` follows upstream: a change from no state (the first change of a group) counts a transition without `From` as matching the old state.

Verified on Linux. Not verified on Windows or macOS.
