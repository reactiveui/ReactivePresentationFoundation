# Accepted local source inspection

Follow-up: [source306](../source306/README.md) adds passive certificates for direct
completed local-expression publications. The scope below records source305 itself.

This C# increment adds an internal, callback-free `TryReadAcceptedLocalValueSource`
path for properties that already retain a local `EffectiveValueEntry`. It reads
expression identity from that accepted entry, current/coercion flags from the
captured accepted storage, and animation presence from the cached animation hook.
Missing entries and nonlocal origins return false with cleared output. No public
WPF helper is exposed by this increment.

The bounded success contract deliberately does not classify raw dictionary slots.
In particular, ordinary completed binding transfers can retire their pending
accepted entry. Such properties remain unavailable until a later operation retains
an accepted local composition. Extending passive accepted-source tracking across
all transfers, lower layers and fallback is still required before implementing
`DependencyPropertyHelper.GetValueSource`. Template membership and dynamic value
definition provenance remain required for `IsTemplatedValueDynamic`.

## Validation (Windows, 2026-10-26)

The repository-pinned SDK `11.0.100-rc.3.26522.148` was absent from the default
installation. The official Windows x64 SDK archive was installed separately at
`C:/Temp/rpf-dotnet-11-rc3`; the existing .NET 10.0.13 runtime was copied into that
isolated root. Project SDK selection and target frameworks were not changed.

For each of `net10.0` and `net11.0`:

```text
dotnet build tests/RPF.WindowsBase.Tests/RPF.WindowsBase.Tests.csproj -c Release -f <TFM> --nologo
dotnet tests/RPF.WindowsBase.Tests/bin/Release/<TFM>/RPF.WindowsBase.Tests.dll --coverage --coverage-output-format cobertura --results-directory <results> --report-trx
```

Both final Release builds: zero warnings and errors. Both full WindowsBase TUnit
modules: **977 passed, zero failed, zero skipped**. The six new focused tests
passed separately on net10.0. Existing expression/current projection cases also
assert the new snapshot's local source and modifier flags.

Controls cover missing and nonlocal entries, pending binding getter inspection,
retained expression/current composition, metadata coercion, hidden lower styles,
rejected preparation and equal local replacement. Inspection does not increment
application getter/coercer/source getter counters. All assertions use TUnit.

The first build caught twelve test-source style diagnostics; these were fixed
without suppressions. The first focused run exposed two invalid fixture
assumptions: the rejecting getter prevented reaching coercion, and an ordinary
completed binding had retired its accepted entry. The fixture now rejects in the
coercer and explicitly retains a binding/current composition; it still checks the
initial pending expression inside the source getter. The completed binding gap
remains recorded above and is not represented as implemented.

MTP MCP file coverage inspection used
`C:/Temp/rpf-source305-wb10/08e6619f-61bb-4ea3-b6f0-66a987b776dd.cobertura.xml`.
The new method's raw report has line-rate 1 and branch-rate 1. The method lookup
tool did not locate it because the partial class is split into repeated class
entries; the file coverage tool returned the correct file. No new native WPF,
Linux or Native AOT certification is claimed. Source304's native modifier evidence
is unchanged.

Final logs and coverage remain under `C:/Temp/rpf-source305-*`. The implementation
does not evaluate a value, expression, coercer, comparer, or virtual theme lookup
to manufacture source identity.
