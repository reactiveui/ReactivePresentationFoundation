# Current Dispatcher API integration

Parent `3ca206619a69577161aeb9be8cda6b8fbbb486cc` includes dependency-property
identities and the canonical validation callback, along with previous
foundation work. The reviewed Dispatcher A patch preserves those sources and
the coauthor's shutdown-lifetime scopes. The separate B optimization is absent.

WindowsBase, its facade, PresentationFramework, all three fresh test actors and
the actual SDK caller build with zero warnings/errors. SDK admission takes
4.55 seconds. All 18 DLL/PDB/XML products and 522 producers retain their hashes:
519 source/project files across six managed families, plus schema/generator/target.

| Product | SHA-256 |
| --- | --- |
| RPF.WindowsBase.dll | `23e980a7a5fd53a2bb60dd068b8d0d81f2eb0a7aa6e411a5648295a11a0f5a26` |
| PresentationFramework.dll | `b95d45c4da934d5347b034fc0463e0979f88f13daa3a3b99c038ef9bc34168c6` |
| WindowsBase.dll facade | `c0aba73cb292fe51de44b3fe4cf8a12b674f9acebede6446f87650451624299a` |

Core, System.Xaml and PresentationCore are retained unchanged. Source search
finds no embedded Completed/Executing constants in those three retained
families. All affected consumers below are rebuilt because old RPF enum
literals differ from canonical WPF values.

| Fresh Linux actor | Passed | Failed / skipped |
| --- | ---: | ---: |
| WindowsBase, including 27 new Dispatcher cases | 203 | 0 / 0 |
| Presentation, including retained window-lifetime coverage | 1,488 | 0 / 0 |
| Skia rendering | 159 | 0 / 0 |
| **Total** | **1,850** | **0 / 0** |

All complete runtime ledgers pass after execution. Candidate products are
copied separately from hardlinked immutable dependencies; no shared product
inode is overwritten. Test logs/exits, actor hashes and raw TRX hashes/counters
are published here; full runtimes/reports remain ignored local artifacts.

Independent review checks queue admission, Execute/Abort CAS ownership,
registration publication and two-way cleanup, nested/foreign waits and task
identity. All three DispatcherLifetime source/test guards remain unchanged.
It also found genuine Browsable(false) and EditorBrowsable(Never) attributes
missing from both awaiter methods. These four records are corrected before
the current builds and tests.

The final direct genuine comparison passes 21 selected declaration/NRT/semantic
attribute rows. Original A-relative metadata differs only by those four
corrected records. A deliberately wider probe retains existing nongeneric
Task-return annotation debt: RPF NotNull versus genuine Unknown. It is unchanged
by A and excluded explicitly from the matched new-member scope, rather than
silently treated as whole-type parity.

The [independent runtime/metadata evidence](../dispatcher-api-root-independent/README.md)
executes unchanged genuine generic and nullable callers plus the fresh SDK
binary in actual private RPF contexts. The original CTS lifetime actor verifies
both unused sources are collected. Actual loaded implementation/facade hashes,
caller source/actor hashes and full managed closure guards accompany the results.

The same frozen allocation actor measures current parent Action200 B/operation
and API A208 B/operation; generic work allocates240 B/operation. The actual owner
reference costs8 B and integer results box through the canonical object-returning
hook. These are API A costs, without the later B optimization. Elapsed ticks
on a shared Linux host do not establish CPU improvement or native WPF speed.

The [historical current-worker record](../dispatcher-current-integration/README.md)
uses parent990090c and its196-case WB actor; the original isolated164-case
records are separate again. Their valid failures/guards remain preserved.
This integration does not close nongeneric Result, operation events, priority
mutation, all invocation overloads, frames/hooks or broader annotation debt.
Native Windows/macOS and native WPF behavior/timing remain unverified.
