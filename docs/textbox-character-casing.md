# TextBox CharacterCasing

`System.Windows.Controls.TextBox.CharacterCasing` is a typed dependency property with `Normal` (0), `Lower` (1) and `Upper` (2). Its default is `Normal`; undefined enum values are rejected through both the CLR property and direct dependency-property writes. It uses the existing owner-dispatcher access rules, bindings and property observation. Its metadata has no inheritance, layout, rendering or two-way-binding flags.

```xml
<TextBox CharacterCasing="Upper" MaxLength="12" Text="Mixed" />
```

The initial `Text` stays `Mixed`. Committed user text is converted using `CultureInfo.CurrentCulture`, then replaces the selection under the existing MaxLength and whole-text-element rules. Casing does not change the original text-input event payload. Existing text and the other parts of a selection replacement keep their case. Changing CharacterCasing applies to subsequent input and does not rewrite existing content.

Programmatic `Text` assignments, dependency-property writes, bindings, `SelectedText` and `AppendText` preserve their supplied case and retain the existing programmatic length behavior. Read-only controls reject user input. Return and tab retain their existing opt-in filtering.

The XAML compiler uses the public BCL EnumConverter on a compiler-only enum with the documented `Normal` (0), `Lower` (1) and `Upper` (2) declarations, then requires a defined result and emits a canonical typed enum assignment. This supports case-insensitive names, surrounding whitespace, integer literals and comma-separated combinations that resolve to a defined mode. For example, `lower`, `  Upper  `, `1` and `Normal, Lower` compile; `3` and `Lower, Upper` produce a source diagnostic because they resolve to undefined values. Empty input and unknown names also produce source diagnostics. The public reference declarations expose no custom converter on this enum or property; this BCL observation does not claim native WPF XAML execution. Existing bindings, style setters, StaticResource, DynamicResource, template literals and TemplateBinding use the typed dependency property. Resource values must be actual CharacterCasing enum values. The [dashboard text input casing workspace](../samples/OperationsDashboard/README.md) contains all three modes in ordinary WPF XAML.

## Scope and evidence

The public contract was checked against the .NET 10 Windows Desktop reference declarations and Microsoft's public [TextBox.CharacterCasing property documentation](https://learn.microsoft.com/en-us/dotnet/api/system.windows.controls.textbox.charactercasing?view=windowsdesktop-10.0) and [CharacterCasing enum documentation](https://learn.microsoft.com/en-us/dotnet/api/system.windows.controls.charactercasing?view=windowsdesktop-10.0). No WPF implementation code was used.

`TextBoxCharacterCasingTests` checks metadata, assembly identity, invalid values, owner-thread access, all casing modes, Turkish culture, selection replacement, caret placement, text notifications, event payload preservation, programmatic edits, read-only rejection, binding retention, filtering and grapheme-safe length limits. `TextBoxCharacterCasingCompilerTests` checks three typed literal assignments, an undefined-literal diagnostic and resource/binding/style/template emission. `TextBoxCharacterCasingRenderingTests` compares the actual Skia glyph rasters for committed input against independently assigned expected text in all three modes and checks that different cases produce different rasters.

This feature covers the existing committed TextInput path. TextBox clipboard commands, IME composition and input-language selection remain incomplete; current-culture conversion is not a claim of WPF input-language parity. Windows/macOS execution, physical keyboard input, native WPF behavior and full TextBox parity have not been established by managed Linux tests. The control remains partial in the compatibility inventory.

The Normal input branch retains the input string; programmatic edits skip conversion. Lower and Upper use the runtime's culture-aware string conversion once per nonempty user replacement, without a per-control cache, timer, subscription or extra text-element scan. Existing editing allocations still apply. This is a scoped allocation rationale, not a speed or zero-allocation claim.

See the [scoped validation receipt and actual sample rasters](validation/textbox-character-casing/README.md).
