# Dashboard runtime report triage V3991

Status: **HOLD — no product or build-tool correction is justified by the retained evidence.**

This review uses exact current main `d04c3e04eb21254d8c0783d1b13585353d172528` and report commit `cd8a31ad7e7b63f0bbead3e15bc38c5e587b3cb6`. The report tests source `a0310310dbfdc1a265ad4ffa542c3eff9715d31e`. Review occurred in an isolated sparse worktree; the shared checkout and its untracked clipboard-access draft were read only.

## Current-main disposition

The three commits after the tested source add input-language event payloads, the `DisableDpiAwarenessAttribute` carrier, and the passive `HwndSourceParameters` contract. A path-scoped diff from `a0310310` through `d04c3e04` is empty for the clipboard implementation, dashboard probe, `RPF.slnx`, and the root build props/targets. Neither open finding is affected by current main.

| Finding | Disposition | Reason |
| --- | --- | --- |
| Windows dashboard `OpenClipboard` returns Win32 5 after 11 attempts | **HOLD for Windows replay.** | The report has no identified opener and no same-context control. Linux cannot reproduce or close a Win32 access-context failure. |
| Full Release build exceeds 2,400 seconds on Windows and 3,600 seconds on Linux | **HOLD for instrumented build replay.** | The retained report has no binlog, per-project/target timing, critical path, or resource trace. The terminating Linux `csc` 143 is timeout propagation, not a separate compiler defect. |

No C#, Rust, project, or tool source is changed by this packet. Consequently no new source-coverage claim applies.

## Windows clipboard audit

The present path already has the expected ownership and thread invariants:

- `DashboardApplicationProbe.Ready` queues `Run` through the window dispatcher, and `DashboardRichTextProbe` synchronously invokes Copy at lines 62–63. The generated application entry point is marked `STAThread` in `src/RPF.Xaml.Compiler/Compiler.cs:304`.
- `native/rpf-window/src/clipboard.rs:20-24` retains one owner per calling thread. Publication uses that thread-local owner at lines 122–125.
- `windows_api.rs:109-126` creates a predefined `STATIC` message-only HWND and reuses it. `OpenClipboard` receives that HWND at lines 129–138. Failed calls preserve the immediate Win32 error before sampling `GetOpenClipboardWindow`.
- `windows_transaction.rs:3-4,63-72` makes 11 attempts with ten requested 10 ms waits. It does not call `EmptyClipboard`, `SetClipboardData`, or `CloseClipboard` after open exhaustion.

The report therefore does not support a wrong-thread-owner, lost-last-error, partial-write, or leaked-close diagnosis. The all-zero `GetOpenClipboardWindow` observations are inconclusive because an opener can call `OpenClipboard(NULL)` and has no associated HWND to return. `GetClipboardOwner` identifies the owner of current clipboard contents, not the process holding the clipboard open. Changing this publisher to use a null HWND would also undermine the ownership required after `EmptyClipboard`; it is not a safe repair.

`OpenClipboard` itself has no STA message-pump prerequisite. The call already executes synchronously on the dispatcher STA. Pumping dispatcher messages inside the retry loop would introduce reentrancy into Copy, and a longer retry/backoff would only mask an unknown contention or access-context cause. Neither change is supported.

The shared untracked draft `scripts/DashboardClipboardAccessProbe.cs` is a useful diagnostic direction, not a correction. It performs one non-destructive `OpenClipboard(NULL)`/`CloseClipboard` control on the calling thread and records apartment, session, window-station, desktop, and thread-token state. Its own `validation/DashboardClipboardAccessParityV1364/README.md` says split-assembly coverage is pending. A null-HWND control also does not validate the production owner HWND, so it must be paired with an exact-owner control on Windows.

## Required Windows replay

Use a clean exact-SHA checkout and the unchanged fresh native, package, publish, and filtered dashboard workflow. Before Copy, on the same dispatcher invocation and without concurrent probes:

1. Record caller PID/TID, managed apartment, session, window-station name/visibility, thread desktop name, process/thread token state, integrity level, and the production owner HWND's `IsWindow` plus thread/process identity.
2. Run separate open/close-only controls with `OpenClipboard(NULL)` and with the exact production owner HWND. Never call `EmptyClipboard` or `SetClipboardData` in a control; call `CloseClipboard` only after a successful open.
3. For the production transaction, retain every immediate Win32 result, immediately sampled opener identity, actual monotonic timestamp, requested delay, owner HWND identity, and close result. Sampling remains observational and racy.
4. If a non-null opener appears, map its PID at capture time and obtain an Open/Close trace before assigning causality. If opener samples remain null, trace `OpenClipboard`/`CloseClipboard` calls in the dashboard process and the affected interactive session; do not infer that the clipboard was free and do not terminate unrelated software.
5. Compare the same build under the affected automation desktop and an interactive desktop while preserving user, session, integrity, package hashes, and source SHA. A context difference is evidence; an isolated interactive pass does not erase the automation failure.

Acceptance requires the unchanged dashboard assertion to pass 1/1, the application to emit all expected report fields and exit normally, and the fresh package/publish provenance checks to pass. A diagnostic preflight pass alone does not close the incident.

Relevant public contracts: [OpenClipboard](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-openclipboard), [EmptyClipboard](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-emptyclipboard), [GetOpenClipboardWindow](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-getopenclipboardwindow), and [GetClipboardOwner](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-getclipboardowner).

## Full-build scheduling audit

The solution lists 55 projects: 34 product projects, 18 test/sample projects, two benchmarks, and one build-tool project. Source and test directory props expand most of them across `net8.0`, `net9.0`, `net10.0`, and `net11.0`; Windows additionally gives `RPF.Reactive` eight runtime/windows target frameworks.

The solution and root build props/targets are byte-for-byte unchanged between the last cited passing source `b7d53933` and tested source `a0310310`. Only one in-solution project file changed in that interval (`RPF.WindowsBase.csproj`, adding one linked compile item); other in-solution deltas are small source, resource, and test additions. The report itself records a Windows pass at `b7d53933` in 1,756.282 seconds, then Windows timeouts, and later timeouts on both hosts. That sequence establishes variability but not a permanent source regression.

Two existing graph features are plausible measurement targets rather than diagnosed defects:

- `Directory.Build.targets:69-78` runs a nested file-based `dotnet` generator for six projects. With four target frameworks this can produce up to 24 separate generator invocations and isolated artifact directories.
- `Directory.Build.targets:22-30` can invoke a nested MSBuild for the runtime-identity task when its assembly is absent. Parallel first-use behavior and contention must be read from a binlog before changing this bootstrap.

Replay the exact `-m:2 --disable-build-servers` command with a binary log (`-bl:...;ProjectImports=None`), detailed node summary, console performance summary, monotonic phase timestamps, and host CPU/RSS/I/O/process samples. Preserve the partial binlog when the fixed external deadline fires. Extract the critical path and aggregate time by project, target, task, TFM, generator invocation, analyzer/compiler execution, restore, and idle/blocked node time.

Only after that baseline, test these independent tool changes under the same source, worker count, and resource limits:

1. Explicit restore followed by `dotnet build --no-restore`, while retaining combined elapsed time.
2. MSBuild static graph (`-graphBuild`) if graph construction succeeds without dynamically introduced project edges.
3. A prebuilt, content-addressed event-generator tool or an incremental target with declared `Inputs`/`Outputs`, only if the binlog identifies the nested generators on the critical path.
4. A single graph-owned bootstrap of the runtime-identity task, only if the binlog proves duplicate/racing nested builds.

For any candidate, require two fresh runs on each host, identical produced assembly/package manifests, all four target frameworks, strict analyzers, zero warnings/errors, and no skipped solution project. Do not increase the timeout, raise parallelism as a substitute for diagnosis, disable analyzers, remove target frameworks, or treat a successful independent pack as a full-solution pass.

## Evidence pins and limits

- Report Markdown SHA-256: `01054dbddf9caa202dc48f0927297738b4e57597e333670f3bd60216059bab59`.
- `RPF.slnx`: `c9470edaf9f3ba35bd8e9ba338e2aea5dbe4eb60de8bf1bef584b9c353d6c10c`.
- `Directory.Build.props`: `1305d708bb28c2e7880ce87d4cad0600ca5eebe5accc05b84c69d223eaa95a55`.
- `Directory.Build.targets`: `4eb67df0aa1d511ea47660a48c50715f0e752856a185ad87c784ee9500204dac`.
- Clipboard owner/entry file: `f715b5fb994ae5ae8715fc5edf84ebc646730af3d081da96f724996fbca89629`.
- Windows adapter: `c0c9201ec1b51d322815c2a9ac2f04f1d15af805c8b7eee68ba99f046f549a3b`.
- Windows ABI table: `89f10f1538773d2d29fd58db99626c84d045afc0ea65bcbd754c497c78450cf3`.
- Windows transaction: `d22a2fae9160e8f4549b7eb63baa44a424bd08c588025eb4da9a6b9e2456080b`.
- The external Windows/Linux phase logs and binlogs are not present in report commit `cd8a31ad`; conclusions above are limited to the report text and current source.
- A focused Cargo build was stopped before completion to reclaim critical workspace capacity. It produced no test result and is not evidence.
