# API extensibility validation

Parent: `b85db399b36ab25a2e4d3c572b6d93bcbcd8663b`. The section began after a serialized fast-forward pull of main. Existing producer assemblies, source, compiler and executable callers were frozen before product changes.

The [user guide](../../api-extensibility.md) describes the supported change and the remaining API gaps. This record distinguishes declaration evidence, unchanged WPF-compiled callers, portable source tests, allocation measurements and visual checks.

## Product scope

Twenty public classes lose a sealing restriction absent from WPF. Both partial declarations of DrawingContext and DrawingVisual are updated. ResourceDictionary's deep traversal set uses reference equality, matching its inline ancestor path. DrawingContext's real disposal path permits derived cleanup while preserving once-only recording completion. FontFamily removes its noncanonical self-IEquatable interface and typed equality overload to preserve WPF source overload resolution and virtual equality dispatch. No instance fields, constructor or base-class changes are part of this feature.

An unchanged precompiled **RPF-only** caller to the removed FontFamily typed signature is retained separately from genuine WPF callers. That extra signature's removal is a deliberate compatibility break requiring those callers to rebuild; it must not be reported as a genuine WPF regression.

The compiler remains the previously frozen `64859ba6195125b12391a35240fc2fe17155a2a406d08c12a6511c9fa0438872` product. Its source is unchanged. The exact previously removed `[Arguments("ResourceDictionary", true)]` SDK test row is restored.

## Final results

All three changed runtime producers build with zero warnings/errors. Current managed execution passes **2,169 tests with zero failures/skips**: Presentation 1,439, SDK 390, WindowsBase 137, Skia 159, binary compatibility 10 and Core 34. The preserved earlier SDK actor separately passes all 384 cases against the same runtime. Fresh Presentation/SDK actors and replayed unchanged actors are distinguished in their evidence groups; final process exits are observed as zero.

The same genuine WPF-compiled eight derived-type probes, two ordinary/derived dictionary checks and two generated dictionary checks all pass. The declaration audit's twenty restrictive sealing rows become zero across 254 matched classes, and an independent final gate also passes.

All seventeen dictionary/font/drawing allocation and lifetime observations pass. Measured ordinary dictionary construction remains 256 B/op, warmed dictionary operations 0 B/op, FontFamily construction 24 B/op, font equality 0 B/op, empty drawing commit/disposal 480 B/op and retained rectangle commit/replay 1,744 B/op. Newly enabled derived dictionary construction measures 256 B/op. No CPU ranking or native WPF performance claim follows from these allocation checks.

All four portable consumer actors and both genuine WPF Page/BAML builds pass. Actual theme updates change 1,436/1,792 border pixels, preserve independent instances and restore the palette. Seven previous captures remain byte-identical; native Linux startup and once-only shutdown pass.

## Evidence groups

- [Declaration audit](audit/README.md): actual producer/reference identities, the 254-class intersection, all twenty restrictions and constructor classifications, final gate baseline, and independent gate acceptance/rejection cases. The tool reads declaration metadata, not Microsoft implementation bodies.
- [Compatibility and managed tests](compatibility/README.md): frozen genuine-reference callers, actual old failures and candidate execution, generated dictionary instances/factories, strict product/test builds and full impacted suites.
- [Unchanged managed actor replay](managed/README.md): 340 WindowsBase, Skia, binary-compatibility and Core cases executed against the final runtime, plus the root's independent declaration-delta review.
- [Allocation and lifetime measurements](allocations/README.md): unchanged before/after actors, fixed work, allocated-byte observations, actual weak-lifetime checks and explicit unsupported baseline cases.
- [Sample and dashboard](consumers/README.md): the same shared classed dictionary compiled as genuine WPF pages and portable pages, real DynamicResource updates, independent instances, focused raster changes and native Linux shutdown.

Strict failures and corrections remain visible. The first unseal build exposed DrawingContext disposal and FontFamily self-IEquatable analyzer errors. A disposal formatting diagnostic was corrected without disabling its rule. Independent review also caught the proposed typed-equality forwarder's derived-base-call recursion before publication; that proposal was removed, and a bounded recursion regression exercises the ordinary source pattern. None of those failed or unexecuted artifacts is substituted for final passing evidence.

## Limits

Execution is local Linux x64 with .NET 10.0.12 and the SDK pinned by global.json. Genuine Microsoft 10.0.13 reference compilation and Page/BAML generation also run on Linux; they do not execute Microsoft WPF. Native Windows and macOS behavior remains unverified here, and no GitHub Actions run is required for this change.

Unsealing does not implement missing constructors, abstract hierarchies, interfaces or override dispatch. The declaration audit retains those discrepancies; inherited equivalents and unresolved bases are distinguished. ResourceDictionary.OnGettingValue, FrameworkTemplate ancestry, Image's measure override dispatch and the documented precompiled BAML limitation remain separate work. No WebBrowser or Servo implementation is changed. The control inventory remains 185 entries: 53 Partial, 132 Missing and zero Complete.

`files.sha256` covers this publication's payload, including the nested evidence manifests. Executable and reference binaries remain in local artifacts and are identified by their recorded hashes rather than committed copies.
