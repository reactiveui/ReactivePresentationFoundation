# Reach SpotLocation standalone validation

This fixture validates only `System.Windows.Xps.Packaging.SpotLocation`. The similarly named `System.Windows.Xps.Serialization.SpotLocation` in the task title is absent from the pinned WPF 10.0.13 contract.

`Metadata` reads assemblies through `MetadataLoadContext`; it does not execute them. Invoke it once each for the pinned 10.0.13 REF owner, pinned 10.0.13 runtime owner, and root-built candidate. Pass resolver directories containing Microsoft.NETCore.App.Ref 10.0.13 and Microsoft.WindowsDesktop.App.Ref 10.0.13. `Compare` pins the REF/runtime hashes, byte lengths and MVIDs, requires complete public REF/runtime/candidate equality, and requires complete declared-private-field runtime/candidate equality.

`Shared/Caller.cs` is one physical source file. `Genuine` compiles it against the explicitly supplied 10.0.13 REF directory; `Candidate` compiles the same file against an explicitly supplied root-built product directory. `Runner` has no ReachFramework reference. It loads the unchanged genuine-compiled caller in an isolated context whose candidate directory contains the exact root-built `ReachFramework.dll`, invokes the passive probe, and records caller immutability plus the loaded owner path, hash, and identity.

The genuine REF is compile/metadata authority only. Do not copy it beside the runner and do not execute the Microsoft runtime. The runner must receive the genuine-compiled caller, a directory containing the reviewed candidate owner, and a fresh receipt path.

`Directory.Build.targets` is intentionally empty. Keep it when this fixture is copied beneath the repository's `validation` directory so unrelated repository-wide build targets do not enter these standalone projects.

Root should wrap every build, extraction, comparison, and run in the repository's bounded process recorder and retain commands, exits, stdout, stderr, input/output hashes, and worktree immutability records. The fixture installs no execution result; independent packet closure measurements are not integration evidence.

The scope is managed construction, default values, mutable URI identity storage, exact `double` bit storage, public derivability, exact metadata, and candidate binding. It establishes no XPS package, signature definition, signature XML, signing, printing, native, or Windows behavior.
