# Diagnostic carrier source authority

These files retain the affected genuine WPF implementation sources, matching reference-source excerpts, and the upstream MIT license for the two diagnostic payloads. They are source authority only and do not claim a build, test, metadata comparison, caller result, or coverage result.

The pinned upstream source is dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, used for WPF 10.0.13. The retained upstream paths are:

- `src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Diagnostics/VisualTreeChangeEventArgs.cs`
- `src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Diagnostics/StaticResourceResolvedEventArgs.cs`
- `src/Microsoft.DotNet.Wpf/src/PresentationCore/ref/PresentationCore.cs`
- `src/Microsoft.DotNet.Wpf/src/PresentationFramework/ref/PresentationFramework.cs`
- repository-root `LICENSE.TXT`

The reference excerpts establish public API only. In particular, the parameterless internal `StaticResourceResolvedEventArgs` constructor is a reference-assembly placeholder. The retained implementation source establishes the actual internal four-parameter constructor and private setters.

Pinned local WPF 10.0.13 reference assemblies:

- `PresentationCore.dll`: `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`
- `PresentationFramework.dll`: `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`

`SHA256SUMS.txt` binds the retained source evidence. Final product binaries, raw metadata output, test reports, and coverage receipts must be retained separately after root executes those gates.
