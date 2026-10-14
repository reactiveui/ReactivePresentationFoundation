# Framework initialization allocation measurements

The value-notification implementation restores warm Panel child Add and Remove allocations to the earlier baseline while automatically initializing all 4,096 inserted children. Clear allocates 66.7% less than the first automatic implementation; it retains the cost of committing a coherent snapshot before callbacks. These are measured allocations from nine fresh processes on Linux with .NET 10.0.12, using one identical C# measurement definition.

The baseline contains the explicit initialization contracts and original collection behavior. The next phase adds automatic initialization, committed collection ownership, lazy Children storage and factory/dirty-layout repairs. The final phase preserves those behaviors and uses readonly transition values and direct leaf completion. Three processes were measured per phase. Every allocation in this table repeated exactly within its phase; figures are total allocated bytes for the stated interval.

| Interval | Explicit baseline | Automatic before allocation repair | Automatic value notifications |
| --- | ---: | ---: | ---: |
| Construct 4,096 Visuals | 3,866,624 | 3,899,392 | 3,899,392 |
| Construct 4,096 ContentControls | 10,387,456 | 10,452,992 | 10,452,992 |
| Add 4,096 children to preaccessed collections | 5,931,232 | 7,831,776 | 5,931,232 |
| Remove those 4,096 children | 248 | 753,912 | 248 |
| Clear 512 collections of eight siblings | 20,480 | 565,248 | 188,416 |
| Construct 4,096 cold Panels | 11,042,816 | 10,256,384 | 10,256,384 |
| First Children access on those cold Panels | 0 | 262,144 | 262,144 |
| Repeat 100,000 cached layout calls | 0 | 0 | 0 |

Visual construction adds eight allocated bytes per instance relative to baseline. ContentControl construction adds sixteen, including inherited Visual state and its own content revision. These are constructor allocation deltas with objects retained through the receipt, not a claimed reference-type sizeof or isolated heap-layout inspection. Cold Panel construction plus first Children access together allocate 128 fewer bytes per Panel; their intervals stay separate so lazy creation is not mistaken for cheaper insertion.

Every process observed coherent membership after insertion/removal/clear, stable cold collection identity and one actual MeasureOverride call across the cached-layout loop. Both automatic phases observed 4,096 initialized inserted children; the explicit baseline observed zero. The baseline Clear result does not implement the automatic phases' callback-after-structural-commit guarantee, so its lower allocation is not an equivalent-behavior result. Independent full Presentation runs passed 876/876 before and after the value optimization; those logs are retained separately from the allocation observations.

Elapsed time varied. For warm insertion, observed ranges were 48.03–52.23 ms (baseline), 51.94–53.37 ms (earlier automatic) and 47.83–66.26 ms (value notifications). Cached layout ranges were 5.18–5.76 ms, 11.07–12.39 ms and 10.58–11.49 ms respectively. All three raw elapsed samples for every interval remain in the [comparison receipt](validation/framework-initialization/allocation-comparison/comparison.json). These small process samples describe the observed variability; they do not establish a general timing ranking or speedup.

The [evidence index](validation/framework-initialization/allocation-comparison/README.md) includes all nine original JSON reports, actual strict logs, source/build identities, the exact C# definition, source snapshots and the baseline's seven generator-input supplements. These measurements cover the frozen pre-metadata source recorded there. Later metadata builds, a native visual sample and the remaining runtime matrix are separate evidence; this page does not claim their completion, Windows/macOS measurements, native rendering validation or Microsoft WPF equivalence.
