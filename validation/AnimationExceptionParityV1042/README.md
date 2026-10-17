# AnimationException parity harness

The focused TUnit executable checks the narrow live owner-invalidation wrapper, unwrapped initial/direct/non-owner paths, exact clock/property/target/inner identities, legacy private serialization constructor and nonserialized context. It also checks 32 complete localized messages using embedded independent official XML excerpts: neutral plus 13 translations and en-US/fr-CA fallbacks, each under en-US and fr-FR formatting cultures. `WithCulture="false"` keeps these expected fixtures in the main assembly instead of MSBuild-inferred satellites.

The final actual .NET 10.0.13 child passed 42 tests, exit 0 without timeout. The complete exception and resource helper plus whole changed `Animatable.cs` lines 498–510 reached 21/21 executable lines; zero branches is N/A. Fourteen resource declarations are non-executable. See `coverage-scope.json` and the [sealed evidence](../../docs/validation/animation-exception-2026-10-17/README.md). A previous V1105 run failed because expected localized fixtures were missing; the embedding repair fixed the harness, not product translations. The V1108 combined wrapper still exited 1, while this child, final gates and frozen-runner checks passed.

`Genuine` compiles a caller against official references; `CallerHost` executes it against the product actor. This is not genuine Windows WPF runtime execution. `Metadata` retains full public/protected comparison machinery. The matching official WPF 10.0.13 runtime metadata is raw-exact (107 rejected mutations); reference metadata differs only by Serializable. No normalization removes that difference.

Reproduction needs the repository SDK/package configuration, official reference pack, built candidate actor and actual runtime; temporary paths in receipts must be substituted. From the repository root, typical commands are:

```sh
dotnet build validation/AnimationExceptionParityV1042/Genuine/Genuine.csproj -c Release
dotnet build validation/AnimationExceptionParityV1042/FocusedTests/FocusedTests.csproj -c Release -p:CandidateDir=/absolute/actor
dotnet validation/AnimationExceptionParityV1042/FocusedTests/bin/Release/net10.0/FocusedTests.dll --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /absolute/results
dotnet run --project validation/ChangedCodeCoverage -- --source-root /absolute/frozen-sources --report /absolute/results/coverage.cobertura.xml --manifest validation/AnimationExceptionParityV1042/coverage-scope.json --receipt /absolute/results/coverage-receipt.json
```

These are reproduction guidance, not newly executed validation. Use the retained process receipt for the actual historical invocation and the coverage tool source for its arguments. The capsule omits executable binaries and is not a standalone executable distribution.
