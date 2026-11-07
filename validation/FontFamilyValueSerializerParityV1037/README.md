# FontFamilyValueSerializer focused validation

The [consumer guide](../../docs/font-family-value-serializer.md) defines the bounded contract; the [evidence dossier](../../docs/validation/font-family-value-serializer-2026-10-17/README.md) retains actual verification.

`FocusedTests` checks discovery, null/empty/whitespace handling, unchanged Unicode and font-source strings, derived families, unsupported values and ignored contexts across invariant, en-US, fr-FR, tr-TR and ja-JP cultures. A separate test creates an explicitly uninitialized foundation object only to cover defensive null-Source handling. That test does not validate anonymous-family construction. Optional `FONT_FAMILY_SERIALIZER_GENUINE` supplies Windows observation JSON; no genuine Windows oracle execution is retained.

Reproduce with an actual .NET 10 runtime/SDK, a built product actor and official Microsoft.WindowsDesktop.App.Ref 10.0.13 references. From this directory, replacing absolute paths:

```sh
dotnet build FocusedTests -c Release -p:CandidateDir=/absolute/actor
dotnet FocusedTests/bin/Release/net10.0/FocusedTests.dll --coverage --coverage-settings ../TemplateAttributesParityV924/coverage-settings.xml --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /absolute/results
dotnet run --project Metadata -- extract /absolute/reference/PresentationCore.dll System.Windows.Media.FontFamilyValueSerializer > reference.json
dotnet run --project Metadata -- extract /absolute/actor/PresentationCore.dll System.Windows.Media.FontFamilyValueSerializer > product.json
dotnet run --project Metadata -- compare reference.json product.json
```

`GenuineCaller` compiles against official references; `CallerHost` runs its scenario code against product binaries. This is reference-compiled product execution, not genuine WPF execution. `Genuine` is the Windows oracle project and remains unbuilt/unrun. Use the retained scope receipt and `coverage-scope.json` for the 98% executable-line and branch gates: the entire serializer plus whole changed FontFamily constructor lines 12–16. Discovery attributes have no executable denominator. Complete FontFamily type parity is not claimed.

Actual retained focused results: two passing TUnit tests, child exit 0, 14/14 lines and 8/8 branches, complete serializer metadata raw-exact. The four-cohort wrapper exited 1 due to other exception cohorts; the serializer child and full frozen-runner before/after checks passed. Frozen actor `/tmp/parity-v1089-actor`, producer snapshot `/tmp/parity-v1089-sources`, original source root `/tmp/rpf-parity-v1008`; six modules and all 1,026 PDB documents verified.

The reference-compiled caller also executed against the product actor with exit 0 and no timeout. Strict product builds passed for net8.0, net9.0, net10.0 and net11.0 with zero warnings/errors; retained PresentationFramework logs cover the PresentationCore dependency closure for net8.0/net9.0/net11.0, with separate PresentationCore and PresentationFramework net10.0 logs.
