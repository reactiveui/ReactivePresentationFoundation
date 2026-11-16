# CharacterCasing validation

## Final combined source review

The root reviewer independently built the actual `c712187e519cff20ce48bfb41cf167a37bc38f3a` parent with this feature and the corrected BCL enum parser. Strict builds completed with zero warnings/errors. Presentation passed 965/965, SDK passed 269/269 including 25 casing compiler cases, WPF Skia passed 152/152 including all three casing raster cases, and the frame renderer passed 4/4; all had zero failures/skips. The final 993 managed source inputs, 167 SDK runtime inputs and 205 WPF Skia runtime inputs passed their execution guards. Earlier Presentation/frame checks retain a separate source map before the compiler-only correction. No Header or Application.Current overlay is included in these results.

The first combined SDK build rejected a private helper enum placed before the constructor. Moving it after the constructor corrected the member-order diagnostic without changing parsing behavior or analyzer settings. Its failed build and the clean final build are both retained in root review records.

The public conversion audit checks standard BCL enum conversion alongside cached WPF declaration attributes. The parser uses that converter, supports defined numeric, case-insensitive, padded and comma-combined forms, and rejects results outside the three valid values. This is a declaration/BCL check, with no native WPF execution claim.

The committed-input observer measures actual bounded edits through the control in three final fresh processes. Normal measured 480 managed bytes/operation; Lower and Upper medians were 512. Lower retains a 518.32-byte maximum round. These whole-operation measurements include reset, selection, event payload, dispatch and validation. They compare different semantic work, establish no speed ranking and do not claim zero editing allocations. The original possibly overlapping run remains excluded from final quiescence claims.

These receipts cover the independently authored CharacterCasing proposal on base commit `d2dee01a4a0b3a2f81f9ae2dee4faeb3445910b8`. The checks used Linux x64, SDK `11.0.100-rc.2.26504.105`, target `net10.0`, runtime `10.0.12`, the .NET 10 Windows Desktop reference declarations, and the repository's enabled warnings-as-errors and analyzers. No browser engine or native desktop display was used for these visual checks. Admission review prepared unchanged feature sources against `21500a37c38b2059f3a5d4c3f577f8995c4e50b9`; these original receipts do not claim a replay on that newer commit or a combined Header overlay.

Strict Presentation, SDK, Skia-test and generated-consumer builds completed with zero warnings and errors. The full Presentation suite passed all 964 cases, including ten CharacterCasing runtime cases. The full SDK suite passed all 249 cases, including five CharacterCasing compiler cases. The TextBox Skia run passed four cases: the three new casing glyph checks and the existing multiline-selection rendering check.

An earlier final SDK run passed 248 of 249 cases and hit an existing media fixture's 30-second external C# compiler deadline while other builds ran. Its failure receipt is preserved in the proposal evidence. The complete rerun passed all 249 cases after this worker's concurrent compilations finished, using the original deadline and unchanged test binaries. No timeout was relaxed and no test was skipped.

## Actual generated sample and glyph painting

The built `RPF.Xaml.Compiler.dll` compiled the original TextCasingView.xaml at `samples/TextCasingCard/TextCasingView.xaml` in the recorded revision. The view has since moved into the [dashboard](../../../samples/OperationsDashboard/OperationsDashboard.App/TextCasing/TextCasingView.xaml) and gained editor names. Its emitted C# was compiled with the unchanged code-behind and actual portable presentation and Skia project references. The strict consumer build completed with zero warnings and errors, including XML documentation checks. Generated public initialization and launch helpers now include XML summaries so consumer documentation checks work without suppressing CS1591.

The consumer constructed the generated view, verified all three typed enum values and preserved initial programmatic text, then dispatched committed `Abg` text through each actual TextBox. The resulting values were `Abg`, `abg` and `ABG`. It measured and arranged the actual view and painted it using `SkiaVisualRenderer` into a 360×240 raster. The complete resulting raster exactly matched a separately constructed generated view whose expected strings were assigned programmatically. It differed from the initial raster.

Initial programmatic text retains its casing

Committed input paints Normal, Lower and Upper glyphs

This proves managed committed-input behavior and actual Skia glyph output for the generated sample. It does not establish physical keyboard input, a native SDK application/window, Windows/macOS execution or native WPF rendering parity.

## Actual compiled property-source checks

A second real compiler-generated view used enum resources seeded from ordinary application code, StaticResource, DynamicResource, a CharacterCasing binding, a Style setter, a template literal and TemplateBinding. The compiled consumer checked actual typed property values and committed-input results. Replacing the dynamic enum resource, replacing DataContext and changing the templated owner updated the expected modes; the static resource retained its original value. All checks passed.

The metadata-only compatibility audit read the actual built PresentationFramework assembly and the .NET 10 Windows Desktop references. It confirmed that `CharacterCasingProperty`, `get_CharacterCasing` and `set_CharacterCasing` no longer appear as missing TextBox member names. The committed inventory change removes only those three names and leaves TextBox partial. The full observed JSON is raw historical output; unrelated rows and totals were not copied into the compatibility inventory.

The Normal branch returns its original input string. Programmatic edits and empty user replacements skip conversion. Lower and Upper call runtime culture conversion once per nonempty replacement. No timer, per-control casing cache or new subscription is added. This is an allocation-path review, not a throughput, zero-allocation, native-performance or WPF-speed measurement.

## Preserved receipts

Evidence index maps the exact build/test logs, machine-readable TUnit reports, metadata output, generated C# and executed C# fixture to these claims. The fixture project retains its original isolated absolute paths for provenance; it is not an SDK package or a relocatable application.
