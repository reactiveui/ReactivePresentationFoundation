# Decorator compatibility validation

The [genuine caller](ReferenceFixture/PublicCalls.cs) compiles against Microsoft WPF reference assemblies, then runs unchanged through the real RPF compatibility host. It checks ordinary nullable-enabled `Child` overrides, canonical base/interface shape, virtual markup assignment and null clearing, Border layout override return values, and same-owner logical preparation. These are bounded RPF compatibility checks; they do not execute Microsoft WPF or establish native callback timing.

The first DLL is frozen as `f70dbee5ff5e1074b351241d7a87f6429f007a01237334771f38faab28c0e37a`. The exact same binary produced these results:

| Product closure | Actual result |
| --- | --- |
| Pristine `ecf9ba66261b552d4f2e07d1b33cb1a7c96f7315` | Four missing-Decorator `TypeLoadException` results; Border returned-size check invoked and returned 1 |
| Reconstructed final PF019 | All five methods returned 31 |

The final PF DLL hash is `8edd83a53940ef7fdd4160b2707998a3d04430b291297a04232e7c865fa3a75a`. Its selected Decorator declarations, Border constructor/layout overrides, attribute payloads, enum constants and oblivious Child annotations match the pinned Microsoft 10.0.13 public reference metadata. This selected projection does not claim complete Border or WPF parity. [Standalone callers](STANDALONE-FIXTURES.md) separately cover old RPF MemberRefs and bounded weak release.

## Build and freeze

Use the SDK pinned by the repository's `global.json`. From the repository root:

```sh
dotnet build validation/DecoratorRecovery/ReferenceFixture/DecoratorRecoveryFixture.csproj \
  -c Release -m:1 -p:UseSharedCompilation=false \
  -p:WindowsDesktopAppRefPackageVersion=10.0.13 -warnaserror
```

Retain the actual resolved reference paths and hashes; the recorded build used `Microsoft.WindowsDesktop.App.Ref/10.0.13` for all four WPF reference assemblies and 206 reference files overall. Freeze the first successful DLL, deps JSON, PDB and input source hashes before any replay. No RPF implementation reference belongs in this genuine project.

Build the chosen coherent RPF products and Compatibility first. Then compile the [small runner](PortableHost/Program.cs) without rebuilding its project references:

```sh
dotnet build validation/DecoratorRecovery/PortableHost/DecoratorRecovery.PortableHost.csproj \
  -c Release -m:1 -p:UseSharedCompilation=false \
  -p:BuildProjectReferences=false -p:CopyLocalRuntimeTargetAssets=false -warnaserror
```

For each phase, make a separate runtime snapshot containing that runner's outputs, all seven coherent RPF product DLLs (`RPF.Core`, `RPF.WindowsBase`, `System.Xaml`, `PresentationCore`, `PresentationFramework`, `WindowsBase` facade, and `RPF.Wpf.Compatibility`), their selected package dependencies, and copies of the unchanged fixture outputs. The pristine baseline must use its own freshly compiled facade and Compatibility. Hash the complete runtime file set before and after execution. Keep the actor and runner DLLs unchanged between phases.

## Run one entry

Set `runtime` to an absolute coherent snapshot path and `output` to a NEW evidence directory. Each method must run in a fresh bounded process:

```sh
timeout --signal=TERM --kill-after=2s 20s \
  dotnet "$runtime/DecoratorRecovery.PortableHost.dll" \
  "$runtime/DecoratorRecoveryFixture.dll" DecoratorRecoveryFixture.Entry \
  ProbeCanonicalShape "$output"
```

The five entry names are `ProbeStrictOrdinaryOverride`, `ProbeCanonicalShape`, `ProbeVirtualMarkupAndNullClear`, `ProbeCanonicalBorderReturnedSize` and `ProbeSameOwnerLogicalPreparation`.

Exit 0 requires marker 31, unchanged fixture bytes, no load-observer failure, and a during-invocation nondefault-context PresentationFramework load from the exact expected snapshot path/hash. `observation.json` records the actual result and exception chain using CreateNew; `postRunActors` is a separate diagnostic inventory. The runner subscribes its AssemblyLoad observer before its NoInlining call to the real `WpfCompatibilityHost.Run`, then unsubscribes in finally. It retains copied strings/hashes rather than Assembly/ALC references.

An optional fifth argument selects the required private assembly for a foundation-only fixture, for example `System.Xaml` for constructor metadata. Allowed names are `PresentationFramework`, `PresentationCore`, `System.Xaml`, `WindowsBase`, `RPF.WindowsBase` and `RPF.Core`. The four-argument form still requires PresentationFramework. Every selected owner must actually load during invocation from the exact expected private path/hash; the runner does not load unused families to satisfy this check. `actualPrivateFramework` remains a separate truthful observation, so it can be false in a successful System.Xaml-only run. All six coherent product families must still be staged, and external review must check every family that loads.

Fresh final execution used nine separate bounded processes across these five and the four standalone entries. All returned 31; all 39 runtime files and all actor bytes remained unchanged. Local reproducibility receipts are under `artifacts/parity-recovery/decorator-final-replay`; selected publication evidence is maintained centrally. No raster, native UI, timing or full runtime-parity claim follows from these callers.
