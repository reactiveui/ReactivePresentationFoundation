# FrameworkElement.Name

`FrameworkElement.Name` now uses the public static readonly `NameProperty` dependency-property identifier. Its default is the empty string. Local values, ClearValue, supported style setters and bindings share the same value, and effective changes refresh existing name-lookup observers.

An empty runtime name is permitted. A nonempty name starts with a letter or underscore and contains only letters, digits or underscores. Null and invalid identifiers are rejected before replacing a valid effective value. The wrapper retains dispatcher ownership checks. Compiled XAML has a stricter literal-name contract: empty names and markup expressions in Name are rejected, as is setting both Name and x:Name on one object.

Changing Name does not rewrite an explicitly registered alias. The [generated-page compiler](generated-page-names.md) assigns the field and Name, then registers the original literal Name/x:Name key on the page root. The field and original lookup key therefore retain their object after a runtime Name change, including before visual materialization. Complete WPF namescope, template and storyboard parity remain pending.

Name metadata sets `UIPropertyMetadata.IsAnimationProhibited` and no layout or inheritance flags. The metadata/animation prerequisite enforces that flag in the real Animatable application path, before clocks or held snapshots can mutate the target. A matching string animation applied to an added owner of the actual Name property must fail.

The [scoped validation](validation/framework-element-name/README.md) keeps the prerequisite separate, records genuine Microsoft-reference-compiled baseline and candidate probes, and checks supported source styles, binding, aliases, thread access, animation rejection and generated fields.

The original [isolated failure probes](validation/framework-element-name/known-gaps/README.md) recorded three signature gaps. Subsequent [Style setters](style-setters.md), [SetBinding validation](validation/setbinding-current/README.md) and [UIElementCollection.Add](uielementcollection-add.md) address those selected contracts. Their scoped evidence does not establish full SDK migration parity.
