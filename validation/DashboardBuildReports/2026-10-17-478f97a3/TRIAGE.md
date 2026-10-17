# CodeAnalysis report triage

The new external report tests source `36059808ce942e435b92170d9171fb00a9f84c1a`, committed at 2026-10-17 02:10:22 UTC. Report commit `478f97a3220524302248086eea7f832231d6a909` was published at 2026-10-17 03:01:09 UTC (`04:01:09+01:00`). Its exact report blob is `db22132c71b3f1a24a9f79c1dcd9bb6bc6b061a2`. Root fetched the branch without checkout or merge; triage read this exact commit rather than the potentially stale remote-tracking ref.

## External observations

Both clean Windows and Linux checkouts passed native and first-party Servo adapter compilation. Each full Release solution failed with zero warnings and 68 CS0234 errors: 17 source locations repeated across net8.0, net9.0, net10.0 and net11.0. Fresh pack failed on each host; only RPF.Core version `.495` was produced. No fresh RPF.Sdk, dashboard publish, dashboard TUnit test, coverage, application launch or shutdown verification followed. The report excludes external Servo engine verification.

The 17 sites are CustomPopupPlacement.cs:9 (one), GridLength.cs:8–14 (seven), MediaElement.cs:112,123,134,145 (four), PasswordBox.cs:104 (one), ToolTip.cs:67,71 (two), and ToolTipService.Hover.cs:378,379 (two). The new `System.Windows.Diagnostics` namespace in PresentationCore's VisualTreeChangeType.cs causes relative `Diagnostics.CodeAnalysis` references in enclosing System.Windows namespaces to bind there. This is one namespace-qualification defect, repeated at 17 sites and four target frameworks, rather than 68 independent defects per host.

The same report independently verifies the earlier case-colliding checkout paths resolved at `36059808`: Windows passed the unchanged clean-checkout guard on its case-insensitive filesystem. The preserved older checkout-failure section retains the old run's limitations; its sentence that Windows stopped before native compilation describes source `8b6583be`, not the new run.

## Current source correction

Commit `b83136cdcefcfb374212235ded8cfa1abd94243e`, committed at 02:32:02 UTC before report publication, already changes all 17 attributes to `global::System.Diagnostics.CodeAnalysis`. It descends from the tested source and is an ancestor of inspected main `9dcec15ebab7995db81f42c224fbb87ec68a372f`. The report's frozen source predates this correction.

`already-committed-qualification.patch` is the read-only tested-source-to-fix diff for exactly the six affected files. It is evidence of an existing correction, not a proposed unapplied patch. Read-only inspection found all six files identical between the fix commit, inspected main and the worktree. `current-17-attributes.txt` enumerates every corrected site; `current-six-sources.sha256` pins the inspected files. No additional product patch is required for the reported defect.

## Existing local evidence and limits

`root-existing-evidence/committed-pf-build.log`, retained from fix commit b83136cd, records a successful Release/net10.0 PresentationFramework build, zero warnings/errors, 57.99 seconds. The existing root `artifacts/framework-enums-v231/build.log`, copied as `root-existing-evidence/build.log`, records a later Release/net10.0 PresentationFramework build with zero warnings/errors, 49.25 seconds. Its before-source manifest and after-check receipt include all six unchanged corrected files. The v231 build was over root's current mixed worktree, which includes additional uncommitted work; it is not a pristine build of main9dcec15e. Source and build-input pins are retained verbatim alongside the log.

These local logs support successful Linux/net10.0 compilation of the corrected PresentationFramework source. They do not establish a fresh Windows build, all-target-framework solution, package completeness, dashboard publish, dashboard TUnit/runtime or external Servo behavior after the fix. No compile, test, commit or push was run by this triage agent, and no production source was edited. Root's independent consumer validation remained separate.

## Next verification and documentation handoff

A new external run should freeze a source containing b83136cd, preserve both host identities/SDK versions/source tree and raw logs, and execute the existing native/adapter, full Release solution, fresh SDK pack, dashboard publish and TUnit application probe. Report warnings/errors and package provenance, and retain any new failure separately. Current report omits the original host raw logs, TRX, coverage and exact current OS/SDK versions; the older embedded report's OS/SDK details must not be silently attributed to this new run.

A documentation follow-up may update docs/runtime-build-reports.md and the report index after root acceptance: record Windows checkout resolution as externally verified, the CS0234 source correction as already committed and locally compiled, and full Windows/all-TFM package/dashboard recovery as pending a fresh external report. Preserve the five earlier external Servo failures; this report supplies no new engine or trace evidence. Do not describe publication after the fix as testing the fix.

Read-only review recipe (no builds):

```sh
git show 478f97a3220524302248086eea7f832231d6a909:docs/runtime-issues/LiveTestingErrors.md
git show -s --format=fuller 478f97a3220524302248086eea7f832231d6a909
git diff 36059808ce942e435b92170d9171fb00a9f84c1a b83136cd -- src/RPF.PresentationFramework/CustomPopupPlacement.cs src/RPF.PresentationFramework/GridLength.cs src/RPF.PresentationFramework/MediaElement.cs src/RPF.PresentationFramework/PasswordBox.cs src/RPF.PresentationFramework/ToolTip.cs src/RPF.PresentationFramework/ToolTipService.Hover.cs
git merge-base --is-ancestor 36059808ce942e435b92170d9171fb00a9f84c1a b83136cd
git merge-base --is-ancestor b83136cd 9dcec15e
sha256sum -c validation/DashboardBuildReports/2026-10-17-478f97a3/current-six-sources.sha256
```

The external report's exact build reproduction commands remain in LiveTestingErrors.md. This triage does not claim to reconstruct the exact local producer invocation from its output-only logs.
