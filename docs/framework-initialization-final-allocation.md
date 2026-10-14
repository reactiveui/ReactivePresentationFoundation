# Final framework initialization allocation measurements

Three additional fresh processes measured the final initialization source, including public metadata, the cached-layout early guard and the protected Visual callback repair. All eight allocation intervals exactly matched the earlier value-notification implementation. Each process observed all 4,096 inserted children initialized, coherent insertion, removal and clear membership, stable cold Children access, and one actual MeasureOverride call across 100,000 cached layout calls.

These results supplement the [earlier nine-run comparison](framework-initialization-allocation.md). Its raw records, source identities and pre-metadata scope remain unchanged. All twelve runs used the same C# measurement definition on Linux with .NET 10.0.12; three processes were observed per source phase.

| Interval | Explicit baseline | First automatic implementation | Earlier value notifications | Final source |
| --- | ---: | ---: | ---: | ---: |
| Construct 4,096 Visuals | 3,866,624 | 3,899,392 | 3,899,392 | 3,899,392 |
| Construct 4,096 ContentControls | 10,387,456 | 10,452,992 | 10,452,992 | 10,452,992 |
| Add 4,096 children to preaccessed collections | 5,931,232 | 7,831,776 | 5,931,232 | 5,931,232 |
| Remove those 4,096 children | 248 | 753,912 | 248 | 248 |
| Clear 512 collections of eight siblings | 20,480 | 565,248 | 188,416 | 188,416 |
| Construct 4,096 cold Panels | 11,042,816 | 10,256,384 | 10,256,384 | 10,256,384 |
| First Children access on those cold Panels | 0 | 262,144 | 262,144 | 262,144 |
| Repeat 100,000 cached layout calls | 0 | 0 | 0 | 0 |

Figures are total allocated bytes for each interval and repeated exactly within each phase. Final warm Add and Remove equal baseline allocations while delivering automatic initialization. Clear allocates 66.7% less than the first automatic implementation; its coherent callback transaction retains a snapshot cost absent from the original baseline. Constructor deltas remain eight allocated bytes per Visual and sixteen per ContentControl, with instances retained through the receipt. Cold Panel construction plus first Children access together allocate 128 fewer bytes per Panel. These are measured constructor allocation deltas, not shallow object sizes.

The final cached-layout samples were 7.877584, 6.948623 and 7.331409 ms, with zero allocated bytes. The earlier ranges were 5.18–5.76 ms for baseline, 11.07–12.39 ms for the first automatic implementation and 10.58–11.49 ms for the earlier value-notification source. Final warm insertion ranged from 49.13 to 53.45 ms. The [twelve-run receipt](validation/framework-initialization/allocation-final/comparison.json) retains every interval's samples. These separate, small batches describe observed variability; they do not establish a timing ranking, isolate a particular change's effect or demonstrate Microsoft WPF performance.

The final runtime snapshot recorded 25 output files and 460 source/configuration identities. Read-only post-batch checks matched those identities, all twelve reports' loaded modules and the complete earlier evidence package. Root reported all three final process exits as zero after stopping build servers and checking for active compilers; that batch statement is recorded separately from the benchmark-emitted timestamps. The [evidence index](validation/framework-initialization/allocation-final/README.md) preserves the original reports, build evidence, hash verification and exact source changes from the earlier optimized phase. No Windows/macOS measurement, native rendering result or complete FrameworkElement compatibility claim is made by this allocation comparison.
