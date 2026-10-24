# Generic current-value integration corrections, increment 292

Native evidence copied from the increment-291 current-local oracle and the parent baseline geometry probe. CurrentLocalNative.cs.txt and CurrentLocalNative.txt demonstrate that public ReadLocalValue/enumeration expose an accepted identity-coerced current modifier, while distinct coercion preserves public raw-source projection. Raw source ownership is therefore checked separately with HasLocalValue, GetLocalExpression, and CaptureRawSourceValues.

BindingOperations previously consumed public projection as raw ownership: template binding discovery and clearing compared ReadLocalValue to UnsetValue, and ClearAllBindings searched public enumerated values for expressions. The corrected implementation checks actual membership/expressions. A nonvisual OneTime regression checks ClearAllBindings while a current modifier hides its expression from public enumeration.

BaselineNativeState.cs.txt / BaselineNativeState.txt and BaselineNativeGeometry.cs.txt / BaselineNativeGeometry.txt preserve the native control. Equal-default SetCurrentValue(Baseline) remains a no-op: source Default, current false, local UNSET, superscript child geometry unchanged through set/clear. A literal local Baseline resets child geometry and clear restores ancestor alignment. Native IsMeasureValid remains true for both branches. Existing RPF source-only local invalidation differs from native and remains a separate follow-up; this increment corrects the equal-current expectation only.

Generic tests retain raw-source assertions independently of public projection. ExpressionPublicationAuthorityTests uses awaited TUnit assertions instead of its previous custom throwing assertion helper.

Verification: the coordinated strict Release net10 build completed with zero warnings/errors. The fresh full PF DLL tests/RPF.Presentation.Tests/bin/Release/net10.0/RPF.Presentation.Tests.dll ran 5,786 cases: 5,783 passed, two document cases failed, and one native-dialog case was skipped. All assigned generic cases, including both new ClearAllBindings regression cases, passed. Full output and coverage live in sibling integration-document292/pf-tests-net10.txt and pf-results-net10/ef11dea3-b242-4d43-9585-3f3ee8d92e3f.cobertura.xml. MTP bounded BindingOperations coverage reports only missed lines 31-32 and partial branches on line 248; the three changed ownership checks are covered. Broader and net11 gates remain with the parent.

stale-debug-generic-net10.txt and results-net10/ preserve an accidentally executed OLD Debug DLL: 186 cases, 158 passes and 28 failures in pre-correction assertions. It does not contain the new two cases and is explicitly excluded from acceptance evidence. No source/build changes were made by that run.
Expanded coverage XML is retained as its original relative member in ../integration-coverage292.zip (SHA256 inventory in ../integration-coverage292.json); the untracked expanded copy was removed after complete readback verification.

Raw text logs and native .cs.txt inputs are retained under their original relative paths in ../integration-logs292.zip (inventory: ../integration-logs292.json). Each member was read back and hash-verified before removing its untracked expanded copy.

Full HTML and TUnit JSON reports are retained under their original relative paths in ../integration-reports292.tar.xz (inventory: ../integration-reports292.json), with complete per-member readback verification.
