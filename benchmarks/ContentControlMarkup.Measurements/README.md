# Content control markup allocation observer

This standalone C# utility compares existing ContentControl/UserControl content operations with optional IAddChild and protected virtual dispatch. It references prebuilt products and does not build them. Local Directory.Build files isolate it from repository analyzer/package policy; warnings-as-errors compilation is required, but repository-specific analyzer compliance is not claimed.

`ReferenceDirectory` defaults to `src/RPF.PresentationFramework/bin/Release/net10.0`. Supply a complete runtime directory containing the five portable products and their package dependencies at execution. A built Presentation test consumer directory is convenient. For example, after building products:

```bash
dotnet run --project benchmarks/ContentControlMarkup.Measurements -c Release \
  -- "$PWD/tests/RPF.Presentation.Tests/bin/Release/net10.0" content-object-set-clear
```

For paired evidence, build once against the baseline products, freeze the DLL/deps.json/runtimeconfig.json and source, then execute that exact actor in fresh processes against two separately guarded runtime directories:

```bash
dotnet build benchmarks/ContentControlMarkup.Measurements -c Release -m:1 \
  -p:UseSharedCompilation=false -p:ReferenceDirectory=/absolute/baseline-runtime
actor="$PWD/benchmarks/ContentControlMarkup.Measurements/bin/Release/net10.0/ContentControlMarkup.Measurements.dll"
DOTNET_GCHeapHardLimit=0x20000000 dotnet "$actor" /absolute/baseline-runtime content-object-set-clear
DOTNET_GCHeapHardLimit=0x20000000 dotnet "$actor" /absolute/candidate-runtime content-object-set-clear
```

Do not run dotnet run separately for the two phases because it can rebuild the actor. No implementation DLLs are included in this benchmark source.

Common cases, available in both old and new products:

- `content-construction`, `user-construction`
- `content-object-set-clear`, `user-object-set-clear`
- `content-string-set-clear`, `user-string-set-clear`
- `content-object-replacement`, `user-object-replacement`
- `content-warm-read`, `user-warm-read`

Optional cases explicitly report measured=false when ContentControl lacks IAddChild:

- `markup-child-object-add-clear`
- `markup-text-add-clear`
- `virtual-child-object-add-clear`
- `virtual-text-add-clear`

IAddChild itself already exists in the baseline. Optional setup discovers the new protected hooks and emits a derived class with counted overrides calling the actual base implementations. Factory compilation and reflection are outside measurement. Measured operations call the real interface, virtual overrides, base content mutation, and normal Content getter; they never use MethodInfo.Invoke or argument arrays. The text override must dispatch through the child override. Final counters verify every warmup/measured dispatch, alongside exact payload identity and cleared Content. The observer has no static MemberRef to a protected hook absent from the baseline.

Every allocation case warms 128 operations, then measures 4096 operations on the owning thread. Strings, object payloads, delegates, dynamic types, and factories are created before measurement. Set/clear cases assign a nonnull payload, read it, then assign null; replacement performs two distinct assignments. These operations do not measure layout/text visual creation or object.ToString. Constructor rows measure warmed construction, not first-ever type initialization.

`foreign-thread` separately attempts actual property mutation plus available exact/derived interface methods on prepopulated owners. It requires InvalidOperationException, unchanged content identity, and no derived-hook dispatch. `allocation-gc-positive-control` creates one 65536-byte array per operation in one escaping sink and requires positive allocation plus an actual gen0 collection; it retains one array and never forces collection.

JSON contains allocation/GC counts, elapsed diagnostic ticks, owner thread, content coherence, and virtual-dispatch counters. Allocation observations describe these bounded workloads. Parallel builds can affect timing; no CPU ranking or native WPF performance is claimed. Logical adoption and native text/null policies require separate functional evidence.

## Recorded allocation observations

The first observer build passed with zero warnings/errors under the standalone policy. Its frozen DLL SHA256 is `9ff09859121aa655f465c9d0d6f17fbbe136b63fee0a2a45ffb4e4ee2f3fb8f4`; that exact actor ran both phases. Baseline products match published 34259a4. The candidate changes only PresentationCore (`9c5cc7a3…`) and PresentationFramework (`88cb8389…`) among 13 guarded runtime files. Runtime heap cap was 512MiB.

| Common operation (both control types) | Baseline B/op | Candidate B/op |
|---|---:|---:|
| Warmed construction | 1832 | 1832 |
| Object set/read/null pair | 0 | 0 |
| String set/read/null pair | 0 | 0 |
| Two object replacements and read | 0 | 0 |
| Warmed Content read | 0 | 0 |

All ten common rows were coherent with zero collections. The four optional interface/virtual cases were unavailable on the baseline; each measured 0B/op on the candidate with coherent real content mutation. Derived child calls counted 8448 child overrides; derived text calls counted 8448 child and 4224 text overrides, including warmup. Candidate foreign-thread property/interface/virtual attempts all rejected access without changing content or entering overrides. The allocation/GC control measured 65560B/op, six gen0 and one gen1 collections in each phase.

Each phase ran 16 fresh processes, including explicit availability reports. Source, actor, products, and complete runtime guards passed. No allocation regression appeared in these common cases. These observations do not rank CPU performance or establish full ContentControl logical ownership. Raw receipts and comparison JSON are under `artifacts/parity-recovery/contentcontrol-markup-observer`.
