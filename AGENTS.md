# Repository agent instructions

## Goal

Reach full WPF 11.0.0 public API parity in RPF, working on Windows, Linux and macOS.

## Work tracking

- [docs/missing-api-by-assembly.md](docs/missing-api-by-assembly.md) is the single list of work. It lists the WPF types RPF does not have, with their missing member counts.
- Pick the next entry from that list and implement it. Do not claim, lock, reserve, or hand off tasks. No coordination files, tokens, leases, or queues are used.
- When a type is complete (implemented, matches WPF, tests pass), remove its entry and recompute the table totals in the same commit.
- The "Work status of the remaining entries" section of that file splits the entries into open code work, needs a Windows or macOS host, awaiting verification only, and owner decision. When an entry's state changes, move its name to the matching list and recompute that table in the same commit. The open code work column is the progress figure.
- Keep the inventory verification progress current when relevant tests or native comparisons change the evidence.
  Record platforms and passing, failing and skipped coverage. Distinguish uncommitted candidates from committed
  behavior; do not reduce API totals for tests alone.
- Other agents may be working in the repo. Read the current file before editing it. Never revert changes you did not make. Stage only the files you changed.

## Implementation

- Match the WPF public API exactly: names, signatures, dependency properties and routed events. Extra RPF features must be additive and documented.
- Choose the implementation in this order:
  1. Native AOT-compatible C#.
  2. Standard C# where AOT-incompatible code is unavoidable.
  3. Rust only for operating-system interactions that C# cannot reach. Keep Rust behind a C# interface.
- Prefer composition over inheritance.
- Fix analyzer findings in code. Suppress one only when the WPF contract requires it, and give a justification. If unsure, ask the user.
- Avoid Python and Node.

## Performance requirements

Low execution time and low allocation are required. Preserve WPF behavior, public signatures, and dispatcher affinity.
Apply the implementation rules below to production code; tests may favor readability unless they measure performance.

### Benchmark and profile

- **Benchmark every change to executable behavior.** Add or extend a BenchmarkDotNet workload under `benchmarks/` for
  every feature. Cover the real entry point and representative input sizes. Use focused cases while iterating and run
  the affected suite for cross-cutting changes. Batch related filters into one invocation per pass.
- **Compare the unchanged baseline and the change in Release on `net10.0` and `net11.0`.** Establish the baseline
  before optimizing and rerun it alongside the change in the same session. Use the same machine, workloads, and GC
  settings, with sufficient warmup and iterations. Keep production work inside the measured operation. Report timing
  with error bounds and mark overlapping results inconclusive. A short smoke run, a failed run, or a run that measures
  no matching cases is not performance evidence.
- **Profile separately from timing.** Use EventPipe `CpuSampling` or dotTrace to find CPU costs. For the keep-or-revert
  decision, rerun the timed comparison with profilers off. Report sampled self and inclusive time when identifying a
  bottleneck.
- **Audit allocations with EventPipe `GcVerbose`.** Collect and inspect baseline and changed `.nettrace` files.
  Attribute sampled bytes and allocated types to the nearest RPF call site. Separate setup and harness costs from the
  operation; repeat the workload if too few events were sampled. Do not use `MemoryDiagnoser` for allocation audits.
  Thread-local allocation counters are regression checks, not a replacement for traces. Use dotMemory for retained
  heap, object lifetimes, and retention paths, not for timing or proving zero allocations.
- **Remove avoidable allocations.** Steady-state rendering and frame processing must allocate nothing. Check this
  with warmed-up TUnit allocation regression tests and trace the real workload. For an allocation outside those hot
  paths that cannot be removed without breaking a contract or causing a large measured slowdown, record the allocated
  type, size or rate, call chain, alternatives tried, and reason in the performance evidence. Include allocations from
  binding or event wiring when they remain.
- **Record the evidence.** Report the workload, platform, runtimes, timing with error bounds, allocation findings,
  and measurement limits. Keep raw traces, snapshots, and one-off tools outside the repo. Never claim a win,
  regression, or zero allocations from an unresolved measurement.

### Set up the profilers

- **Install the collectors as user-wide tools, not project dependencies.** Install
  [dotTrace from NuGet](https://www.nuget.org/packages/JetBrains.dotTrace.GlobalTools) with
  `dotnet tool install --global JetBrains.dotTrace.GlobalTools --allow-roll-forward`. For
  [dotMemory](https://www.jetbrains.com/help/dotmemory/Working_with_dotMemory_Command-Line_Profiler.html), download
  and extract the `JetBrains.dotMemory.Console.<rid>` NuGet package for your operating system and architecture.
  Keep its `tools/` files together and make the supplied launcher available on your user `PATH`. dotMemory is not
  a `dotnet tool` package.
- **Capture the actual workload.** Run dotTrace `start` or `attach` for CPU profiles, and dotMemory `start` or
  `get-snapshot` for heap snapshots. Use `dottrace help start` and `dotmemory help start` for collection options.
  Save output to the task's scratch directory outside the repo.

### Write allocation-conscious code

- **Skip work first.** Return early, avoid recomputing unchanged layout or render state, and reuse valid results.
  Measure before using SIMD or moving work to the GPU. Keep shared caches thread-safe and bounded; define ownership
  and invalidation. Do not put reusable mutable scratch state in a static field.
- **Use concrete storage and indexed loops.** Use arrays when the final count is known and pre-size lists,
  dictionaries, and sets when it is not. Use indexed `for` loops over arrays, spans, and lists. Use `foreach` when
  there is no indexer; do not copy a collection just to index it. Do not use LINQ or regular expressions in production
  code. Use a loop or a purpose-built scanner and preserve edge cases in tests.
- **Do not use frozen collections.** Use `Dictionary` or `HashSet`. Avoid immutable collection builders and
  interface-based enumeration on hot paths. Keep concrete collections internal when WPF exposes an interface or
  callers must not mutate the data. Use a single `TryGetValue`, `TryPop`, or `TryDequeue` rather than checking first.
  Use ordinal comparison for identifiers unless the contract requires different rules.
- **Avoid text conversions and copies.** Work over spans in parsing and formatting. Keep byte-oriented formats in
  UTF-8, use `u8` literals without copying, and keep WPF's string and UTF-16 contracts where required. Use span slices,
  cached `SearchValues<T>` for repeated searches, and `TryParse` or `TryFormat` where applicable. When building a
  string on a hot path, reuse existing helpers or use `string.Create` with a static callback to avoid intermediate
  strings.
- **Reuse transient buffers safely.** Use `ArrayPool<T>` for reusable large or variable-size scratch buffers and
  return rentals in `finally`. Slice to the portion in use instead of copying. Never `stackalloc` inside a loop;
  allocate small bounded scratch space once outside it. Pool only with explicit ownership and a measured benefit.
- **Avoid hidden work.** Use static helpers and non-capturing callbacks for stateless work. Reuse comparers and
  delegates rather than allocating them per call. Check existing RPF and BCL helpers before adding another scanner,
  buffer pool, or collection helper. Use source-generated logging where RPF uses `ILogger`, and check whether logging
  is enabled before evaluating expensive arguments. Keep benchmark and profiler dependencies out of production
  assemblies. Do not introduce reflection on hot paths.
- **Keep async work cheap and bounded.** Pass cancellation through and use real async I/O. Use cached completed tasks
  for no-op implementations and `ValueTask` only for RPF-owned hot APIs that usually complete synchronously and
  benefit measurably; consume it once. Use `ConfigureAwait(false)` only when no dispatcher or other context is needed.
  Stream large inputs and bound parallel work rather than starting one task per item.

## Tests

- Add tests for every new or changed behavior.
- Use TUnit, with TUnit assertions only.
- Before writing a parity harness or an oracle, read [validation/COHORTS.md](validation/COHORTS.md). Do not validate again what a cohort there already covers unless the code it covers changed. When a validation is complete, add its row to the catalog and delete the harness in the same commit; keep logs and captures under the ignored `artifacts/` folder.

## Platforms

- Target Windows, Linux and macOS.
- Verify on Linux and Windows. macOS targets must compile where a macOS host or workload is available. State in the commit message which platforms were verified and which were not.
- Do not use GitHub Actions for local verification.
- Do not claim parity or Native AOT support for an area until its inventory entries are removed and its tests pass on the verified platforms.

## Commits and pull requests

- Commit to `main` until full WPF parity is reached.
- Use Conventional Commits for commit messages and pull request titles: https://www.conventionalcommits.org/en/v1.0.0/
- One commit per batch: code, tests, and the updated inventory doc together.
- Attribute all work to ChrisPulman: commit author and committer are `Chris Pulman`, never `Claude` or `noreply@anthropic.com`. Add no Claude co-author or "Generated with" lines to commits, pull requests or docs.

## Tools

- Use skills and MCP servers when a task clearly needs them.
- Use sub-agents only for independent pieces of work. Do not use them to coordinate or reserve work.
- Treat memory and build caches as hints. Verify against the current source before relying on them.
