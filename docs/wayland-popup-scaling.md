# Wayland popup scaling

The Linux popup scaling and local geometry change meets the requested 98% native whole-method line and branch thresholds. Acceptance is bounded to the recorded Linux checks below. The evidence does not establish full WPF compatibility, whole-engine coverage, macOS runtime acceptance, or all-platform compatibility. The unrelated clipboard work remains open.

## Geometry contract

`rpf_window_geometry` accepts geometry versions 1 and 2 with the existing packet size. Version 1 retains its absolute-coordinate requirement. Version 2 additionally returns positive status **1** for local Wayland geometry; status **0** still means absolute screen geometry. Invalid ABI versions or sizes return `-2`, and invalid destinations or thread access return `-1`.

Local geometry supplies logical client dimensions and the sampled framebuffer scale for ordinary owner windows and Wayland popups. Client origins and work-area fields are zero placeholders: they are not desktop coordinates or a usable monitor work area. Absolute screen placement remains unsupported on Wayland. Managed `PlatformWpfWindow.ResolveClientScale` accepts scale from status 0 or 1, sets `HasScreenGeometry` only for status 0, and preserves the previous scale when a query fails.

Popup polling samples scale with framebuffer dimensions and caches matching local geometry. Owner geometry uses the owner's sampled window metrics. Consumers must use dimensions and scale from the same poll epoch.

## Queued input, nested popups, and framebuffer lifetime

Wayland callbacks retain pointer positions in surface-local logical units. Export converts queued positions with the scale sampled by the popup poll, preserving the drain's coordinate units across intervening scale callbacks. Leave sentinels and wheel deltas retain their meanings. Recreation preserves queued input and its sampled export scale while rebuilding the popup subtree, including nested children.

A configure or scale change that changes physical framebuffer dimensions drops the previous buffer and clears retained pixels. Recreation restores retained pixels only when their dimensions match the recreated surface. Creation and rebuild failures are reported; a failed restoration is explicitly reported rather than treated as a successful rebuild.

The callback fixture invokes production callbacks with live compositor objects. It does not establish physical pointer delivery or dynamic ordinary-window pointer epoch parity.

## Accepted Linux evidence

| Check | Result |
| --- | --- |
| Native FULL27 whole-method gate | **PASS**: 804/808 lines (99.505%); 108/110 branches (98.1818%) |
| Ordinary native unit run | 53 passed, 3 ignored |
| Real Weston owner and callback runs | One actual integration test passed in each isolated process |
| Actual X11 integration | Three passed, including fault-injection cleanup checks |
| Final controlled wire scenarios | Nine passed, one actual test per fresh server/process |
| Earlier managed focused tests against current normal production library | 22 passed, zero failed or skipped (V1526) |
| Final strict-build managed tests against the same current normal production library | 10 geometry and 2 protocol tests passed, zero failed or skipped (V1543) |
| Strict managed test fixture build | Zero warnings and errors; 7.73 seconds |
| Managed selected whole-method coverage | 5/5 executable lines and 4/4 branches (100%) |

The native gate retains two legitimate uncovered defensive branches: an absent callback entry and invalid wheel input. The platform dead-guard cleanup uses the macOS predicate on macOS and the constant true predicate on other operating systems; Linux results do not claim macOS runtime validation. Production sources have not changed since the accepted gate. Later changes repair and validate the test server's raw listener ownership.

The ordinary unit run includes opt-in integration entry points that return early without their environment variables. Its passing count alone is not integration evidence. Real integration results above come from explicitly enabled isolated runs. Weston 14.0.2 used its X11 backend, Pixman renderer, output scale 2, and a pointer-capable `wl_seat`; callback invocation remains explicit, not physical input.

The final controlled run uses the repaired server and includes pending-buffer destruction, replacement/null attachment, and surface teardown. Earlier failed/intermediate server builds and pre-provenance controlled runs remain historical evidence, not the final scenario result. Managed PDB/source verification covers eight modules and 1,100 documents; the 100% figure applies only to the selected methods, not those modules as a whole.

The final 12 managed tests rerun the affected classes after constant-only style renaming to resolve nine SST1471 diagnostics. They overlap the earlier 22 tests: they are neither 34 distinct tests nor a strict rerun of the complete 22-test selection. The strict build uses a Linux-x64-only fixture; earlier failed attempts remain retained with their duplicate-editorconfig, analyzer, and all-RID disk-copy diagnostics.

See the [evidence index](validation/native-popup-scale-2026-10-17/README.md) for authoritative run locations and provenance boundaries, and the [controlled fixture instructions](../validation/WaylandControlledCompositorV1519/README.md) for replay. The bundle retains full LLVM JSON/LCOV reports as gzip files, merged profdata, profile hash manifests, source snapshots, tools, receipts, and hashes. Raw `.profraw` payloads and the executable binary tar remain local and are excluded from the bundle; the bundle does not contain every raw input payload.

## SCTK 0.21.1 dispatch compatibility

The later `smithay-client-toolkit` 0.21.1 update replaces the removed
component-specific delegation macros with one `delegate_dispatch2!(State)`
blanket delegate in each Wayland state. Registry delegation remains separate.
The clipboard keyboard/pointer handlers and popup decoration-manager handler
remain direct implementations because those user-data pairs are outside the
blanket. The exact expansion forwards the callback's
`&QueueHandle<State>` unchanged to both delegated event paths.

The [bounded repair record](validation/sctk-delegate-dispatch2-2026-10-19/README.md)
retains the locked/offline check and release build, the 56-pass native suite,
focused clipboard and popup results, the AxisScroll compatibility assertion,
nine controlled wire scenarios, and exact expansion evidence. Its changed-line
result is 36/36 executable lines in the new tests; the two modified
`AxisScroll::default()` initializer lines were also hit. Stable rustc supplied
no mapped branch regions, so branch coverage is N/A. This repair evidence does
not remeasure the earlier whole-method popup-scaling gate.

## Replaying the live callback check

Use the native Rust dependencies, a private mode-0700 `XDG_RUNTIME_DIR`, an X11 display, and Weston with the backend, renderer, scale, and pointer seat described above. Set `WAYLAND_DISPLAY` to the private compositor socket. Bound both compositor and test lifetimes, and stop the compositor afterward. Run each ignored integration test in a fresh process because winit permits one event loop per process.

```sh
RPF_NATIVE_WAYLAND_CALLBACK_INTEGRATION=1 timeout 120s cargo test \
  --manifest-path native/rpf-window/Cargo.toml \
  unix_window::linux_worker::wayland_popup::callback_tests::live_wayland_callbacks_preserve_poll_scale_epochs_and_manager_boundaries \
  -- --ignored --exact --nocapture
```
