# Source-preserving current values

`DependencyObject.SetCurrentValue` changes a property's current value while preserving its original value source. A style, binding, inherited value or metadata default remains the source; an explicit local assignment remains available as the raw local value.

```csharp
text.SetCurrentValue(TextBlock.TextProperty, "Current text");
```

Use `SetValue` when the application intends to replace the local assignment. Use `SetCurrentValue` when a control changes its current value while retaining the application's source. Existing WPF callers use the same signatures.

`ReadLocalValue`, local enumeration and `ShouldSerializeProperty` continue to describe actual raw local assignments. Setting a current value over a style or default does not create a local assignment. A base clone copies the original raw local values; a current-value clone includes current modifiers, including null and values equal to the default.

Accepted source assignments retain their normal priority. A current value over a style remains visible when a lower inherited value changes; clearing that style reveals the retained inherited value. Reentrant assignments preserve their raw source, and a superseded current request cannot publish over a newer accepted request.

A source replacement consumes an older current modifier when its raw assignment is accepted. Failures before that boundary preserve the previous raw source and its current modifier, including failures in effective-value lookup or staged expression coercion, payload equality and publication entry. Once a raw assignment is accepted, a later coercion failure retains that new raw assignment. Expression preparation can inspect the replacement candidate while public reads still observe the accepted current value. Newer modifiers created during that preparation remain authoritative.

Animation continues to consume the nonanimated current base before coercion. Setting a current value keeps attached clocks and expression identities. It does not force binding source reads or change `OneTime` behavior. The existing binding-expression projection of `ReadLocalValue` remains a separate compatibility limitation.

When an installed binding's initial getter, converter or validator calls `SetCurrentValue`, the pending expression retains its raw source beneath the newer current value. Lower style changes cannot replace that local expression. Callbacks during binding construction before expression installation remain a separate admission-order compatibility follow-up.

The implementation retains the existing object fields and promotes lazy local storage only when a current modifier is needed. On the tested Linux/.NET 10 runtime, ordinary construction remains **120 B** and warmed `GetValue` reads remain **0 B**. A concrete callback-authority record adds **56 B per current-value request** in this correctness stage. The first request on an owner also pays for modifier storage and, when needed, a copy of existing raw locals. See the [current acceptance-boundary validation](validation/dependency-current-values-boundaries/README.md). The [prior revision measurements](validation/dependency-current-values-revision/README.md) remain historical evidence.

Windows and macOS execution remain pending. Native WPF edge policies for current-value failure and equal-source transitions are retained as observation probes rather than claimed from Linux results.
