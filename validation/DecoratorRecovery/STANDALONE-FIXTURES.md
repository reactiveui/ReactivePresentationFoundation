# Legacy and lifetime callers

These callers use the [same generic runner](PortableHost/Program.cs) and fresh process with a 20 second limit described in the [validation guide](README.md). Each successful entry returns31. Caller DLLs are compiled once, frozen before execution, and reused unchanged. The final PF019 run passed all four entries; the two legacy entries also passed on the pristine ecf9 closure.

## Old RPF binary compatibility

[LegacyRpfFixture](LegacyRpfFixture/PublicCalls.cs) was compiled only against the guarded pristine ecf9 product closure. Its frozen DLL hash is `5667e503fc616a229ebbce15d6569fcb98733ea54807f1302b2c655a08a67076`. Actual MemberRef metadata retains `Border.get_Child`, `Border.set_Child`, and protected `Border.MeasureCore`/`ArrangeCore` base calls, with no Decorator TypeRef. Both methods returned 31 before and after the new base-class implementation.

To reproduce compilation, supply an absolute pristine reference directory containing the five explicitly named product DLLs; never substitute candidate products:

```sh
dotnet build validation/DecoratorRecovery/LegacyRpfFixture/LegacyRpfFixture.csproj \
  -c Release -m:1 -p:UseSharedCompilation=false \
  -p:ReferenceDirectory="$pristineReferenceDirectory" -warnaserror
```

Retain the actual resolved paths and hashes and freeze the first outputs. Copy those same outputs beside each separate coherent runtime. Use entry type `DecoratorLegacyRpfFixture.Entry` with `ProbeLegacyBorderChildMemberRefs` and `ProbeLegacyCoreBaseDispatch`. Recompiling against the new product would not prove that these old MemberRefs still resolve.

## Bounded lifetime observations

[LifetimeFixture](LifetimeFixture/PublicCalls.cs) compiled against genuine Microsoft 10.0.13 WPF reference assemblies, zero warnings/errors, with 206 actual reference hashes retained. Its first successful DLL hash is `e4db6eb8251a3b02ea2750b726228bbf00603740007480a2e814b1c0b13d9d63`; it has no RPF AssemblyRefs.

```sh
dotnet build validation/DecoratorRecovery/LifetimeFixture/LifetimeFixture.csproj \
  -c Release -m:1 -p:UseSharedCompilation=false \
  -p:WindowsDesktopAppRefPackageVersion=10.0.13 -warnaserror
```

Freeze its first successful outputs before copying them into the coherent runtime. Use entry type `DecoratorLifetimeFixture.Entry` and these methods:

| Entry | Actual final observation |
| --- | --- |
| `ProbeRetiredContentWithLiveOwner` | Committed removal; retired child released while its owner remained live through GC.KeepAlive; marker 31 |
| `ProbeThrowingNotificationReleasesWholeOwnerGraph` | Committed ownership and exact one-shot coercion failure; both weak owner and child released; marker 31 |

The exceptional setup logically prepares the child before visual insertion and materializes an inheritable dependency property through canonical CoerceValue. Its one-shot coercion callback then throws during the ordinary physical notification path. The source requires the actual first exception identity, consumed failure, and committed slot/parent state before observing weak release. NoInlining producer methods return weak references without retaining the retired targets. The standalone collection loop performs at most eight GC/finalizer/GC attempts; these actual releases do not establish universal collection timing or ALC unload behavior. No forced collection or suppression was added to TUnit.

For every final invocation, the runner observed the exact private PF path/hash during the call, recorded zero observer failures, and verified unchanged caller bytes. The complete 39 file final runtime inventory remained unchanged. These are genuine-reference caller executions on RPF, not executions of Microsoft WPF, native UI checks, or performance comparisons. Raw first compiler diagnostics and the assertion-preserving helper correction are retained with the local receipts under `artifacts/parity-recovery/decorator-standalone-fixtures`; final results are under `artifacts/parity-recovery/decorator-final-replay`.
