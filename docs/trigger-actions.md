# Trigger enter and exit actions

`TriggerBase.EnterActions` run when a `Trigger`, `MultiTrigger`, `DataTrigger` or `MultiDataTrigger` becomes active, and `ExitActions` when it stops being active. This holds for the triggers of a style, of a default style and of a control template.

- A trigger that is already active when its style or template is applied runs its enter actions then, as in WPF. Exit actions are not run when a style or template is applied or removed.
- The actions run after the setters of the triggers were evaluated, in the order of the triggers.
- `BeginStoryboard` in a control template finds the targets its storyboard names among the parts of that template (`Storyboard.TargetName`); in a style the names are those of the element. `Storyboard.Begin(element, template, …)` resolves names the same way.
- The storyboard is begun controllable under the name of the action, so `StopStoryboard`, `PauseStoryboard` and the other storyboard actions reach it.
- When a style or template is sealed, its actions are sealed with it and the storyboard of a `BeginStoryboard` is frozen, so that one style serves the elements of every thread.

`EventTrigger.Actions` run as before, when the routed event is raised.
