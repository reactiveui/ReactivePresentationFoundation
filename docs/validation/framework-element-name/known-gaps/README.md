# Public signature backlog outside the Name property

The final genuine Microsoft-reference-compiled fixture includes isolated `KnownSignatureGaps` probes so these existing failures cannot be confused with Name-property behavior. They execute against the preserved coherent product closure from `cfd3ae7ed258e726a9b6d7392c5bf5d79a77493d`, using the same final fixture binary as the Name baseline.

| Probe | Microsoft WPF signature required by the binary | Existing portable signature | Actual result |
| --- | --- | --- | --- |
| `ProbeStyleSetters` | `SetterBaseCollection Style.Setters` | `Collection<Setter> Style.Setters` | `MissingMethodException`; see `style-setters.observed.json` |
| `ProbeSetBinding` | `BindingExpressionBase FrameworkElement.SetBinding(DependencyProperty, BindingBase)` | `BindingExpression FrameworkElement.SetBinding(DependencyProperty, Binding)` | `MissingMethodException`; see `set-binding.observed.json` |
| `ProbeChildrenAdd` | `int UIElementCollection.Add(UIElement)` | `void UIElementCollection.Add(UIElement)` | `MissingMethodException`; see `children-add.observed.json` |

All three remain unresolved backlog items. They require separate public collection/binding-base work and corresponding source and binary compatibility tests. The Name feature does not change these signatures or claim these precompiled scenarios succeed. Its source regressions exercise the currently supported style and binding APIs; its genuine precompiled probe covers the narrower Name field, metadata, local-value and explicit-name-alias contracts. The candidate probes record the same three MissingMethodException failures, separately from the baseline observations.

The final Name alias fixture does not need to insert a visual child, and its bounded allocation probe uses self-FindName, so these two Name scenarios do not require the unrelated collection signature. FrameworkElement x:Name emission also remains partial: it assigns its field and Name without automatic explicit namescope registration; generated field identity and separately registered aliases are tested independently.
