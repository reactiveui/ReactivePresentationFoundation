# Priority binding compatibility

The portable runtime implements `System.Windows.Data.PriorityBinding` and `PriorityBindingExpression` for FrameworkElement dependency properties, template values, and binding conditions. Definitions accept ordered `Binding` children through the canonical `Collection<BindingBase>` property and `IAddChild` contract. Public declarations and diagnostics were checked against WPF source commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d` and the Windows Desktop 10.0.13 reference assembly.

Each child has a stable, real `BindingExpression`. The first child with an available value wins. Failed higher children continue observing their sources; lower children become dormant until needed. A child fallback can make that child available. The parent fallback applies after all children fail. Parent string formatting and null replacement flow to children that have no corresponding policy. Target edits, source updates, validation publication, and binding-group ownership follow the selected child.

`BindingOperations.GetPriorityBinding` and `GetPriorityBindingExpression` return the parent definition and expression. `GetBindingExpression` returns the active single-source child. A priority expression occupies one root entry in a binding group's public expression collection; its children report the same group.

Bindings seal when expression creation begins, including failed creation. Guarded setters and aggregate collection mutations then throw the canonical sealed-definition diagnostic. WPF's exceptions remain: assigning unchanged validation flags is allowed, and the exception filter and validation-rule collection remain mutable.

The XAML compiler supports priority objects on ordinary dependency properties, keyed resources, DataTrigger bindings, and MultiDataTrigger condition bindings. Shared lexical resource lookup also handles repeated converters in ordinary Binding and MultiBinding objects. Qualified property targets retain their namespace identity, and escaped fallback/null literals lose the XAML escape prefix before assignment.

This section covers the portable managed binding paths. Priority bindings on arbitrary nonvisual DependencyObject targets, the complete WPF binding API, every BAML record, and unrestricted prebuilt WPF application compatibility remain separate work. The SDK and settings migration contract is unchanged.

Local Linux x64 validation on .NET 10 passed 1,479 Presentation tests and 250 SDK/compiler tests, with no failures or skips. The compiler fixtures compile and execute generated consumers with unused-local-function warnings treated as errors. Core, PresentationCore, PresentationFramework, the XAML compiler, and both test projects built with zero warnings and errors. [Build logs, test receipts, and reference/candidate metadata](compatibility-receipts/priority84/README.md) retain the exact scope; this is not a complete WPF or Native AOT certification.
