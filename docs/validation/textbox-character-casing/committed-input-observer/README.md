# Actual CharacterCasing committed-input observations

Three final fresh Linux x64 .NET 10.0.12 processes ran sequentially after the root confirmed all workers had stopped compiler/runtime work. Their recorded interval is 2026-10-15 00:33:28.753–00:33:29.678 UTC. The actual runtime came from the strict combined root build on `c712187e519cff20ce48bfb41cf167a37bc38f3a` plus the reviewed CharacterCasing, BCL literal and ordering overlays. Final parser source SHA-256 is `352ccdf07539392721e8ba8dbbfb720d0c281625e4e796a1ef0333d05973375c`. Existing lazy dependency storage is inherited from that base.

The [portable C# observer](../../../../benchmarks/RPF.CharacterCasing.Benchmarks/README.md) uses ordinary actual runtime references. Every operation performs a bounded programmatic reset, selection replacement, fresh committed TextInput event, actual routed dispatch and public-result/owner-thread assertions. Input is `Abg`, reset is `seed`, MaxLength=8, culture is invariant. Expected outcomes are independently specified as Abg / abg / ABG. No implementation or private field is mirrored.

Each process excludes 256 warmup operations per mode, then records five rounds of 1000 operations per mode. The final summary therefore covers 15 rounds and 15,000 operations per mode. All three processes exited successfully, and each passed unchanged source/tool/runtime SHA-256/MVID guards before/after execution. Original runtime bytes and loaded ordinary reference copies match exactly. The raw JSON retains every guarded identity and every measured byte/tick count.

| Mode | Current-thread managed bytes/operation, median (range) | Whole-operation wall-clock microseconds, median (range) |
| --- | --- | --- |
| Normal | 480 (480–480) | 7.228 (6.891–8.218) |
| Lower | 512 (512–518.32) | 7.448 (7.157–33.176) |
| Upper | 512 (512–512) | 7.065 (6.824–7.381) |

The complete operation allocates in all three modes. The conversion modes' median is 32 bytes above Normal for this three-character payload, while the Lower measurements also contain higher-allocation rounds. No outlier was dropped. These modes perform different required semantic work, and elapsed distributions vary; this is a descriptive path observation, not a speed ranking or isolated converter measurement. Wall-clock elapsed is not CPU time.

The scope includes programmatic resets, property notifications, selection, new event payload allocation, input dispatch and result checks. It excludes control creation, warmup, hashing, output, native memory and other-thread allocation. No forced GC, performance threshold, native WPF/Windows/macOS execution, physical keyboard, IME/clipboard, SDK publication, general culture/string performance or zero-total-allocation claim is made.

`final-v2/` holds the three complete raw JSON observations, process logs, start/completion timestamps and exact numerical `summary.json`; only these observations contribute to the table. Empty process logs reflect quiet successful execution. `strict-standalone-build.log` records zero warnings/errors with warnings-as-errors, XML documentation and standard enabled .NET analyzers. Repository-private analyzer packages were not run on this standalone observer source.

`earlier-excluded-attempt/` preserves the original three process receipts unchanged. Another worker subsequently disclosed that a compiler may have overlapped that first interval. Its timing therefore has no quiescent claim and none of its rows contributes to the final table/summary, even though those original public-result and identity guards also passed.
