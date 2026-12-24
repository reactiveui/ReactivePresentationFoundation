# Repository agent instructions

## Goal

Reach full WPF 11.0.0 public API parity in RPF, working on Windows, Linux and macOS.

## Work tracking

- [docs/missing-api-by-assembly.md](docs/missing-api-by-assembly.md) is the single list of work. It lists the WPF types RPF does not have, with their missing member counts.
- Pick the next entry from that list and implement it. Do not claim, lock, reserve, or hand off tasks. No coordination files, tokens, leases, or queues are used.
- When a type is complete (implemented, matches WPF, tests pass), remove its entry and recompute the table totals in the same commit.
- The "Work status of the remaining entries" section of that file splits the entries into open code work, needs a Windows or macOS host, awaiting verification only, and owner decision. When an entry's state changes, move its name to the matching list and recompute that table in the same commit. The open code work column is the progress figure.
- Do not reduce API totals for tests alone.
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
  paths that cannot be removed without breaking a contract or causing a large measured slowdown, state the allocated
  type, size or rate, call chain, alternatives tried, and reason in the pull request. Include allocations from
  binding or event wiring when they remain.
- **Report the result in the pull request, not in the repository.** State the workload, platform, runtimes, timing
  with error bounds, allocation findings, and measurement limits in the pull request. Do not add result files,
  measurement tables or evidence pages to the repository. Keep raw traces, snapshots, and one-off tools outside the
  repo. Never claim a win, regression, or zero allocations from an unresolved measurement.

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
- Keep a parity harness or an oracle under `validation/` only while it is in use. Do not add records of validation runs, result tables or evidence pages to the repository. Keep logs and captures under the ignored `artifacts/` folder.

## Documentation

- The repository keeps no evidence. Do not add test counts, pass or fail records, dates of runs, benchmark results or validation records to any Markdown file. Report them in the pull request.
- The one exception is `docs/performance.md`, the published comparison of RPF with WPF and other frameworks. It states each figure with its workload, platform and limits. The short table in the main README repeats figures from that page only.
- `docs/` has one page per feature and per control, grouped by area. Each folder's landing page is `README.md`. When you add or change a feature, update its page in the same commit.
- Write for a newcomer first and put advanced material further down the page. Assume the reader uses the packaged `ReactiveUI.RPF.Sdk`. The repository keeps no contributor pages; [reactiveui.net/contribute](https://www.reactiveui.net/contribute/) covers building, testing and pull requests.
- State a limit as a plain fact on the feature's page. Use plain US English and short sentences.
- Explain a core concept once. `docs/core-concepts.md` defines the terms every RPF and WPF application uses, such as XAML, dependency property, data binding, observable and backend. Do not define them again on other pages. Define a term that belongs to one area on that area's main page and link to it from the others. Define a term that belongs to one page on that page.
- Give every teaching page the same frame: the title, a breadcrumb line, an "In one line" sentence, the smallest working example, tasks, then advanced material and "See also".
- Serve two readers on every teaching page. Keep the top easy for a newcomer. Put the depth an experienced developer needs under a `## Go deeper` heading above "See also": how it works, every option with its default, exceptions and edge cases, threading, performance, extension points, differences from WPF and the source files. Write that section from the source.
- `docs/getting-started/project-options.md` lists every SDK property, item, run-time switch and environment variable. When you add or change one, update that page and the short table in the main README.
- Give a picture one idea, one reading direction (top to bottom) and at most one highlighted item. Label every arrow that leaves a decision. Use a generated image for what the user sees on screen and a Mermaid diagram for steps, decisions and structure. Keep the shared colors: pale fills `#DCE9FF`, `#E3F2E8` and `#F3E5F5`, accents `#3A7BFF` and `#7A3DFF`, text `#1B1F27`. Copy the Mermaid theme line from `docs/core-concepts.md`.
- Give every box one bold key phrase at its start, and no other bold.
- In the reference, state beside each member the exceptions it throws and, for a dependency property, its default value.
- Mark a rule with a Note box, a better choice with a Tip box, a trap with a Warning box that starts "Watch out", and a limit with an Important box that starts "Limit".
- `docs/reference/` lists every public type. When you add or change a public type, add or update its row.

## Platforms

- Target Windows, Linux and macOS.
- Verify on Linux and Windows. macOS targets must compile where a macOS host or workload is available. State in the commit message which platforms were verified and which were not.
- Do not use GitHub Actions for local verification.
- Do not claim parity or Native AOT support for an area until its inventory entries are removed and its tests pass on the verified platforms.

## Commits and pull requests

- Commit to `main` until full WPF parity is reached.
- Use Conventional Commits for commit messages and pull request titles: https://www.conventionalcommits.org/en/v1.0.0/
- One commit per batch: code, tests, and the updated inventory doc together.
- Attribute work to the maintainer who makes it: commit author and committer are that maintainer's own git identity, never `Claude` or `noreply@anthropic.com`. Add no Claude co-author or "Generated with" lines to commits, pull requests or docs.

## Tools

- Use skills and MCP servers when a task clearly needs them.
- Use sub-agents only for independent pieces of work. Do not use them to coordinate or reserve work.
- Treat memory and build caches as hints. Verify against the current source before relying on them.
