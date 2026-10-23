# Declared path contract evidence

The source authority is WPF v10.0.13, commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Metadata comparisons use
`Microsoft.WindowsDesktop.App.Ref/10.0.13` and the local net10.0 RPF outputs.

`before.json` and `after.json` compare the 30 declared accessible top-level
reference annotation entries selected by `types.txt`; 19 mismatches were
corrected. This excludes recursive annotations, inherited declarations, raw
custom attributes and runtime behavior. `declarations.json` separately checks
declared accessible symbols and explicit interface declarations, including
parameter names; neither type has missing or extra entries in that scope.

The reusable C# audit sources and projects are in
`../brush-nullability-2026-10-23/NullableAudit.cs` and `SourceAudit.cs`.
The annotation auditor accepts framework-ref directory, candidate assembly-list
file, reference assembly-list file, and types file. The declaration auditor adds
an output caller assembly path and caller source path. The lists contain absolute
paths to RPF PresentationCore/WindowsBase/System.Xaml and the official Windows
Desktop reference assemblies, respectively; framework references target
Microsoft.NETCore.App.Ref/10.0.13.

`NullableCaller.cs.txt` compiles against both implementations with nullable
warnings treated as errors. It is a compilation probe, not an execution test:
some null constructor inputs intentionally remain invalid at runtime in WPF.
The focused TUnit cases separately exercise runtime early returns and reflection
metadata on Linux.
