# PageContent package exception boundary

These TUnit executables use an instrumented `Package`/`PackagePart` with a valid
fixed-page or fixed-document payload. Each invocation selects exactly one
scenario and compatibility-switch setting. The runner starts a fresh process
for all 14 ordinary cases and four switch-cache cases. Cache cases make a
second load with a new package after flipping the switch and require the first
observed behavior to remain in effect.

```sh
dotnet run tools/RunIsolatedValidation.cs -- boundary Genuine
dotnet run tools/RunIsolatedValidation.cs -- boundary Portable
```

Pass `--no-build` after the implementation to reuse the existing build output.

On Linux, run `bash validation/PageContentPackageBoundary/Run.sh`. Set
`RPF_PAGE_BOUNDARY_DLL` to use an already built test assembly, or
`RPF_PAGE_BOUNDARY_ARTIFACTS` to choose the isolated build directory. Otherwise
the runner builds in a temporary directory. It also isolates generator outputs
and disables SCM queries for Windows-mounted workspaces. For Fedora WSL use
`PATH=/opt/rpf/dotnet:$PATH DOTNET_ROOT=/opt/rpf/dotnet` when invoking the runner.

`Genuine` pins Windows Desktop WPF 10.0.13 with roll-forward disabled.
`Portable` references the current RPF source. Build products and generated
sources have dedicated paths beneath this validation directory.

The 18 Portable scenarios passed on Windows and Fedora 45; the 18 Genuine
scenarios passed on Windows with WPF 10.0.13. The macOS target cross-compiled
on Windows, but macOS runtime behavior was not verified.

| Scenario | RPF expected behavior |
| --- | --- |
| Print-ticket relationship target-lookup null dereference | PageContent returns null by default; opt-out propagates NRE |
| Required-resource target-lookup null dereference | PageContent returns null by default; opt-out propagates NRE |
| Source GetStream null dereference | Propagates under both switch settings |
| Source Dispose null dereference | Propagates under both switch settings |
| DocumentReference relationship, GetStream or Dispose null dereference | Propagates under both switch settings |

The fixture registers relationship metadata with `PackagePart.CreateRelationship`.
An initial attempt to supply a synthetic `.rels` part did not expose its
relationships through the Package abstraction and was rejected by the operation
counters. The final counters require relationship and required-resource cases to
reach their selected target lookup in RPF. Failures use an actual missing runtime
dependency; the fixture does not manually throw reserved runtime exceptions.

The custom Package has a significant genuine-WPF oracle limitation: WPF loads
its valid page/document without requesting its relationship resource target.
The genuine cases explicitly assert that outcome and zero target lookups.
The synthetic `.rels` attempt also bypassed lookup in an exploratory run with document mode,
preloaded registration and the hash-verified schemas used by the existing
fixed-page materializer composition oracle. Those synthetic WPF cases therefore
do **not** establish relationship/required-resource failure parity. The RPF cases
exercise the user-approved guard contract directly.

Genuine WPF propagates GetStream NRE under both settings. WPF PageContent returns
null for the source-stream Dispose NRE by default and propagates it with opt-out;
DocumentReference propagates it under both settings. RPF deliberately propagates
Dispose failures under both settings, following the user's selected deterministic
stream-disposal policy.

For a single case, set `RPF_PACKAGE_BOUNDARY_SCENARIO` to a table scenario name
(`relationship`, `required-resource`, `getstream`, `dispose`, or the
`document-`-prefixed variants used by the runner) and set
`RPF_PACKAGE_BOUNDARY_OPTOUT` to `0` or `1`. Set
`RPF_PACKAGE_BOUNDARY_FLIP_SWITCH=1` to exercise switch caching. Then invoke the
built test DLL with `--minimum-expected-tests 1`. Only TUnit assertions are used.

Verification on Windows: both analyzer-enabled builds pass, all 18 RPF and all
18 genuine-WPF fresh-process cases pass. A separate RPF relationship-default
coverage run was inspected through Mtpunittestmcp and reaches `LoadValidatedPart`
without entering `MaterializeXml`, confirming failure during validation setup.
Linux execution is left to the platform verification pass; macOS execution and
Native AOT are not established by this fixture.
