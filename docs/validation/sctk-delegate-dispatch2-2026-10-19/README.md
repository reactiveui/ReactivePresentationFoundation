# SCTK 0.21.1 Wayland dispatch repair — 2026-10-19

Decision: **ACCEPT** for the bounded three-file Rust repair. Producer evidence
was recorded at repository base
`9e6437862e2ccd993010d917df9a687dec515d72`. The repair overlay manifest has
SHA-256 `e1c66e0256d0d45230b6c07c2d05dd1f5d17a34840fa4be83c85cc45ba1d9c3b`
and rehashes without error.

Final admission composed the repair and this documentation on exact
`b7d53933082c95a1d3bded0bfaf7d0617aa49d05`, then audited the three later
main commits through `cb104c24e5462aa61071169da6d41ffdb9fdbe41`. Those
XamlSourceInfo, gesture-recognition, DataFormat, and GeometryHitTestResult
cohorts change none of the 19 repair/documentation paths. The three protected
Rust preimage hashes remain identical. The final overlay is therefore guarded
for exact `cb104c24`; the producer evidence remains labeled with its tested
`9e643786` base and the final native/package/dashboard gates remain labeled
with their tested `b7d53933` base.

## Cause and repair

Dashboard report `95d1253f4a2acb90bde620813ce7f68440d73481` reproduced the Linux
`rpf-window` compile regression after `smithay-client-toolkit` moved from
0.19.2 to 0.21.1 at exact `421dd8b8`. Its 23 diagnostics are identical to the
earlier `b7d53933` reproduction, and the intervening native/build-tool diff is
empty. The current crate still invoked delegation macros removed by SCTK 0.21.
The repair makes these bounded changes:

- `wayland_clipboard.rs` keeps `delegate_registry!(State)`, replaces the
  removed data-device and seat delegates with
  `delegate_dispatch2!(State)`, and keeps the direct keyboard and pointer
  handlers.
- `wayland_popup.rs` keeps `delegate_registry!(State)`, replaces the removed
  compositor/output/pointer/seat/shm/popup delegates and the overlapping
  `XdgWmBase` delegation with `delegate_dispatch2!(State)`, and keeps the
  direct decoration-manager handler.
- `wayland_popup_callback_tests.rs` initializes SCTK 0.21.1's added
  `AxisScroll.value120` and `relative_direction` fields through
  `AxisScroll::default()` and locks their values to `0` and `None`.

The popup decoration-manager detail corrects the initial dashboard handoff,
which proposed removing that direct implementation. The compiled
`Dispatch<ZxdgDecorationManagerV1, GlobalData>` assertion and the absence of a
conflicting blanket implementation establish that it remains direct. The
clipboard's unit-data keyboard/pointer implementations likewise remain direct.

The retained [exact macro expansion](evidence/current-main-v3955/delegate-dispatch2-expansion.txt)
shows the callback's `&QueueHandle<State>` passed unchanged to both
`data.event(...)` and `UserData::event_created_child(...)`. The blanket does
not capture, replace, or construct a queue handle.

## Validation

The producer ran the final Cargo gates with a task-local Rust 1.99.1 toolchain
and cache. The locked/offline command lines are recorded here from the producer
receipt; their retained logs contain Cargo's result output rather than a shell
transcript.

| Gate | Result |
| --- | --- |
| `cargo check --locked --offline --manifest-path native/rpf-window/Cargo.toml --all-targets --all-features` | PASS |
| `cargo build --locked --offline --manifest-path native/rpf-window/Cargo.toml --release` | PASS |
| Full native unit suite | 56 passed, 0 failed, 3 explicit opt-in tests ignored |
| Focused Wayland clipboard module | 5 passed, 0 failed |
| Focused popup pure module | 7 passed, 0 failed |
| AxisScroll SCTK 0.21.1 compatibility test | 1 passed, 0 failed |
| Controlled-compositor fixture build | PASS, locked |
| Isolated controlled wire scenarios | 9/9 passed, one scenario per process |
| New-test executable lines | 36/36 hit |
| Modified AxisScroll initializer lines | 2/2 hit |
| Branch coverage | N/A: stable rustc/LLVM reported zero mapped branches |

Final exact-`b7d53933` admission reran the unchanged Linux closure after
guarded composition:

| Admission gate | Result |
| --- | --- |
| Locked all-target/all-feature native check | PASS |
| Native release build | PASS |
| Native unit suite | 56 passed, 0 failed, 3 explicit opt-in tests ignored |
| Repository-native linux-x64 and first-party Servo staging | PASS; current-source manifests retained |
| Fresh partial-native pack | PASS; 33 packages at `0.1.0-preview.0.835` |
| Package inspection | **HOLD**: the supported inspector fails to compile on both exact `b7d53933` and exact `cb104c24` with 24 enforced analyzer diagnostics; no inspection pass is claimed |
| Fresh-feed OperationsDashboard publish | PASS; 28 consumed first-party archives hash-match the fresh feed |
| Filtered `DashboardApplicationTests` TUnit run | PASS; 1 passed, 0 failed, 0 skipped; all 55 report fields verified |

The passing filtered TUnit invocation did not request coverage. Two retained
coverage-enabled attempts exceeded the test's fixed 30-second application
timeout under host load. A direct unchanged published-app run completed and
wrote all 55 fields. These timing receipts do not change the native changed-line
coverage statement above.

The nine wire scenarios are `shell-v2`, `attach-destroy-before-commit`,
`done-before-sync`, `delay-configure`, `zero-width`, `zero-height`,
`negative-width`, `negative-height`, and `rollback-disconnect`. The ordinary
suite's three ignored entries are not counted as runtime integration. The
separate controlled transcript supplies the nine real-wire results.

The two macro call sites have no executable source counters. Compile-time
generic assertions cover all seven clipboard proxy/user-data pairs and all ten
popup pairs, including the three direct handlers. The retained changed-line
listing annotates 38 hit changed lines: 36 in the new tests plus the two
modified `AxisScroll::default()` initializer lines. No branch percentage is
assigned when the tool reports no mapped branch regions.

## Evidence and limits

The compact evidence directory retains the check, release build, full and
focused test outputs, changed-line annotations, wire transcript, SCTK API
notes, exact macro expansion, and protected-path audit. Its `MANIFEST.sha256`
covers every retained evidence file except itself. The original repair overlay
also contains the source patch and three candidate source files; those
product/test payloads are intentionally omitted from this documentation-only
record.

The final admission closes the report's Linux SCTK blocker: native staging,
fresh packaging, dashboard publish, and one non-skipped dashboard TUnit test
all completed on the repaired exact-`b7d53933` source, and the exact-`cb104c24`
successor has zero payload overlap and identical Rust preimages. Package
inspection remains the explicit tooling HOLD above. The same report records an
intermittent Windows full-Release timeout at 2,401.183 seconds after an earlier
1,756.282-second success, with no compiler/analyzer diagnostic. The Windows
clipboard `OpenClipboard` failure still reports 11 attempts and zero
opener/owner HWNDs. Both remain separate dispositions.

For dashboard handling, see the [V3958 triage follow-up](../../../validation/DashboardReportTriageV396/TRIAGE-V3958.md).
