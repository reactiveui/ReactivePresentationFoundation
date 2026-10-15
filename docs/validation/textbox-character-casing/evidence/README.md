# Original isolated CharacterCasing evidence

These are preserved outputs from `/tmp/rpf-character-casing`, based on `d2dee01a4a0b3a2f81f9ae2dee4faeb3445910b8`. They are historical Linux x64, SDK 11 RC2, net10.0 managed checks, not a replay on admission parent `21500a37c38b2059f3a5d4c3f577f8995c4e50b9`. Public feature sources and tests remained byte-identical at admission review; `feature-sources.sha256` records their reviewed bytes. Root owns combined-source verification and publication.

| Claim | Actual receipt |
| --- | --- |
| Presentation strict build, zero warnings/errors | [presentation-net10-final-build.log](presentation-net10-final-build.log) |
| Final enum ABI test leaf build, zero warnings/errors | [presentation-net10-abi-build.log](presentation-net10-abi-build.log) |
| 964 Presentation passes | [presentation-net10-abi-full.log](presentation-net10-abi-full.log), [TUnit report](presentation-net10-abi-full/RPF.Presentation.Tests-linux-net10.0.tunit-report.json) |
| SDK strict repaired-source build, zero warnings/errors | [sdk-net10-repaired-build.log](sdk-net10-repaired-build.log) |
| 249 SDK passes on complete unchanged rerun | [sdk-net10-quiescent.log](sdk-net10-quiescent.log), [TUnit report](sdk-net10-quiescent/RPF.Sdk.Tests-linux-net10.0.tunit-report.json) |
| Earlier 248/249 SDK run, existing external compiler deadline | [verbatim log encoded as JSON](sdk-net10-final.log.json), [TUnit report](sdk-net10-final/RPF.Sdk.Tests-linux-net10.0.tunit-report.json) |
| Skia strict build, zero warnings/errors | [skia-net10-final-build.log](skia-net10-final-build.log) |
| Four TextBox Skia passes, including three casing cases | [skia-net10-final-textbox.log](skia-net10-final-textbox.log), [TUnit report](skia-net10-final-textbox/RPF.Wpf.Skia.Tests-linux-net10.0.tunit-report.json) |
| Compiler XML summary build, zero warnings/errors | [compiler-documented-build.log](compiler-documented-build.log) |
| Actual generated sample and resource/template consumer strict build | [generated-sample-net10-build.log](generated-sample-net10-build.log) |
| Consumer assertions and generated glyph PNGs | [sample-result.txt](sample-result.txt), [resource-result.txt](resource-result.txt), [before](../sample-before.png), [after](../sample-after.png) |
| Metadata-only observation | [compatibility-observed.json](compatibility-observed.json) |

The empty `generated-sample-net10-run.log` reflects a successful quiet fixture; the fixture writes result text only after its assertions. The generated files, original project, XAML and executed program are retained in `generated/`, `generated-resources/` and `fixture-project/`. Absolute paths in that project and `generated-sha256.txt` retain their original meaning. No path was silently rewritten or presented as a new execution.

The SDK timeout receipt includes warnings emitted by the existing external compiler fixture. Its original log contains a whitespace-only line, so the complete unchanged text is preserved in the `rawUtf8` JSON string with its original SHA-256. The zero-warning claims above apply to the corresponding strict project build receipts. The unchanged complete SDK rerun used the original test timeout and passed without skips.

Only the TextBox row from the broad metadata observation informs this change: exactly `CharacterCasingProperty`, `get_CharacterCasing`, and `set_CharacterCasing` are removed from its missing-name list. Unrelated raw metadata totals and rows are historical observations and do not refresh the committed inventory. Member names alone do not verify signatures or full behavior.

These checks cover committed TextInput, culture-aware casing, property sources and managed Skia output. Clipboard, IME and input-language behavior remain incomplete. No native Windows/macOS/WPF execution, SDK package publication, physical keyboard, allocation measurement or performance comparison is claimed.
