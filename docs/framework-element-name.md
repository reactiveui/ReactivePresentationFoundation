# FrameworkElement.Name

`FrameworkElement.Name` now uses the public static readonly `NameProperty` dependency-property identifier. Its default is the empty string. Local values, ClearValue, supported style setters and bindings share the same value, and effective changes refresh existing name-lookup observers.

An empty name is permitted. A nonempty name starts with a letter or underscore and contains only letters, digits or underscores. Null and invalid identifiers are rejected before replacing a valid effective value. The wrapper retains dispatcher ownership checks.

Changing Name does not rewrite an explicitly registered alias. A generated `x:Name` field continues to reference its original object after a runtime Name change. The current FrameworkElement XAML emitter assigns that field and Name without automatically registering an alias; lookup uses the existing portable fallback, so the old x:Name lookup string is not preserved automatically after renaming. An alias explicitly registered with RegisterName remains valid. Complete WPF namescope, template and storyboard parity is not claimed.

Name metadata sets `UIPropertyMetadata.IsAnimationProhibited` and no layout or inheritance flags. The metadata/animation prerequisite enforces that flag in the real Animatable application path, before clocks or held snapshots can mutate the target. A matching string animation applied to an added owner of the actual Name property must fail.

The [scoped validation](validation/framework-element-name/README.md) keeps the prerequisite separate, records genuine Microsoft-reference-compiled baseline and candidate probes, and checks supported source styles, binding, aliases, thread access, animation rejection and generated fields.

Three existing public signatures remain unresolved: Style.Setters returns the wrong collection type for unchanged WPF callers; FrameworkElement.SetBinding lacks the BindingBase/BindingExpressionBase signature; and UIElementCollection.Add returns void instead of int. Their [isolated genuine failure probes and backlog](validation/framework-element-name/known-gaps/README.md) are outside this feature. Source tests using currently supported APIs do not establish those precompiled scenarios or full SDK migration parity.
