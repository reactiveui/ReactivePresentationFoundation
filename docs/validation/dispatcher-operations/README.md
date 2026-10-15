# Dispatcher operation validation

These are the original isolated worker receipts. [Current canonical-parent integration](../dispatcher-current-integration/README.md) records the composed API-only implementation, preserved dispatcher-lifetime scopes, freshly rebuilt consumers, and current SDK admission.

This records a Linux cleanroom implementation of the canonical generic dispatcher operation, three generic `InvokeAsync` overloads, owner identity, protected dispatch slot, synchronous waiting, and the corrected WPF operation-status literals. No Microsoft implementation method bodies were used. The declaration input is the installed Microsoft Windows Desktop public reference pack 10.0.13; the actual native Windows implementation was not run.

The baseline is commit `d486c181b012e2cb2a14817311fa28ce854977dc`, whose product sources match the previously frozen `3c60d95` products. The baseline runtime uses the original six assembly families. The current runtime replaces `RPF.WindowsBase` and the WindowsBase forwarding facade, retaining the other frozen assemblies. Each runtime's actual 18 product files is identified by SHA-256. These files describe the isolated worker snapshot; root integration against other completed foundations requires its own builds and gates.

## Results

| Gate | Current API implementation |
| --- | --- |
| Strict WindowsBase compilation | 0 warnings/errors |
| Strict facade compilation | 0 warnings/errors |
| Source-built WindowsBase suite | 164 passed; 0 failed/skipped |
| Unchanged genuine WPF-reference caller | marker 31, exit 0 |
| Independent cancellation-source lifetime actor | both weak references collected, exit 0 |
| Cached `Action`, 200,000 operations | 208 B/operation |
| Cached `Func<int>`, 200,000 operations | 240 B/operation |

The baseline action actor measures 200 B/operation. Generic API absence is recorded as `TypeLoadException`/`MissingMethodException`, not as a zero-allocation result. The owner reference adds 8 bytes to each action operation. This API implementation retains the eager registration lock; optimization can be measured independently against this functional baseline. Shared-host elapsed ticks are included in raw JSON for diagnosis and are not a speed ranking against native WPF.

The 27 new test cases exercise pending and nested owner `Result`, priority/FIFO ordering, ordinary and null result identity, the typed/base task identity, actual callback-thread ownership, fault identity and status-only `Wait`, unrelated legacy exception propagation and pump restoration, self-wait rejection, real-time finite/infinite/zero/maximum/invalid timeout handling, foreign waits without pumping, shutdown, cancellation token identity, already-canceled concurrent admission, executing-callback cancellation barriers, terminal status from task continuations, callback owner release, and cancellation-source retention in both ownership directions. The original 137 cases remain in the same full actor.

## Corrected findings and scope

The genuine WPF caller initially returned marker 0 even though result values were correct: the pre-existing RPF enum swapped `Completed` and `Executing`. Their correct public metadata literals are `Completed = 2` and `Executing = 3`. `failures/enum-mismatch.json` records the actual failed outcome before correction. The unchanged fixture subsequently returned marker 31. Previously compiled RPF consumers embedding the wrong enum constants must rebuild; WPF consumers already embed the right values. The current full suite was rebuilt against the corrected constants.

An intermediate full-suite run passed the initial 23 new cases but failed two existing timer observers because the generic refactor renamed the private `_action` field they inspect to measure callback reuse. The original field name was retained, allowing those original observer tests to run unchanged. The failed 158/160 run remains in `failures/timer-observer-run.txt`.

Independent review then detected a reverse retention defect: unregistering without clearing the stored registration allowed a retained successful operation to keep its cancellation source alive. The unchanged independent actor `48b956c5d6345f8f8c14a0ca52978d71570ff4d0b5708dd6042c2a5ce15e0d9c` recorded `CompletedOperationSourceAlive=True`, exit 1. Clearing the stored registration under its existing synchronization gate before unregistering fixes the ownership leak. The same actor then reports both source weak references collected, exit 0. The full 164-case binary additionally fails exactly four source-retention rows against the intermediate leaking product and passes all 164 against the corrected product. These tests retain Action/generic operations after success and ordinary failure; canceled tasks intentionally retain their cancellation token. Raw failures, corrected observations, exact product hashes, and actor sources are retained here. Earlier style-only build iterations and the initial default-load-context admission failure remain ignored development logs, not successful compatibility evidence.

The final fixture runs in a private `AssemblyLoadContext` that explicitly loads the runtime directory's actual `RPF.WindowsBase.dll` and forwarding `WindowsBase.dll`; it does not use the platform's unrelated WindowsBase facade. The generic integer measurement uses a bound pump delegate, with no per-iteration reflection. `actors.sha256` records the immutable fixture and observer binaries and their C# sources. Published hash ledgers include original worker paths as forensic identities; product ledgers use local product filenames. `files.sha256` hashes the evidence in this directory.

Native Windows/macOS execution, native WPF timing, and ambiguous native wait/fault and cancellation-token details remain unverified. Nongeneric results, completion/abort events, mutable queue priority, dispatcher frames/hooks, and other invocation overloads remain separate API work. WebBrowser code was not modified.

## Nullable source admission

A declaration-only admission correction preserves WPF's nullable-oblivious signatures on the new generic dispatcher members. The same source compiles against WPF references, initially fails three nullable-forwarding errors through the portable SDK, and now compiles with 0 warnings/errors. The genuine nullable observer passes unchanged, all 164 behavior tests still pass, and allocation remains Action 208 B / Func<int> 240 B. See [raw receipts](nullable/README.md).
