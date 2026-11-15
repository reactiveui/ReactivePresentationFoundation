# Data template triggers

The triggers of a `DataTemplate` apply to the tree the template created for a content control, as the triggers of a
`ControlTemplate` apply to the tree of a control.

- The tree belongs to a `ContentPresenter` (or to the content control that composes its own presentation), which is the templated
  parent of the template. A `Trigger` without `SourceName` reads that presenter, as in WPF; with a `SourceName` it reads the named
  part of the tree.
- `DataTrigger` and `MultiDataTrigger` bindings are evaluated for the root of the tree the template created, so a path binds to
  the data item, and `RelativeSource` and `ElementName` start at that tree.
- A `Setter` names a part of the tree with `TargetName`. Without a `TargetName` it sets the presenter. Setter values have the
  precedence of the setters of a control template: above the values the template gave, below local values.
- Enter and exit actions run when a trigger becomes active or stops being active, and `BeginStoryboard` finds the parts the
  storyboard names in the tree of the template.
- Triggers are applied when the tree is complete. When the same data template remains selected after a content change, the tree
  is retained and its trigger bindings follow the new data context. Changing the selected template releases the old tree's triggers.

Limits: a value a template factory or a `FrameworkElementFactory` sets on a part is a local value of RPF, which a trigger does not
override; set it as a template value (`SetTemplateValue`) when a trigger has to change it. This is so for control templates too.

Verified on Linux. Not verified on Windows or macOS.
