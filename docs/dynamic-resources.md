# Dynamic resources

`System.Windows.DynamicResourceExtension` creates a local resource expression for a dependency property. `FrameworkElement.SetResourceReference` installs the same kind of expression directly. The key stays attached to the property, so relevant resource changes can supply a new value without assigning the property again.

```csharp
var element = new FrameworkElement();
element.Resources["PanelWidth"] = 120d;
element.SetResourceReference(FrameworkElement.WidthProperty, "PanelWidth");
// element.Width is 120.
element.Resources["PanelWidth"] = 160d;
// The next owner-thread read resolves Width to 160.
```

Lookup starts at the receiving element, follows its framework-element ancestors, then checks the active application's resources, and ends with the values of the system: a key of `SystemColors`, `SystemParameters` or `SystemFonts`, such as `SystemColors.ControlBrushKey`, `SystemParameters.VerticalScrollBarWidthKey` or `SystemFonts.MessageFontFamilyKey`, resolves to the value of the property it is named after when nothing before it holds the key. Merged dictionaries participate in lookup and invalidation, including cyclic graphs. An ordinary `DependencyObject` can receive an expression through its dependency property; its supported lookup scope is application resources. Freezable mentors and deferred resources are outside this contract; the three style keys of `SystemParameters` (`FocusVisualStyleKey`, `NavigationChromeStyleKey` and `NavigationChromeDownLevelStyleKey`) stand for styles a theme supplies, so they resolve only where a dictionary holds them. Dynamic system-color references refresh when the installed desktop palette changes; platform sources and fallback values determine which colors are available.

A missing key or a resource containing null gives a local expression the dependency property's **metadata default**, even when a style or inherited value exists underneath it. The expression remains installed and can resolve a later resource. `ReadLocalValue` returns the expression, rather than its current resolved value.

`SetCurrentValue` overlays a value while keeping the expression. An unrelated key or dictionary mutation preserves that overlay; a relevant resource change invalidates it and resolves the expression again. A scalar `SetValue` or `ClearValue` retires the expression. Replacing an actual binding retires its subscriptions and reservations; reentrant replacement keeps the winning assignment. Existing template binding state is preserved by the scoped replacement path. These rules do not establish general style-setter, trigger or template resource support.

Resource subscriptions are weak. Worker-thread dictionary changes mark an expression dirty; resolution and property publication occur on its owner thread, including the next owner read or measure. They do not authorize cross-thread dependency-property access.

The extension has parameterless and key constructors and a `ResourceKey` property. A null constructor key or assignment is rejected. Calling `ProvideValue` without a key throws `InvalidOperationException`; with a key it creates a fresh, unattached expression without assigning its target. Dependency-property targets are supported. CLR targets must accept the extension through the XAML markup-extension handler or an appropriate extension-valued member; other CLR members and collection targets receive a `XamlParseException`. `DynamicResourceExtensionConverter` supports an `InstanceDescriptor` using the key constructor. Diagnostic tests pin canonical neutral and thirteen localized messages to retained upstream XML.

The complete declared public/protected metadata of **these two types** is raw-exact against Microsoft.WindowsDesktop.App.Ref 10.0.13. Mutation controls rejected 142 extension and 97 converter changes. This does not assert complete `DependencyObject` or `FrameworkElement` API parity.

Forty-five focused tests and an unchanged genuine-reference-compiled caller passed against the frozen product actor in actual .NET 10.0.13 child processes. Complete selected files/methods reached 429/435 executable lines (98.6207%) and 320/326 branches (98.1595%), passing both 98% gates. The final v1241 focused launcher and caller launcher each recorded exit 0 with no timeout or launcher error. The caller verifies the six assemblies in its own application directory; its command-line arguments are unused. An older combined-wrapper exit 1 remains unresolved historical evidence, separate from this rerun.

The [evidence dossier](validation/dynamic-resources-2026-10-17/README.md) records exact scope, producer sources, module identities, raw receipts and build history. The v1241 actor and frozen source snapshot share the accepted current cohort. Its six-module identity/source proof covers 1,046 PDB documents; all fifteen selected source files, including resources, remain unchanged. The actor contains other product work; acceptance here covers only the dynamic-resource manifest. It is neither whole-repository acceptance nor native Windows WPF runtime acceptance. The existing template resource path has not been migrated.

Strict product builds passed for net8.0, net9.0, net10.0 and net11.0 with zero warnings/errors, including separate WindowsBase facade checks. These build checks do not broaden the frozen actor's selected-cohort result.
