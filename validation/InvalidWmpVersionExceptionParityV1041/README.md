# InvalidWmpVersionException focused validation

The [consumer guide](../../docs/invalid-wmp-version-exception.md) defines the bounded contract; the [evidence dossier](../../docs/validation/invalid-wmp-version-exception-2026-10-17/README.md) retains actual verification.

Five TUnit tests cover constructors, inheritance and metadata, null messages/inner exceptions, inherited exception state, derivation, and protected legacy deserialization. Expectations for default SystemException messages, deserialized type names and optional fields use an independent BCL oracle and pinned `Guidance/Bcl` source. Earlier V1095 expectations were incorrect and were repaired before the retained V1108 passing run. Scope is the whole exception class; no WMP playback or native media behavior is claimed.

Reproduce using an actual .NET 10 SDK/runtime, a built product actor and official Microsoft.WindowsDesktop.App.Ref 10.0.13 references. Replace absolute paths:

```sh
dotnet build FocusedTests -c Release -p:CandidateDir=/absolute/actor
dotnet FocusedTests/bin/Release/net10.0/FocusedTests.dll --coverage --coverage-settings ../TemplateAttributesParityV924/coverage-settings.xml --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /absolute/results
dotnet run --project Metadata -- extract /absolute/reference/PresentationCore.dll System.Windows.Media.InvalidWmpVersionException > reference.json
dotnet run --project Metadata -- extract /absolute/runtime/PresentationCore.dll System.Windows.Media.InvalidWmpVersionException > runtime.json
dotnet run --project Metadata -- extract /absolute/actor/PresentationCore.dll System.Windows.Media.InvalidWmpVersionException > product.json
dotnet run --project Metadata -- compare runtime.json product.json
```

The runtime comparison is raw-exact with 75 rejected leaf mutations. The reference comparison differs solely on the Serializable type bit; preserve the discrepancy. `Genuine/Caller.cs` supplies reference-compiled caller scenarios executed by `CallerHost` against product binaries. The Windows Genuine oracle remains unbuilt/unrun; official runtime assemblies are inspected as metadata, not executed.

Actual V1108 child: five tests PASS, exit 0 without timeout, .NET 10.0.13, coverage 8/8 executable lines; zero branches means N/A. Both 98% coverage gates pass. The V1108 wrapper exited 1 despite all three children exiting 0 and independent final gates passing. The retained evidence records this wrapper outcome without attributing it to a product bug. Runner recheck verified 506/506 hashes, zero failures; actor hash check passed.

Frozen actor `/tmp/parity-v1089-actor`, producer snapshot `/tmp/parity-v1089-sources`, original source root `/tmp/rpf-parity-v1008`: six modules/all 1,026 PDB documents verified. The reference-compiled caller exited 0. Strict net8.0/net9.0/net10.0/net11.0 product dependency and facade closure builds passed with zero warnings/errors. Later build checks do not redefine the frozen actor.
