# Gradient animation-clock parity — 2026-10-18

This record verifies compiled primary and additive `DoubleAnimation` resources driving the `Opacity` of a shared `LinearGradientBrush` used by both an ordinary `Border.Background` and a retained `DrawingVisual`. The same sample source reports `PASS` on Microsoft WPF for Windows, Portable RPF for Windows, Portable RPF through WSL2 X11, and Portable RPF through WSL2 native Wayland.

The scenario exercises `From`, `To`, `By`, `BeginTime`, `Duration`, `AutoReverse`, `RepeatBehavior`, `FillBehavior`, `SpeedRatio`, `IsAdditive`, and `IsCumulative` compilation; controllable-clock pause/resume and deterministic seeking; forward, reverse, repeat, and fill boundaries; `Clone` versus `CloneCurrentValue`; animated freeze eligibility; `HandoffBehavior.Compose`; `HandoffBehavior.SnapshotAndReplace`; removal; and live invalidation of both control and retained render paths.

## Compatibility result

The native WPF oracle established these exact paused seek values for a base opacity of `0.8`, destination `0.2`, four-second duration, `AutoReverse=true`, and `RepeatBehavior=2x`:

| Seek | Opacity | State | Local time | Progress | Iteration |
| ---: | ---: | --- | ---: | ---: | ---: |
| 1 s | 0.65 | Active | 1 s | 0.25 | 1 |
| 4 s | 0.20 | Active | 4 s | 1.00 | 1 |
| 5 s | 0.35 | Active | 3 s | 0.75 | 1 |
| 8 s | 0.80 | Active | 0 s | 0.00 | 2 |
| 12 s | 0.20 | Active | 4 s | 1.00 | 2 |
| 16 s | 0.80 | Filling | 0 s | 0.00 | 2 |

`Clone()` snapshots the base value (`0.8`), while `CloneCurrentValue()` snapshots the current animated value (`0.35`); both clones have no animated properties and can be deeply frozen. A `0.1` additive composed clock produces `0.75`, and its removal reveals the primary `0.65` value. A `0.55` replacement clock detaches the primary clock, and removal restores the `0.8` base with no animation and `CanFreeze=true`.

The cross-host receipt also proves WPF's tick-latched controller publication. `Resume()` retains the paused state and zero effective speed until the next dispatcher timing tick; Portable RPF now follows that behavior. The sample waits for stable post-tick states and records each sub-check in `animation-details`.

## Four-host visual evidence

- [Windows Microsoft WPF](windows-wpf.png)
- [Windows Portable RPF](windows-rpf.png)
- [WSL2 X11](wsl-x11.png)
- [WSL2 Wayland](wsl-wayland.png)

All four images show the full scenario `PASS`, matching retained geometry, matching ordinary/retained gradients, and matching semantic receipts. Font rasterization, decoration, and edge antialiasing remain platform-renderer differences rather than semantic failures.

## Automated verification

All builds were serialized (`-m:1`, compiler-server reuse disabled) and all TUnit runs used `--maximum-parallel-tests 1`.

- `RPF.Presentation.Tests` net10.0: 2300 passed, 0 failed, 0 skipped.
- `RPF.Wpf.Skia.Tests` net10.0: 190 passed, 0 failed, 0 skipped.
- `RPF.Sdk.Tests` net10.0: 578 passed, 0 failed, 1 expected Windows symbolic-link skip.
- `RPF.Sdk.Tests` net11.0: 578 passed, 0 failed, 1 expected Windows symbolic-link skip.
- Focused clock semantics: 2 passed.
- Focused shared-gradient rendering invalidation: 1 passed.
- Focused `DoubleAnimation` resource compilation: 1 passed.

Focused Cobertura reports are retained as [presentation.cobertura.xml.gz](presentation.cobertura.xml.gz), [skia.cobertura.xml.gz](skia.cobertura.xml.gz), and [sdk.cobertura.xml.gz](sdk.cobertura.xml.gz). The TUnit coverage reader reports `Clock` at 69.26% line / 57.79% branch coverage, `ResourceEmitter` at 30.51% / 22.51% overall with `EmitDoubleAnimation` at 90.91% line coverage, and `LinearGradientBrush` at 51.28% line coverage in the focused raster run.

## Issue found and fixed

RPF previously cleared the paused state synchronously in `Clock.Resume()`. Native WPF queues the resume and publishes `IsPaused=false` plus the non-zero effective speed on the next timing tick. RPF now retains a pending-resume marker, keeps the immediate paused snapshot, schedules the clock, and publishes the transition from the next tick. TUnit checks cover both sides of that boundary.

The sample also runs the automatic full scenario at application-idle priority. This permits the initial native WPF timing tick before issuing controller commands and makes the same deterministic post-tick checks valid on all four hosts.

## Platform boundary

These animation, Freezable, XAML compiler, control rendering, and retained rendering features are portable compatibility work; none is marked Windows-only. Genuine Windows-only boundaries remain OS integrations such as `D3DImage`, HWND/`VisualTarget` hosting, Direct3D device sharing, Windows shell integration, COM/OLE, and Windows automation integration. General WPF drawing or brush features that are not implemented yet remain compatibility gaps rather than being reclassified as Windows-only.

The exact native WPF probe output is retained in [wpf-oracle.txt](wpf-oracle.txt), and [SHA256SUMS](SHA256SUMS) authenticates the evidence files.
