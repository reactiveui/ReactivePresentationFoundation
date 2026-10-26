# Native coercion identity parity

This increment matches native WPF 10.0.13 and 11.0.0-rc.3.26522.148 for metadata coercion identity. A declared reference property uses identity equality. A declared string or value type uses value equality, preserving the input box when the proposal is equal. The coercion proposal is the equality receiver; the input is its argument. Returning the exact input does not invoke application equality to classify coercion.

The C# implementation reuses the property's declared-type comparer and carries the computed coercion classification with its prepared result. It adds no public API or dynamic-code requirement. Seven coercion regression cases cover reference equality, scalar box retention, object-declared values, and operand order.

The priority publication fixture retains its distinct-result assertion with a genuinely unequal payload. A separate equal-coercion case preserves the original equal-payload scenario and checks input retention. Raw ownership, expression identity, callback counts, and explicit refresh assertions remain covered.

## Evidence

`validation-summary.json` records the completed Windows and Fedora gates. `tested-source-hashes.json` identifies the six tested C# files and verifies raw-byte agreement between workspaces; Git blob identities account for repository text normalization. The archive manifests contain member hashes verified by reading the archives back.

- `native-proofs.zip`: native and RPF probes, assembly origins, operand-order observations, equality traces, and the separately investigated helper contract. The latest equality probes include stack diagnostics; earlier outputs retain the same value observations without those diagnostic lines.
- `final-evidence.zip`: strict solution builds, test runs, package identity checks, original red tests, diagnostic evidence, and fresh coverage. The isolated method coverage report selects the matching partial-class node without changing its hits; the raw report is retained too.

Native probes use the actual WindowsDesktop runtime. Their sources are independent of RPF source, except for the explicitly named RPF oracle. The standalone probe projects are intended for a neutral directory outside repository build imports.

## Remaining parity work

Current-modifier classification still uses ordinary value equality in separate paths. A native/RPF probe shows a distinct reference-typed current value survives explicit recoercion in WPF without application equality, but RPF invokes equality and loses it. That is the next declared-type equality regression to fix.

This is a scoped receipt, not full WPF or native AOT acceptance. A separate probe demonstrates an additional preparation comparison in RPF before its Core notification comparison. During equality, WPF observes the incoming stored value once; RPF observes the old value and then the incoming value. That remaining difference requires a shared decision after storage acceptance while preserving deferred history and reentrant ownership; it is not fixed by this increment. See the [WPF implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/DependencyObject.cs).

`DependencyPropertyHelper` remains missing. Its native metadata, guards, default/current flags, and six template scenarios have been captured. Literal values, trigger setters, and local overrides report a static templated value; template bindings, bindings, and dynamic resources report a dynamic one. Implementation and broader expression, animation, inheritance, and reentrant phase validation remain required. Other queue and native AOT requirements remain active.

The phase probe confirms that first-assignment coercion still exposes the accepted default source, without invoking coercion through the query. An equal current assignment to the metadata default leaves no current modifier; a distinct metadata result is coerced but not current. The bridge must preserve these distinctions without evaluating a property. Default/theme style provenance and content-element template membership also require explicit ownership rather than inference from an ordinary parent.

The equivalent RPF getter observations agree, but the sentinel display differs: native `UnsetValue` prints `{DependencyProperty.UnsetValue}`, while RPF prints `System.Object`. Sentinel display parity remains a separate follow-up.
