# WebBrowser completion assessment

RPF's portable WebBrowser remains incomplete. This assessment is dated 14 October 2026; current upstream integration is `1e8e9c5`. A feature-completion claim must wait for the remaining implementation and verification below. The user has separately authorized a commit of the current verified work, including unfinished features, followed by a pause.

## Current evidence

The post-reboot checkpoint adds current .NET 10 Linux evidence: all 121 genuine browser cases pass in 289, including thirteen popup lifecycle cases, with no skips. The fresh packaged dashboard verifies independent views, C# scripts, restored tabs, physically typed URL/Go navigation, the supplied water and LASR graphics demos, nonzero identified-stream PCM and owned-window shutdown in 290–303. The new popup hooks also bridge into the control frontend; complete dialog/scripting-object and multi-platform engine coverage remain outstanding. These are correctness observations, not a performance ranking or a full compatibility claim.

| Area | Implementation and verification |
| --- | --- |
| WPF programming model | Generated compatibility declarations, XAML mapping, URI resources and navigation events are implemented. Windows applications using the Microsoft WPF backend retain its browser and COM behavior. |
| Portable SDK | Portable executable projects select the lazy Servo provider. The 16-package local set passed ID, version, managed framework, licence, icon and Windows/Linux x64 adapter inspection. The separately licensed engine is externally deployed. |
| Real Linux engine | The latest engine passes **432 tests across .NET 8–11, without skips** (`browser-stereo-isolation-all-engine-linux-217.log`). This includes the 80 WebAudio cases and previous coverage of POST/redirects, credentials, lifecycle, targets/history, keyboard/pointer input, independent views, software WebGL and live pixels. The permanent screenshot-readiness regression continues to pass. Untested browser features remain incomplete. |
| Named-frame integration | Genuine native cases pass for GET, empty/binary POST, default POST content type, retained root URI/script state, reserved root reloads and per-view request isolation. Live name mutation and root pushState/replaceState/fragment/back-forward traversal also pass in the **41-case HTTP group** (`browser-root-lifecycle-http-native-linux-97.log`) and the expanded all-framework suite. Failure/security edge cases and new-context routing remain incomplete. |
| Latest engine build | Guarded stereo-isolation engine build 216 succeeds and restores its external checkout. Console diagnostics are verified in 175. Managed audio fixture/helper builds are clean. The external Servo dependency build still emits warnings; it is not a warning-free external-engine build. |
| WebAudio extensions | All **80 WebAudio cases pass across .NET 8–11, without skips**, in 217. They cover compressor defaults/attenuation/shared stereo gain, NaN parameter defaults, fractional stereo delay, feedback and combined audio/parameter ordering, curve copying/null bypass, silent-input shaping and 2×/4× oversampling with independent stereo channels. These cases do not establish complete WebAudio conformance or audible playback on the remote demo. |
| Multiple views and tabs | Fresh interactive dashboard publish 224 uses the refreshed Linux packages without smoke injection. Checks 226–234 exercise independent DOM counters, C# InvokeScript, retained tabs, a typed URL/Go overlay, both supplied graphics demos and owned-window/application shutdown. Observation 232 confirms nonzero PCM from the identified dashboard stream. |
| Native window input | Linux gate 156 passes **572 tests, eight Windows-only skips**; Windows gate 158 passes **576 tests, four Linux capture-only skips**, across .NET 8–11. Production wheel normalization and rapid ordered keyboard/pointer capture are exercised. The isolated XTest regression fails against the old sampled host and passes against the composed Unix host. |
| Linux SDK verification | Gate 219 passes **6,091 tests with 12 platform/isolation skips**, 16 packages and all 20 unchanged-application checks across .NET 8–11, with warning/error-free solution/sample builds. Inspection 220 verifies package payloads at the isolated mirror's `0.1.0-preview.0.48` version. MTP inspects its 51 fresh reports; actual isolated X11 capture is verified separately. |
| Windows SDK verification | Gate 213 passes **6,129 solution tests with six platform-specific skips**, all **40 application checks** (five samples, four TFMs, portable/native Windows backends), and warning-free solution/sample builds. Inspection 214 verifies all 16 packages at `0.1.0-preview.0.123`. The generated viewport/media fixture failures from 191 are repaired. Only Windows/Linux x64 native assets are present; remaining RID deployment is incomplete. |

## Current integration details

The original real-engine POST refresh reused a closed request-body channel. A C# HTTP probe confirmed the first binary POST succeeded, then refresh displayed an engine error document without sending a second request. The new Rust implementation retains owned bytes and creates a fresh stream. Real tests now cover empty and binary bodies, ordinary refresh and cache bypass, plus the effective request after redirects.

Cross-origin redirect refresh removes the original Authorization header. The provider retains completion until native history publishes commit. The expanded all-framework real-engine suite verifies this ordering and retained request payloads.

Pointer and wheel input now carry explicit modifier snapshots through their real native event envelopes. Queue barriers preserve their ordering, and held-button tracking retains cancellation for remaining buttons in a chord. New genuine DOM tests cover modifier flags, stale keyboard state, ordered input and independent views.

A real-engine regression reproduced retained active styling after a disabled HTML control's press was canceled. Cleanup now clears that styling before the gesture-dispatch guard.

Disabled-target and two-frame cancellation now pass against the actual rebuilt engine across all four frameworks. The native leave traversal includes its targets when the related element is absent. A load-versus-paint race in the cancellation fixture is addressed by waiting for actual document pixels before sending input once.

Named-frame routing has a native ABI, owned request payloads, per-view identifiers, live iframe security snapshots and events from actual context activation and pipeline completion. Authoritative root pipeline tracking distinguishes implicit startup documents from requested navigation. The real-engine suite verifies root history, live frame names, target isolation and genuine completion.

The adapter captures each painted view synchronously from Servo's public rendering context. The old readiness-gated screenshot path fails a deterministic local fixture that never releases `test-wait`; the live-frame path passes that same regression on all four TFMs.

The requested WebGL water and LASR demos render in fresh Linux dashboard publish 224. Observation 225 confirms LASR clears its loading state and creates a canvas with the new compressor, delay and wave-shaper factories. Interactive checks 226–233 exercise independent browsers, retained tabs, C# scripts, a typed URL/Go overlay and water pointer input. Observation 232 captures only the identified dashboard's stream: 88,175 of 88,200 samples are nonzero, peak 0.04355 and RMS 0.02387. This verifies PCM output without recording raw audio; it is not a human audibility claim or a performance benchmark. Native browser/main closure 234 releases all owned windows and the launcher process.

## Remaining completion gates

- Extend native target coverage for cancellation, closed or replaced contexts and sandbox/security boundaries; retain the passing positive all-framework regressions.
- Retain green Windows 213/Linux 219 SDK verification and repeat affected gates after subsequent browser changes; both runs package the updated SDK and validate the unchanged applications.
- Verify the dashboard's independent visible browsers, retained tabs, C# interaction, usable URL/Button overlays and final application shutdown with the actual engine.
- Verify mouse-driven waves and audible playback on the two supplied websites, then measure the relevant browser workloads before making performance claims.
- Complete portable named-frame navigation, new-window policy and precise navigation/failure/history semantics. Document supported portable script argument/result types and the Windows-only COM/ActiveX boundary.
- Provide and validate native engine deployment on the remaining desktop platforms and architectures. No local Mac or Raspberry Pi is available, and GitHub Actions credits are unavailable for this period.

Full WPF WebBrowser compatibility, all-platform verification and a performance advantage are not established by the current evidence. See [the provider documentation](../src/RPF.Browser.Servo/README.md) and [the active checkpoint](work-checkpoint.md) for deployment details and continuation state.
