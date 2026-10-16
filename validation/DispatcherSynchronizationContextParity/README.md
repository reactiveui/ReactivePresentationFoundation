# Dispatcher synchronization context validation

This evidence verifies the context slice at product commit `d7bc28b9`. It covers
the declared handle-wait override, constructor wait notification and canonical
oblivious nullable metadata while preserving existing Send/Post, priority and
copy behavior. Inherited handle waits already worked before this slice.

## Contract and runtime boundary

`records/candidate-metadata.json` compares all seven declared public members with
WindowsBase 10.0.13: three constructors, Send, Post, CreateCopy and Wait. Declaration
and nullable metadata match, including the Wait `PrePrepareMethod` attribute.
`records/baseline-metadata.json` retains the earlier mismatch.

The genuine-reference caller uses only public APIs and retains identical bytes
before and after execution. `records/genuine-on-product.json` records its
`send,post,copy,barrier,wait-any/all` trace through the actual NET10 WindowsBase
facade. `records/genuine-input-pins.json` and `genuine-resolved-references.txt`
record reference inputs. `genuine-baseline.txt` is that canonical-reference caller
running on the old RPF implementation, where wait notification was absent; it is
**not a native WPF baseline**.

The public official-runtime constructor/Wait probe failed during dispatcher
initialization because Linux could not load `user32.dll`; see
`records/official-runtime.json` and `official-runtime.stderr.txt`. No private
injection or implementation-body inspection supplied a replacement observation.
The portable policy delegates to `SynchronizationContext.WaitHelper` without
pumping the managed dispatcher queue, including during DisableProcessing and
explicitly installed-context waits. Native Windows/COM pumping remains unverified.

## Final acceptance

Both the agent and independent root runs passed 11 cases. The actor links five
existing context test methods (seven executed cases) and adds three focused Wait
tests plus one input-proof test. These checks target the modified context file;
they are separate from hourly broad regression suites.

| Scope | Covered lines | Covered branches |
| --- | --- | --- |
| Whole context file, agent | 24/24 (100%) | 2/2 (100%) |
| Whole context file, independent root | 24/24 (100%) | 2/2 (100%) |
| Changed executable lines | 2/2 (100%) | 0 new branches |

`records/coverage-scope.json` distinguishes the initial module-filtered preflight
from final acceptance. Final acceptance used a fresh **unfiltered** collector run
without custom module, source or member exclusions. Its whole-file gate selects
the context file from that unfiltered report; its changed-line gate selects the
recorded diff ranges. Non-executable metadata/attribute lines do not enter the
line denominator. Retained evidence:

- `records/focused-coverage.txt`, `unfiltered-coverage.cobertura.xml.gz`,
  `whole-file-coverage.json` and `changed-lines-coverage.json`.
- `records/root/focused-tests.txt`, `coverage.cobertura.xml.gz` and
  `whole-file-coverage.json` for independent verification.
- `records/filtered-preflight-*` for historical preflight only.

## Input integrity and builds

Strict Release `net10.0` builds of RPF.WindowsBase and its facade completed in
16.49s and 5.31s respectively, each with zero warnings and errors. Logs and
source/dependency before/after pins are in `records/product-builds/`; the source
and dependency checks passed. The accepted actor hashes are:

- RPF.WindowsBase.dll: `7af3dc6a294d6847e1f12ba268f66a3bd2fcac14c01815c753ff1574fe966ae1`
- WindowsBase.dll facade: `af724ac733808a902ab99599709ef764112786522834ed24b33d54993eb6c44e`

The execution-before/after receipts retain product and dependency pins for agent
and root runs. The input-proof test checks the actual loaded product path and
independent launch receipt. Coverage collection can temporarily change the loaded
assembly hash through instrumentation; coverage runs record that observation
rather than falsely requiring instrumented bytes to equal the original actor.
The launcher checks all recorded files after collector restoration. Thus runtime
collector mutations and restored inputs are both accounted for, rather than
checking only the selected source file or product DLL.
