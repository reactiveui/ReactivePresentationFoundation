# Dashboard report triage V3958 — SCTK 0.21.1 follow-up

Reviewed main: `cb104c24e5462aa61071169da6d41ffdb9fdbe41`.
Report tip: `95d1253f4a2acb90bde620813ce7f68440d73481`.

The bounded SCTK 0.21.1 Wayland source repair is **ACCEPTED FOR INTEGRATION**
on exact `cb104c24`. The repaired exact-`b7d53933` composition completed the
unchanged Linux native/fresh-pack/publish/filtered-TUnit workflow, closing the
report's 23-error Linux SCTK blocker. The accepted Cargo, controlled-wire, and
final-admission evidence is indexed in the [dated validation record](../../docs/validation/sctk-delegate-dispatch2-2026-10-19/README.md).

## Corrected repair boundary

The original report handoff correctly identified the removed SCTK delegation
macros and the replacement `delegate_dispatch2!(State)` blanket. One popup
detail is superseded: retain the direct
`Dispatch<ZxdgDecorationManagerV1, GlobalData>` implementation. The blanket
does not supply that pair. The compiled pair assertion covers it without an
overlap error. Retain the direct clipboard keyboard and pointer handlers for
the same bounded reason; remove only the obsolete component delegates and the
overlapping `XdgWmBase` delegation.

Before applying the source repair, require either the pinned base or the
verified direct successor described below, and require these three base
SHA-256 values in both cases:

| Repository-relative path | Required base SHA-256 | Accepted repaired SHA-256 |
| --- | --- | --- |
| `native/rpf-window/src/wayland_clipboard.rs` | `488170afcb0f7454da16969fb2f421e8a06fc6cbdb77f71dd18a222dd0df99d1` | `a5932119a39e930c369713143f32fff9cfd1c9ee35edd36b3dc9be6c0d2445ae` |
| `native/rpf-window/src/wayland_popup.rs` | `9e388ac1c9e8c63b23f0c695ece52e271fcb7e619b9e86893913e8dfad481e20` | `eb2acb6cc8152b8ca8906e1a516fcc95a74a5d45b49e8f49ded63e451d612c50` |
| `native/rpf-window/src/wayland_popup_callback_tests.rs` | `ec4126b6fae693e219c56a3403e48ef9d3eed35f86e54bf73c48d744e9416ecf` | `d52abf958f66b2fd7e73abb6455a7fc5c525b3d56e28a61ce490d251362fe305` |

Final admission first composed on the XamlSourceInfo successor
`b7d53933082c95a1d3bded0bfaf7d0617aa49d05`. The subsequent gesture,
DataFormat, and GeometryHitTestResult commits through exact `cb104c24` change
none of the 19 repair/documentation paths; the three required base hashes above
are unchanged. Applying to exact `cb104c24` is accepted after those hashes are
checked. Retained producer evidence continues to identify `9e643786` as its
tested base, and final admission gates identify `b7d53933` as theirs.

## Evidence disposition

| Observation | Disposition |
| --- | --- |
| SCTK 0.21.1 E0432/E0277 Linux compile failure | **Closed by repair evidence.** Report tip `95d1253f` reproduces the same 23 errors at exact `421dd8b8` with zero intervening native/build-tool diff; repaired exact `b7d53933` passes native staging, fresh pack, dashboard publish, and filtered TUnit. |
| Locked/offline native check and release build | PASS. |
| Native tests | 56 passed, 0 failed, 3 explicit opt-in tests ignored; focused clipboard 5/5, popup 7/7, Axis compatibility 1/1. |
| Wayland wire behavior | Nine isolated controlled scenarios passed. |
| Changed executable lines | New tests 36/36 hit; both modified AxisScroll initializer lines also hit. Branch coverage N/A because no branches were mapped. |
| Fresh package inspection | **HOLD**: the supported inspector has the same 24 compile-time analyzer diagnostics on exact `b7d53933` and `cb104c24`; no inspection pass or waiver is claimed. |
| Fresh-feed dashboard closure | 33 `.835` packages emitted; 28 consumed first-party archives hash-match; publish passed; filtered TUnit passed 1/1 with all 55 report fields. |
| Windows full Release timeout | Intermittent scheduling/performance observation: recurred at 2,401.183 seconds after a 1,756.282-second success, without a compiler/analyzer diagnostic. |
| Windows clipboard Open/5 | Existing actual-Windows acceptance HOLD after 11 attempts with opener/owner HWND 0; this repair does not change it. |
| `ServoFramePresenter` `Rect` diagnostic | Remains resolved independently. |
| Historical external Servo failures | Unchanged and outside this repair. |

Do not attribute the Cargo passes to the dashboard package/publish workflow.
Do not treat the nine controlled compositor scenarios as physical-input,
desktop-compositor, Windows, macOS, full-package, or WPF-parity evidence.
