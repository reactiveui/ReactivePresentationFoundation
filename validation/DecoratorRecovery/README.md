# Decorator compatibility validation

The [genuine caller](ReferenceFixture/PublicCalls.cs) compiles against Microsoft WPF reference assemblies, then runs unchanged through the real RPF compatibility host. It checks ordinary nullable-enabled `Child` overrides, canonical base/interface shape, virtual markup assignment and null clearing, Border layout override return values, and same-owner logical preparation. These are bounded RPF compatibility checks; they do not execute Microsoft WPF or establish native callback timing.

The first DLL is frozen as `f70dbee5ff5e1074b351241d7a87f6429f007a01237334771f38faab28c0e37a`. The exact same binary produced these results:

| Product closure | Actual result |
| --- | --- |
| Pristine `ecf9ba66261b552d4f2e07d1b33cb1a7c96f7315` | Four missing-Decorator `TypeLoadException` results; Border returned-size check invoked and returned 1 |
| Reconstructed final PF019 | All five methods returned 31 |

The final PF DLL hash is `8edd83a53940ef7fdd4160b2707998a3d04430b291297a04232e7c865fa3a75a`. Its selected Decorator declarations, Border constructor/layout overrides, attribute payloads, enum constants and oblivious Child annotations match the pinned Microsoft 10.0.13 public reference metadata. This selected projection does not claim complete Border or WPF parity. [Standalone callers](STANDALONE-FIXTURES.md) separately cover old RPF MemberRefs and bounded weak release.

## Child assignment and owner initialization

In native WPF 11.0.0, assigning the first child raises the owner's `Initialized` event with `Child` already set and with neither parent link committed. Assigning null to an empty slot leaves the owner uninitialized. An open `BeginInit` batch defers the owner's event until `EndInit`. RPF matches those observations for ordinary assignments. [WPF Decorator implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Decorator.cs)

The two implementations still differ when assignment fails or runs inside a callback.

| Scenario | Native WPF 11.0.0 | RPF |
| --- | --- | --- |
| Assign an occupied child | Initializes a fresh owner, then throws with the occupied child in its slot. Any previous child has already been detached. | Rejects the assignment before the owner callback and preserves the existing slot and parent links. |
| The owner's initialization handler throws | Retains the proposed child in the slot without its parent links. Reassigning that same child leaves the links unset. | Propagates the handler's exception and allows the proposed child to be assigned again. |
| The owner's initialization handler assigns a different child | Keeps the new slot while both children report the decorator as their logical and visual parent. | Keeps the new slot and links only the replacement child. |
| The child's initialization handler assigns a replacement | The handler runs after logical attachment and before visual attachment. The original child can retain a visual parent after replacement. | The handler observes both parent links. The superseded child loses both links. |

Native WPF also completes the owner-handler replacement on `AdornerDecorator` with the replacement in the slot and one topmost adorner layer. RPF preserves that layer order and still leaves the superseded child detached. Reassigning the same proposal in the owner callback defers layer attachment until the outer assignment completes. [WPF AdornerDecorator implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/AdornerDecorator.cs)

Both implementations expose the first proposed `Child` through `BulletDecorator`'s declared child enumeration during the owner event. The separate `Bullet` setter initializes a fresh decorator in native WPF. RPF still attaches a bullet visually without initiating that owner event. [WPF BulletDecorator implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/BulletDecorator.cs)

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
