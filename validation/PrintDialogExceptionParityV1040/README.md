# PrintDialogException focused validation

Scope: the complete `System.Windows.Controls.PrintDialogException` class, including all public constructors and its protected serialization constructor. No print-dialog or printing functionality is exercised.

`FocusedTests` contains four TUnit tests covering constructor messages/inner identity, inherited serialization restoration, malformed/required/optional state against a derived BCL `Exception`, and declaration shape. `Guidance/Bcl` retains official dotnet/runtime v10.0.13 sources and hashes explaining optional fields. `source` retains pinned WPF implementation guidance and provenance. Direct serialization-constructor calls do not require BinaryFormatter.

`Metadata` compares all declared public/protected metadata. Official 10.0.13 reference metadata intentionally differs in the Serializable flag alone; official matching win-x64 runtime metadata is raw-exact, rejecting 75 leaf mutations. Preserve `[Serializable]`; do not normalize away the discrepancy. `Genuine` compiles a caller against official references; `CallerHost` runs that caller against the product actor. This does not execute Windows WPF.

Example reproduction from the repository root, with a compatible SDK and built product closure:

```sh
dotnet build validation/PrintDialogExceptionParityV1040/FocusedTests -c Release -p:CandidateDir=/absolute/product-actor
dotnet validation/PrintDialogExceptionParityV1040/FocusedTests/bin/Release/net10.0/FocusedTests.dll --coverage --coverage-settings validation/TemplateAttributesParityV924/coverage-settings.xml --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /absolute/results
dotnet build validation/PrintDialogExceptionParityV1040/Genuine -c Release -p:GenuineReferenceDir=/absolute/official/ref/net10.0
dotnet build validation/PrintDialogExceptionParityV1040/CallerHost -c Release -p:CandidateDir=/absolute/product-actor
```

Use the retained launcher arguments, metadata tool source and coverage receipt for exact invocation and scope; substitute temporary paths. The metadata tool is positional (inspect `FullMetadata.cs` before invoking it). The sealed capsule is an audit artifact, not a binary distribution.

Recorded V1108 result: actual .NET 10.0.13 child exit 0, four tests passed, whole class 8/8 lines and 0/0 branches (N/A), final 98% gate exit 0. Reference-compiled product caller exit 0. Earlier V1095 incorrect BCL assumptions are superseded. Wrapper status 1 is distinct from child/gate status; no test rerun is claimed by this documentation update. See [the dossier](../../docs/validation/print-dialog-exception-2026-10-17/README.md).
