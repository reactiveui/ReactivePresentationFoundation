# Dispatcher priority validation

`Dispatcher.ValidatePriority(priority, parameterName)` now supports the WPF static API. It accepts all levels from `DispatcherPriority.Inactive` through `Send`. Other enum values throw `System.ComponentModel.InvalidEnumArgumentException` with the supplied parameter name. Existing WPF calls, including named arguments and null parameter names, require no source changes.

The method performs a pure check: it neither creates a dispatcher nor changes queued work, and can be called on any thread. Valid warmed calls allocate zero bytes in the local C# probe. Existing posting and timer methods retain their current exception policies; this slice adds the canonical validator without rewriting those paths.

The effective nullable contract matches WPF's oblivious string input. RPF emits one `NullableContext(0)` compiler attribute to express that input inside its existing nullable class context; WPF encodes obliviousness without that carrier. The validation receipts retain this raw difference and check effective nullable states, names, signatures and every noncompiler attribute.

See the [current integration](validation/dispatcher-priority-validation-root/README.md), [isolated evidence and limits](validation/dispatcher-priority-validation/REPORT.md), and [reproducible C# fixture](../validation/DispatcherPriorityValidation/README.md). Native Windows and macOS behavior still needs execution on those systems.
