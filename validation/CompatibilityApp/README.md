# Reusable UserControl compatibility fixture

This validation fixture hosts the separately compiled `CompatibilityControls` library using the same [window source as the Operations Dashboard](../../samples/OperationsDashboard/Compatibility/). Open **Reusable control compatibility** in the dashboard for interactive use. Alongside the resource, template, binding and layout probes, the workspace composes three public control APIs:

- two `MetricCard` instances bind host model values into custom dependency properties and use a brush-valued dependency property;
- `EditorCard` chains a host two-way binding through a `BindsTwoWayByDefault` dependency property to its named inner `TextBox`;
- `ActionCard` raises a custom bubbling routed event and is moved live between two connected parents, recording `Loaded` and `Unloaded` transitions.

Each control owns an independent XAML namescope and defines a same-named local resource with a different value. The green parity receipt checks property propagation, inner bindings, local resource identity, namescope isolation, the routed sender/original source, current parent, and lifecycle counts after every operation.

Build the fixture with `-p:RPFBackend=WindowsWpf` for Microsoft WPF on Windows, or `-p:RPFBackend=Portable` for RPF on Windows and Linux. The repository smoke command injects its probe into this wrapper. Although the consumer projects retain their normal `net10.0-windows`/`UseWPF` declarations, `ReactiveUI.RPF.Sdk` normalizes the effective Portable target to `net10.0` and substitutes the portable presentation assemblies. Source-checkout validation before the next package cut can additionally pass `-p:RPFCompilerPath=<repository>/src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll`. Earlier Linux validation covered X11 and native Wayland. Windows shell, registry, COM/OLE, HWND hosting and other operating-system integrations are outside this control fixture.
