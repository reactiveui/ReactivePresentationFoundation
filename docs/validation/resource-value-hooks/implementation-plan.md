# Resource-value hook operational follow-up

Parent d486c181b012e2cb2a14817311fa28ce854977dc. Public-only WPF reference metadata defines protected virtual newslot void OnGettingValue(object key, ref object value, out bool canCache). No Microsoft implementation/runtime execution is used.

The common dictionary lookup will invoke the winning local owner's override outside its lock. Base preserves raw input and permits caching. Misses, existence-only ContainsKey and raw snapshots will not invoke it. Transformed values are not written back to dictionary storage. Those invocation/default/cache choices are explicit RPF policies pending native verification.

Internal cache permission flows through ancestor/application lookup and all existing FE resource consumers: implicit style, template DynamicResource and local DynamicResource. All phases complete before combining permission with the current completion/mutation fence. False permission leaves the existing resolution flag dirty for the next read/layout; no extra field/map, immediate settle pass or observer allocation is introduced.

The unchanged genuine-reference actor 152a4baa3cc6ab0e6c7408a0ef7e8bc5b1db07940d5084be79a8ed58e4a870c0 is replayed on the actual final-007 closure before edits. Its original pre-unseal TypeLoad outcome is historical, separate from the current unsealed marker-1/no-dispatch baseline.

A single genuine-reference C# observer will measure raw local/deep merged lookup and warm DynamicResource reads on old/new closures, with typed operations inside timed loops and GC.GetAllocatedBytesForCurrentThread. Hook-specific scenarios are unsupported on the baseline, not zero-cost improvements. Fixed warmup/iterations/checksum and source/binary hashes preserve observer identity. Timings are local observations, not native WPF comparisons.

Tests will cover transformed/ref inputs, winning merged owner, raw existence/snapshots/misses, cacheable/volatile direct and actual FE dynamic/template/implicit-style consumers, later expressions, callback exception/reentry/mutation and thread/lifetime behavior. Existing callback publication fences remain authoritative.
