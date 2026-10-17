# External dashboard runtime report — 2026-10-17

The [exact published Markdown](LiveTestingErrors.md) is retained unchanged. It reports successful Windows/Linux builds and fresh package consumption at one frozen source, a passing Linux dashboard probe, and the continuing Windows clipboard failure. **Windows incident OPEN; runtime acceptance HOLD; cause UNKNOWN.**

## Provenance

| Field | Value |
|---|---|
| Repository | `https://github.com/ChrisPulman/ReactivePresentationFoundation.git` |
| Report branch | `CP_dashboard-runtime-reports` |
| Publication commit | `55fe43d6a3ba8829c9bac079feaf95abeb3fafbb` |
| Publication time | 2026-10-17 18:28:22 UTC (commit timestamp `2026-10-17T19:28:22+01:00`) |
| Previous inspected publication | `25bb8809b150c464ebedf595c509641eb9dc2b88` |
| Original report path | `docs/runtime-issues/LiveTestingErrors.md` |
| Report Git blob | `284e5e957d4e0bb84a5ed1ef5efbf341cc161e4a` |
| Retained Markdown SHA256 | `0806b8e42654f6d7b65f2698336ece049be56cb5141f3bb21aa55d705808da78` |
| Tested source | `e5641bfb3255e053cb5856dcebe9753f9ce96a16` |
| Tested source tree | `0510c9e640b5e16deeee4917c77853fc139d5f70` |
| Windows run | `upstream-20261017-e5641bfb-win` |
| Linux run | `upstream-20261017-e5641bfb-linux` |

Only the report path changed between these publication commits. The retained text includes historical sections whose source and environment apply to those older runs. Their SDK/OS details must not be assumed to describe the new run. Original host logs, TRX, package manifests and coverage files are not supplied by this publication; this dossier retains the published account, not independently reproduced host execution.

## Findings

Both hosts passed native and first-party Servo adapter helpers, full Release solution builds with zero warnings/errors, fresh packs of 21 version `.606` packages, and dashboard publish. Packages recorded the frozen source; consumed first-party package hashes and published native binaries matched fresh archives/build manifests. The new report therefore supplies no evidence of stale package consumption.

Linux passed its single dashboard TUnit scenario with 55 positive report fields. A supplemental application launch also recorded 55 positive fields and normal exit within six seconds. Xvfb advisories and a Wayland-to-X11 fallback were nonfatal observations.

Windows failed its single dashboard TUnit scenario: `RichTextBox.Copy()` could not open the clipboard (stage Open, Win32 5 / `ERROR_ACCESS_DENIED`, native status -6). Eleven attempts within the requested 100 ms wait all observed opener HWND `0x0`, with identity unavailable. Caller process 21196/thread 34192/session `Ok(1)` had HWND `0x2306a6`. The sampled content owner, HWND `0x650602`, process 22648/thread 22656, was associated with `AnyDesk.exe --control`; content ownership does not identify the process holding the clipboard open or establish AnyDesk as the cause. Native status -6 is an operation result, not a process identity.

The Windows process propagated exit 1; TUnit failed its existing exit-code assertion after 3.70 seconds. No hang or timeout occurred, but successful dashboard completion was not established. The cause remains unknown, including whether the failure arises from caller context or environment.

## Diagnostic continuity and limits

Opener-history commit `63e7e17ae363ad4df76ab10e0cb475ddb85e1e48` is an ancestor of the tested source. Read-only Git comparison shows no changes under `native/rpf-window/src/clipboard` between that commit and `e5641bfb`, so this run exercises the retained opener-history implementation. The new history remains inconclusive about the actual opener.

The subsequent same-process UI-thread Win32-context preflight diagnostic remains implementation work in progress, with no accepted runtime result. This report cannot verify that follow-up or root parity changes made after `e5641bfb`. It does not establish an environment cause, a stale binary, or a resolved Windows incident.

The reported coverage is for one dashboard smoke scenario per host: Windows 28.44% line / 21.82% branch, Linux 29.63% / 23.35%. It is not full-suite coverage or a full-suite run. Physical input, physical audio, hardware GPU behavior, external Servo engine execution and independent desktop visual inspection remain unverified. The report's reproduction/correction prose is retained evidence, not an instruction authorizing product changes in this documentation follow-up.
