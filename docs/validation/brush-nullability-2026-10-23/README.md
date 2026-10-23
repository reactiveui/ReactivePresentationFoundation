# Brush annotation validation — Linux, 23 October 2026

`before-annotations.json` records the prior top-level annotation gaps. `annotations.json` records all 46 matched reference rows across the five selected brush types. `declarations-and-caller.json` records no missing/extra declarations and compiles `NullableCaller.cs.txt` against both reference sets with nullable warnings treated as errors. The null calls are not executed.

Build `SourceAudit.csproj` outside repository outputs and pass the net10.0 framework reference directory, RPF assembly-list file (PresentationCore, WindowsBase and System.Xaml), WPF 10.0.13 reference assembly-list file, `types.txt`, caller output path and `NullableCaller.cs.txt`. The separate `NullableAudit.csproj` produces the annotation auditor taking the first four arguments. Both use Roslyn from the installed SDK.

The five parameterized reflection cases additionally inspect accessible fields, properties, methods, constructors, protected factories and the explicit Brush IFormattable implementation. Per-class logs include existing brush, deserialization, marker, collection and runtime XAML regression tests. `unchanged-wpf-caller.json` reuses the caller previously compiled for the deserialization section, without recompilation against RPF. Its host and source are retained in the neighboring solid-brush-deserialization evidence directory.

The comparison excludes raw custom attributes, recursive/inherited annotations and unrelated types. Passing it does not prove full WPF/RPF parity or rendered pixel equivalence.
