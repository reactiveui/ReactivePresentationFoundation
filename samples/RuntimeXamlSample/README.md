# Runtime XAML showcase workspace

The **Runtime XAML** workspace in the [Operations Dashboard showcase](../OperationsDashboard/README.md) exercises an advanced WPF scenario distinct from RPF's build-time XAML compiler: it parses a visual tree from a string at runtime, serializes a second unattached instance, parses the saved XAML again, and renders the original and round-tripped graphs side by side. The C# implementation in this directory is compiled into that showcase; it no longer has a separate application entry point.

The runtime graph uses the canonical WPF presentation namespace, implicit `Panel.Children` collection content, nested visual ownership, routed button events and converter-backed `Brush`, `CornerRadius`, `FontFamily`, `FontWeight`, `Thickness`, enum, numeric and Boolean values. The status line compares the important structure and values after each round trip. The serialized form is visible so namespace and property differences can be inspected directly.

The XAML and application logic are shared. Only the runtime API adapter is conditional: native Microsoft WPF uses `System.Windows.Markup.XamlReader`/`XamlWriter`, while portable RPF uses `System.Xaml.XamlServices`. Build the showcase with `-p:RPFBackend=WindowsWpf` for native WPF on Windows or `-p:RPFBackend=Portable` for RPF on Windows and Linux.

Linux validation covers both X11 (`WAYLAND_DISPLAY=`) and native Wayland (`DISPLAY=`). Windows-only interop is intentionally absent. Runtime resource references, templates, event attributes, deferred dictionaries and BAML loading are not claimed by this sample and remain portable compatibility work until separately demonstrated; they are not classified as Windows-only.

The four-backend results are recorded in the [runtime XAML validation receipt](../../docs/validation/runtime-xaml-2026-10-18/README.md).
