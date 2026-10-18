# Default binding Parse precedence correction

Forward implicit string conversion to a nonprimitive custom type now tries public static Parse before TypeConverter. Previously the `tryParse` direction gate skipped Parse on forward transfer. For the retained test's `SimpleValue`, binding `"alpha"` previously selected the converter result `converter:alpha`; the corrected path selects `parse:alpha`. Reverse custom conversion already used this order.

The executable correction removes the direction gate from `DefaultValueConverter.ConvertValue`'s nonprimitive return expression (lines 96–98 in the retained source). Three XML comment changes describe the direction policy. Primitive `System.Convert` pairs keep their forward `ChangeType` versus reverse Parse-before-`ChangeType` distinction. No public surface, parameter name, attribute or nullability declaration changes are proposed.

Parse selection prefers `(string, NumberStyles, IFormatProvider)`, then `(string, IFormatProvider)`, then `(string)`. The first receives `NumberStyles.Any`; culture-aware signatures receive the binding culture. A `TargetInvocationException` returns control directly to TypeConverter without attempting shorter overloads. Missing Parse also permits converter fallback.

## Six focused cases

The retained fixture has five methods generating six TUnit cases. Each exercises an actual binding expression and dependency-property target rather than a source-linked replay.

| Case | Distinguishing assertion | Execution |
|---|---|---|
| Forward simple Parse | `parse:alpha` wins over `converter:alpha`; no validation error | PASS (v3503) |
| Forward richest Parse | Styles overload wins over both shorter overloads and converter; `NumberStyles.Any` and exact binding culture identity arrive | PASS (v3503) |
| Reflected Parse FormatException | Converter receives binding culture and succeeds; shorter Parse and Binding fallback are bypassed; no validation error | PASS (v3503) |
| Reflected Parse InvalidOperationException | Same direct converter fallback and no validation error | PASS (v3503) |
| No applicable Parse | Target TypeConverter still produces `converter:alpha` | PASS (v3503) |
| Primitive directions | Grouped integer forward transfer takes Binding fallback `-1`; explicit reverse update writes `1234` without error | PASS (v3503) |

## Verification status

Root v3503 completed the focused build with zero warnings and errors, then passed all six cases with no failures or skips on Debian 13, .NET 10.0.13. The [test report](evidence/root-v3503/FocusedTests-linux-net10.0.tunit-report.json) identifies every case; [test stdout](evidence/root-v3503/test-coverage/stdout.log) reports the totals. The [changed-code gate](evidence/root-v3503/changed-coverage.json) measured 3/3 executable lines and 2/2 branches covered (100% each) over the complete expression at `src/RPF.PresentationFramework/DefaultValueConverter.cs:96–98`, including Parse-success and converter-fallback arms, passing the 98% threshold. The [raw Cobertura report](evidence/root-v3503/coverage.cobertura.xml) is retained. This bounded scope does not imply full-class coverage: the focused report prints 7.7% module line coverage.

A new public API metadata gate is N/A: the corrected helper is internal and no public declaration changes. Historical suite totals and the earlier Windows WPF, Windows RPF, X11 and Wayland screenshots are not new evidence for this correction. The pinned upstream source supports expected semantics; no new Windows runtime parity, cross-platform equivalence, full-suite pass or release readiness is claimed.

## Pinned source and license

Reference: genuine [dotnet/wpf v10.0.13](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d), commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, upstream path `src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Data/DefaultValueConverter.cs`.

- [Retained upstream source](evidence/upstream/DefaultValueConverter.wpf.cs), SHA-256 `1a78e1bee2fd181dafa526659cda77c3991c91a6bfabb8f5d99f9428b1177da5`.
- [Upstream MIT license](evidence/upstream/LICENSE.TXT), SHA-256 `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b`.
- Upstream lines 194–239 establish overload selection and reflected invocation failure handling; lines 274–286 establish Parse-before-TypeConverter; lines 453–463 distinguish primitive directions.

[Retained correction diff](evidence/proposal/source.patch), [product source](evidence/proposal/DefaultValueConverter.cs) and [six-case fixture](evidence/proposal/BindingDefaultParsePrecedenceTests.cs) preserve the inspected inputs. They are source evidence, not execution results. See [provenance and inventory](PROVENANCE.md).

### First focused build attempt

The [root v3482 receipt](evidence/root-v3482/build/receipt.json) records exit code 1, no timeout, and 174.23 seconds. The [build log](evidence/root-v3482/build/stdout.log) reports six analyzer errors in the new fixture: four SST1154 argument-layout violations and two SST1471 numeric-constant violations. This attempt did not reach tests or coverage. It is a fixture build failure, not a behavioral result or pre-fix reproduction. The retained [pre-build source hashes](evidence/root-v3482/source-pre.sha256) match the source and fixture snapshots above.

### First style-corrected retry

The [v3498 build receipt](evidence/root-v3498/build/receipt.json) records exit code 137 and a timeout after 180.31 seconds. Its [log](evidence/root-v3498/build/stdout.log) reaches the PresentationFramework output, but does not establish a completed focused build. Tests and coverage did not run. The [style-corrected fixture](evidence/root-v3498/BindingDefaultParsePrecedenceTests.cs) and [input hashes](evidence/root-v3498/source-pre.sha256) are retained separately from the first attempt. This bounded build timeout is not a behavioral failure.

### Subsequent retry and accepted focused result

The [v3501 build receipt](evidence/root-v3501/build/receipt.json) records exit 1 with three SST1521 line-length diagnostics and no timeout. Its input hashes match v3498. Root then placed each DependencyProperty.Register argument on its own line, preserving behavior; the [final fixture](evidence/root-v3503/BindingDefaultParsePrecedenceTests.cs) is SHA-256 `732c7a393bfbe07fcf3dc7e052366c1652543bcf3f70e7899951873396df30ce`.

The v3503 [build](evidence/root-v3503/build/receipt.json), [test/coverage](evidence/root-v3503/test-coverage/receipt.json) and [coverage gate](evidence/root-v3503/gate/receipt.json) all exited 0 without timeout. Product and final fixture [source continuity](evidence/root-v3503/source-unchanged-check.txt) and [actor restoration](evidence/root-v3503/actor-restored-check.txt) checks report OK, with original [actor hashes](evidence/root-v3503/actor-pre.sha256) retained. The product source remains `f24033b91021d939e4fa0991347482036ce88c4abc270b7830ecdc19e2043836`.

A current four-target build and full-suite run were not performed for this correction. These are six focused portable binding cases, not new genuine Windows runtime comparisons; previous four-host screenshots retain their original scope.
