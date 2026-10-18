# Reusable UserControl compatibility sample

`CompatibilityApp` hosts a separately compiled `CompatibilityControls` library from unchanged shared XAML and C# source. Alongside the original resource, template, binding and layout probes, it composes three public control APIs:

- two `MetricCard` instances bind host model values into custom dependency properties and use a brush-valued dependency property;
- `EditorCard` chains a host two-way binding through a `BindsTwoWayByDefault` dependency property to its named inner `TextBox`;
- `ActionCard` raises a custom bubbling routed event and is moved live between two connected parents, recording `Loaded` and `Unloaded` transitions.

Each control owns an independent XAML namescope and defines a same-named local resource with a different value. The green parity receipt checks property propagation, inner bindings, local resource identity, namescope isolation, the routed sender/original source, current parent, and lifecycle counts after every operation.

Build or run with `-p:RPFBackend=WindowsWpf` for Microsoft WPF on Windows, or `-p:RPFBackend=Portable` for RPF on Windows and Linux. Although the consumer projects retain their normal `net10.0-windows`/`UseWPF` declarations, `RPF.Sdk` normalizes the effective Portable target to `net10.0` and substitutes the portable presentation assemblies. Source-checkout validation before the next package cut can additionally pass `-p:RPFCompilerPath=<repository>/src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll`. Linux validation covers both X11 and native Wayland. Windows shell, registry, COM/OLE, HWND hosting and other operating-system integrations are intentionally outside this portable control sample and remain Windows-only.
