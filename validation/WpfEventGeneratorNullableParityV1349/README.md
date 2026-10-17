Prepared validation only; no builds, tests, coverage, or metadata probes were executed during preparation.

The tool project links the whole original `tools/GenerateWpfEventApi.cs`; the focused test loads that compiled assembly and invokes its exact entry point in process. Instrument `WpfEventGeneratorOriginalV1349.dll` in the same TUnit execution context. Measure the whole original file/top-level Main, without clipping selectors; target >=98% executable lines and branches. Coverage is planned and unmeasured.

Run recipe (root orchestrator may substitute its isolated restore/build/instrumentation commands):

```sh
export RPF_REPOSITORY_ROOT=/workspace/ReactivePresentationFoundation
export NEWOUT=/absolute/fresh/private/evidence
# NEWOUT/generator-v1349 must not already exist.
dotnet run --project validation/WpfEventGeneratorNullableParityV1349/FocusedTests/FocusedTests.csproj -c Release -- --coverage --coverage-output-format cobertura --coverage-output "$NEWOUT/generator-coverage.cobertura.xml"
dotnet run --project validation/WpfEventGeneratorNullableParityV1349/NullabilityProbe/NullabilityProbe.csproj -c Release -p:GeneratedDelegateSource="$NEWOUT/generator-v1349/SyntheticDelegates.g.cs"
```

The first command generates private outputs for all three real schema projects, checks complete matching declarations/templates, tests unchanged/stale destination behavior and invalid CLI counts, and generates the synthetic schema. The second compiles that exact synthetic output and asserts runtime nullability metadata, including scope restoration after the disabled declaration. Both commands must pass; string assertions alone are not the nullable parity proof. The TUnit and coverage packages use existing central versions. No product project closure or synthetic product API stand-ins are involved.
