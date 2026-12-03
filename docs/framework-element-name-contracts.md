# FrameworkElement name-service compatibility

`FrameworkElement.FindName`, `RegisterName` and `UnregisterName` now expose the same legacy nullable contracts as WPF. An existing WPF caller that forwards nullable variables or returns a lookup result can compile after an RPF SDK substitution with nullable warnings treated as errors. The three existing CLR signatures, parameter names and runtime behavior are retained; this is a compiler-contract repair.

`FindName` can still return null for an unknown name. Test the returned value before using it. Legacy WPF metadata leaves these reference positions unspecified; matching it does not make null names or null registered objects valid. Existing validation, owner-thread checks, scope boundaries and registration errors continue to apply.

The same unchanged caller builds cleanly against genuine WPF references. Against the published Control baseline it reports eight nullable errors; against this candidate it builds with zero warnings/errors. Real genuine/SDK caller execution verifies explicit namescope registration, lookup and removal, inherited Button access, null/missing/duplicate cases and physical foreign-thread rejection. Linux regression verification passes all 2,233 cases: 387 WindowsBase, 1,679 Presentation and 167 Skia.

A whole-PresentationFramework audit preserves 3,845 executable bodies and 1,528 fields, with unchanged type/member inventories, properties/events and private metadata. Only the three intended method nullable encodings change. All five effective reference positions match WPF; the compiler emits three explicit `NullableContext(0)` carriers, so raw attribute encoding is not identical. No new allocation or speed improvement is claimed, and no additional benchmark or visual change is introduced by this annotation repair.

This slice does not implement FrameworkContentElement name-service methods or complete all template/document/name-binding behavior. Native Windows/macOS validation and broader WPF compatibility remain separate work. See the [local validation receipt](validation/framework-element-name-contracts/README.md) and [C# reproduction projects](../validation/COHORTS.md).
