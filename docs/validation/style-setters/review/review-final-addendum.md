# Independent review — final addendum

**Disposition: no remaining source or selected-core metadata blocker identified for this bounded Style/Setter compatibility slice.** Root retains responsibility for staging, combined-root integration gates and the unsigned commit. This review performed no builds and edited only new independent review artifacts.

## Final identity and exact supported core

Final rebuilt PresentationFramework.dll SHA-256: `51df5ad6494822c6d0f03ad299fdd6e1910b700e6a50f99fbdc3456e40b2252f`. The actual pinned Microsoft.WindowsDesktop.App.Ref 10.0.13 reference DLL SHA-256: `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8` (ReferenceAssembly=true). Independent final PE metadata extraction is `candidate-final-build.json`; exact narrow-core comparison is `final-core-metadata-comparison.json`, with `allSelectedCoreMethodsMatch=true`.

The comparison checks type flags/base classes and selected public/protected method flags, return types, parameter types and parameter names. It covers all selected SetterBase/SetterBaseCollection methods, Setter constructors and Property/Value/TargetName accessors, and Style constructors, TargetType/BasedOn/Setters/Triggers/IsSealed accessors and Seal. Public IsSealed getters are now ordinary nonvirtual methods, matching the reference; explicit internal interface implementations removed the prior Final|Virtual|NewSlot mismatch. No other public implicit IStyleSealable implementation was found.

This does not claim complete metadata equality: internal implementation interfaces and nullable attributes differ, and documented public markup/ambient/namescope, ISupportInitialize, Resources, static markup/converter handlers and broader trigger declaration gaps remain. No fake API or no-op lifecycle facade was identified. No Microsoft implementation method bodies were inspected.

`final-source-and-product-hashes.json` records all reviewed core source, tests, fixture sources and final product. At final receipt review none of those files had changed. `final-reviewed-gate-hashes.json` records that check and hashes 18 underlying receipts; historical initial source, old candidate metadata, failed033 and prior comparison results remain separate.

## Closed review findings

1. Inactive ordinary style triggers now reject named setter targets during Seal, before immutability commits. The regression checks unsealed retry state, repairs the name, and exercises ordinary/active/restored actual values.
2. Actual named ControlTemplate triggers now use a separate internal validation path, preserving the independent template lifecycle rather than inadvertently sealing it through a temporary Style. Existing named-template tests continue exercising the actual path.
3. Mutable template setters validate a captured Value at actual use. The new regression mutates an inactive named-template object-DP setter to Binding after ApplyTemplate, verifies activation rejects without installing a literal Binding, then repairs the literal and activates successfully.
4. The three public IsSealed getter method flags now exactly match the supported core reference contract, independently confirmed on the rebuilt product.

The narrow Binding rejection also occurs in Style sealing and initial template validation, including object-typed properties. Unfreezable style Freezable values reject explicitly. Source review confirms whole owned structural graph guards precede validators, shared-node/cycle handling, structural retry cleanup, and child commit before Style dispatcher detachment. Documentation accurately limits rollback to structural editability and discloses retained mutable nested Binding/source/converter objects and prior Freezable freeze side effects.

## Actual gate evidence reviewed

Worker build receipts041/042/043 show successful product/test/host builds with zero warnings and errors. Final runtime receipt046 reports **1074/1074 passed, zero skipped**, including the new named-style and mutable-template regressions. Receipt047 reports unchanged Microsoft-reference fixture marker43, actual SDK-generated XAML widths42 →84 →42, sealedGraph=true; fixture bytes match SHA `26799267352ef30db5f527b69e27313e5619afe0a1af9df52ca6827189dcd396` before and after. Receipt049 records the frozen original probe failing on baseline with the precise missing SetterBaseCollection getter and succeeding on the candidate. These are worker-run receipts independently read here, not independent reruns or native Windows execution.

Earlier failed033 remains preserved. Its two failures exposed the existing FrameworkElement.DataContext wrapper bypass of a style-provided effective DP value; that gap is explicitly documented. The repaired retry tests use registered object dependency properties and GetValue, testing the setter behavior without claiming the unrelated DataContext wrapper is fixed.

Two allocation/lifetime pairs050 use the exact final product SHA above. Both show Style construction160 →64 B/op, Setter64 →72 B/op, Style plus one setter280 →264 B/op, and new Border plus first application4088.408 →4912.408 B/op; explicit first seal is824 B/op. Repeated Seal and warmed effective-width reads allocate0 measured bytes. Both ordinary-element weak-reference probes report retainedElement=false. These are bounded current-thread allocation observations, not object sizes, timing improvements, general performance claims, or a GC proof for external binding-source lifetime.

## Remaining scope limits

The initial review and correction artifacts retain the exact evidence and earlier limitations. Complete Style/Setter/trigger parity, unsupported per-target expressions, native Windows execution, generic markup initialization, transitive object immutability, and the DataContext wrapper remain outside the established result. The sample shares ordinary XAML/code-behind across backend builds; its source-validation harness uses local runtime wiring plus actual SDK targets, so the harness project itself is not described as textually unchanged except for one SDK string. No Browser/Servo or product source was edited by this reviewer.
