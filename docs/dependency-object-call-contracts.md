# DependencyObject named-argument compatibility

Ordinary WPF calls such as `target.GetValue(dp: property)` now compile with the RPF SDK. The canonical property parameter is named `dp` on `GetValue`, `ReadLocalValue`, `SetValue(DependencyProperty, object)`, `SetCurrentValue`, `ClearValue(DependencyProperty)` and `CoerceValue`. The existing authorization-key overloads retain `key` and `value`. None of these WPF parameters is optional or has a default value.

The same names propagate through RPF's existing Freezable, FrameworkElement, FrameworkContentElement and TextElement overrides. Their current virtual slots and nullable annotations are preserved. This change adds no new APIs or property-system behavior.

Existing compiled callers remain binary compatible. WPF source requires no edits. Earlier RPF-specific source using the noncanonical name `dependencyProperty:` must use `dp:` when rebuilt. Null property arguments now report `ArgumentNullException.ParamName == "dp"`; null authorization keys still report `"key"`.

The two unchanged shared callers compile against genuine WPF references, fail against the preserved RPF SDK baseline with 11 and 14 `CS1739` errors respectively, and compile against the corrected RPF products with zero warnings/errors. Both genuine binaries and both RPF SDK binaries run successfully on Linux through the actual compatibility host. Genuine-reference compilation does not execute Microsoft WPF or verify a native Windows/macOS host.

The current integrated WindowsBase, facade and PresentationFramework builds pass strictly. Fresh WindowsBase and Presentation test builds plus the retained Skia rendering actor pass 1,795 Linux tests. The independent WindowsBase instruction comparison covers 661 current own methods: only six intentional exception-parameter string literals change, with no other instruction or checked token-header differences. The historical worker comparison covered 627 methods. The existing allocation observer measures 120 bytes per DependencyObject construction and zero bytes per warmed GetValue operation; this change makes no execution-time speed claim.

See [reproduction and exact evidence](../validation/DependencyObjectCallContracts/README.md) and the [validation receipt](validation/dependency-object-call-contracts/README.md). Missing dependency-object APIs, final/nonvirtual WPF slot parity and broader framework parity remain separate work.
