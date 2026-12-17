# RPF organisation migration and context-free restart handover

This is a historical handover. The obsolete `tools/GitHubCleanup.cs` and
`tools/GitHubCommit.cs` utilities mentioned below have since been removed.

| Checkpoint item | Value |
| --- | --- |
| Handover date | 20 October 2026 |
| Source repository | `https://github.com/ChrisPulman/ReactivePresentationFoundation.git` |
| Destination organisation/repository | Not provided yet; set this during the GitHub transfer |
| Default branch | `main` |
| Parity baseline before this handover commit | `d0f1997096667e9cafa55553754355f54aa86007` |
| Baseline tree | `b61ed10f71f40d6f3a8be8b6460c41b85fe5fa5a` |
| Runtime-report branch | `CP_dashboard-runtime-reports` at `aa862853063a3b9eff8b8a6c11683df9d8f8616d` |

The final migration checkpoint is the unsigned `main` commit containing this file. After cloning, run `git log -1 --format='%H %G? %s'` and require the signature status to be `N`. The code and evidence baseline immediately before that documentation-only commit is the SHA above.

## Product goal and acceptance standard

Continue RPF toward the highest practical cross-platform WPF API and behavioural parity using C# and Rust. Python is permitted only for the Certum signing requirement. Declaration counts are triage data, not completion percentages. A parity slice is accepted only when its assembly owner, public/protected API shape, behaviour, source and binary provenance, package consumption, and tested platform limits are explicit.

Preserve these operating rules:

1. Use `gpt-5.6-sol` with `xhigh` reasoning for root orchestration and agents. Use a fresh agent for each technical task and a separate fresh agent for its documentation follow-up.
2. Agents work in isolated exact-base clones and return patches, manifests, hashes, and bounded evidence. Root alone integrates, runs authoritative gates, stages explicit paths, commits, and pushes.
3. Commit verified technical sections directly and unsigned to `main`, push immediately, then create and push a separate documentation commit. Never use `tools/GitHubCommit.cs` for parity integration.
4. Never use `git add -A` or `git add .` in a dirty shared checkout. Fetch immediately before integration and reconcile any remote advance without rewriting `main`.
5. New production and validation-tool executable files require at least 98% whole-file line coverage and 98% branch coverage. Record branch N/A only when the raw branch denominator is zero. All focused new tests must pass.
6. Run broad existing suites, the full solution, and existing examples no more than once per rolling hour. Record UTC time, source SHA, command, platform/framework, counts, and exit code.
7. Keep analyzers, nullable checks, warnings-as-errors, and `RUSTFLAGS=-D warnings` enabled. Do not suppress a failure to pass a gate.
8. Keep claims bounded: metadata is not behaviour, package contents are not execution, a reference compile is not a genuine-runtime run, and one operating system does not establish another.

## Current accepted parity state

The latest accepted sections on `main` are:

| Commit | Scope and retained result |
| --- | --- |
| `acb1183633c2e81e3f34043928c7752241302ca7` | InkCanvas selection-editing analyzer repair. Strict integrated net8 build 0 warnings/errors, focused net10 build 0 warnings/errors, 6/6 focused tests, 29/29 checksum entries. |
| `cbe93d96bed098222404bb69543689d095841490` | Documentation follow-up for the InkCanvas repair. |
| `501d88f679cf7f7083fbc7560fa3ef2695030f90` | `System.Windows.Input.KeyboardEventHandler` parity. Exact owner/delegate metadata, genuine WPF caller, package callers, source callers, 159 mutations, and focused tests passed. |
| `58495d1cc1e4a456d663a45085804d05500fbe46` | KeyboardEventHandler parity documentation. |
| `c297627f93a07296be8112a14cd88c63779b8a9a` | KeyboardEventHandler test analyzer repair; strict net10 build 0 warnings/errors and focused tests 2/2. |
| `51c9db771392bb042a6a5eb9da4955b483b878b1` | Documentation follow-up for the KeyboardEventHandler analyzer repair. |
| `710aa81928a6fb5f3588e46781d2b80d6a82dbbf` | `System.Windows.Media.Imaging.BitmapMetadataBlob` parity. Owner/metadata/source/genuine/runtime/package/caller/mutation gates passed. Product coverage 5/5 lines and zero branch points. New validation-tool union coverage 282/283 lines (99.65%) and 155/156 branches (99.36%). |
| `d0f1997096667e9cafa55553754355f54aa86007` | BitmapMetadataBlob documentation and 29-path evidence manifest. |

All commits in that table were created unsigned (`%G? = N`). The external commit `c2b50a0b0def4242e48b43f89cf64958f640b189` between the Ink technical and documentation commits added the UserControl parity harness and WPF parity matrix; its authoring boundary must remain distinguishable from adjacent section evidence.

The most recent focused acceptance facts are:

- KeyboardEventHandler focused tests: 2/2; its delegate has no executable body, so line/branch coverage is N/A.
- BitmapMetadataBlob focused tests: 16/16; product 5/5 lines, zero branches; validation tool 99.65% lines and 99.36% branches.
- BitmapMetadataBlob strict main builds: net8, net9, net10, and net11 all passed with zero warnings/errors in the retained section evidence.
- No separately executed broad test suite or example run was added at handover closure.

## Final clean build at the stopping point

The clean source was a detached sparse checkout of `d0f1997096667e9cafa55553754355f54aa86007`. Sparse checkout omitted only documentation/evidence trees that are not solution inputs. The working source remained Git-clean.

Fresh Linux native prerequisites were built first:

```sh
dotnet run tools/Build.cs -- native --rid linux-x64
```

The command ran from `2026-10-20T10:45:40Z` to `2026-10-20T10:55:00Z` with Rust 1.99.0, two Cargo jobs, and `RUSTFLAGS=-D warnings`. It succeeded. Retained output hashes were:

| Artifact | SHA-256 |
| --- | --- |
| `artifacts/native/linux-x64/librpf_native.so` | `e1f5d7bb93aaa4e0599216811b4dab4aee8c29938482eff15824a56a0dc94c8e` |
| `artifacts/native/linux-x64/librpf_window.so` | `b56e1e34a4d3fd10e0105cddb64a0c4999b113c84937b966050ee9fa280ff7ad` |
| `artifacts/native/linux-x64/native-manifest.json` | `e8137c7f551c453aabbcfbb26fdbdc79c0aae93d6272ebe91240ac2e29a0422a` |
| `artifacts/native-tests/linux-x64/librpf_window_tests.so` | `eabac739958cdce6b91e39efd72a932b699d055895aacd4c930074c2caccd938` |

A fresh clone must create the empty `artifacts/packages` directory before solution restore because `samples/NuGet.Config` declares that local source and NuGet fails if it is absent.

The aggregate four-framework build cannot coexist on this environment's fixed 32 GB volume: it progressed through almost the entire graph and then failed on copy operations with `No space left on device`. This was an infrastructure-capacity failure, not a C# or Rust diagnostic. The authoritative clean gate therefore restored the complete assets matrix and built every solution project at net10 while leaving fixed-target projects at their declared net8/net10/net11 framework:

```sh
mkdir -p artifacts/packages
dotnet restore RPF.slnx
dotnet build RPF.slnx -c Release -m:2 --disable-build-servers -nr:false \
  --no-restore -p:TargetFrameworks=net10.0
```

The final build ran from `2026-10-20T12:08:26Z` to `2026-10-20T12:19:44Z` and passed in 11m16.25s with **0 warnings and 0 errors**. The new parity sections also retain strict net8/net9/net10/net11 evidence as described above. On a rebuilt machine with sufficient storage, rerun the unrestricted four-framework command after generating host-native assets.

## Pending parity work

Three reviewed but uncommitted technical overlays were deliberately stopped at the migration boundary. Their local packets are outside Git and will not survive an environment rebuild unless copied separately. A successor can regenerate them from the specifications and hashes below; do not treat the hashes as admission evidence after rebasing.

### InputScope

- Local packet: `/workspace/scratch/input-scope-cb-successor-v3975/pending-handover-51c/`
- Handover manifest: `b00365cd6035a6aebe4ee62447aa93fca87536458c2fb951c70473bfb380b701`
- Static packet: `8adeaa285f4f0d3103f438996dcd550874c45cded77ea55586a736a59735d784`
- Admission receipt: `174f0f6cbb1f13e3f23c40b7444e9becd3eb02e3fff7a13a91cd94f8f4a1ec8b`
- Authority manifest: `1e512cb7928d10e5349f10cffa3a640b2c1fecabed5a66e8268f2a8f49df180b`
- Scope: 31 mapped paths. KeyboardEventArgs/PresentationCore changes invalidate all owner-dependent evidence. Re-pin to current `main`, replay the overlay, and rerun the complete owner, caller, package, metadata, runtime, mutation, coverage, and strict-build closure without resuming old results.

### FileDialogCustomPlace

- Local packet: `/workspace/scratch/file-dialog-custom-place-v4022/packet/`
- Patch SHA-256: `a9ce7512c44c1f49c3ab64664cab179b5606a993b2f7c3a6b9547f8c382b36b2`
- Handover SHA-256: `ceac1a8142736e57065542f71823474e513f3e8b5a780734bc4100607ff75f68`
- Receipt SHA-256: `f10ef164f1fa8ad640da3c4e09924445f0ab6e654718a04f0b70876aa5fefc66`
- Scope: 10 paths and 272 added lines. Earlier bounded evidence included 100% line/branch coverage and strict owner/caller builds, but later PresentationCore changes require fresh exact-current owner, caller, metadata, package, and runtime gates.

### LinkTarget

- Local packet: `/workspace/scratch/link-target-v4034/sealed-packet-v4034/`
- Archive SHA-256: `c9e99fab70f6070eb30bc4ba3bddec59b0bf90e15197b14be4def42fadc0d3a3`
- Patch SHA-256: `d8f18c5d1ccf47424d8c6d997d85fddbd5e5c63c429a2f25110cd82f8afc1ab8`
- Manifest SHA-256: `ec2213307f10d65f6e08b9c0c2437ad0708723f90872ef5416a5a509ea00298e`
- Scope: 15 paths. Static replay was clean on its sealed base; all dynamic gates must be rerun after rebasing, preferably after FileDialogCustomPlace if their owner/package surfaces overlap.

Resume with one of these sealed scopes after migration validation. Assign a fresh technical agent and then a fresh documentation agent. Do not commit any overlay until every exact-current gate passes.

## Protected local work

The shared checkout intentionally remains dirty. The GitHub transfer does not preserve local changes. Before destroying or rebuilding this environment, externally archive the modified files and every in-scope untracked file with a byte manifest. No such external archive was created during this stopping task.

The three protected tracked files still have these exact hashes:

| Path | SHA-256 |
| --- | --- |
| `samples/OperationsDashboard/OperationsDashboard.App/OperationsDashboard.App.csproj` | `7a734a6ddce59e2a49aeb6a1acccfdd13b516850ebf50fdc4080a61a97adb6c5` |
| `scripts/DashboardRichTextProbe.cs` | `308a0a57cbb329068ff139fc56b8eb7540a1a124abfea580c5b0517f7a82dc7f` |
| `tests/RPF.App.Smoke.Tests/RPF.App.Smoke.Tests.csproj` | `b9551ed7d20f7d01e5de96866e2e34407bc524302e2d66f0c4d8764338e3e803` |

Immediately before staging this handover, the shared checkout reported 270 porcelain entries: three modified tracked paths and 2,329 untracked files collapsed into the remaining status entries. Visible work includes `scripts/DashboardClipboardAccessProbe.cs`, `tests/RPF.App.Smoke.Tests/DashboardClipboardAccessProbeTests.cs`, and `validation/DashboardClipboardAccessParityV1364/`. Never run `git clean`, `git reset --hard`, `git restore`, or `git checkout --` against this checkout.

## Runtime-report branch

Never merge `CP_dashboard-runtime-reports` wholesale. Inspect it read-only at an exact commit and compare its frozen source SHA with current `main`.

Latest observed report head `aa862853063a3b9eff8b8a6c11683df9d8f8616d` describes frozen source `acd26c1faa9b454b35f8636a1af1b17f63129861`. It reported 20 repeated analyzer errors from five test-source findings, all already repaired on current `main` by `acb11836`. Native helpers, Servo adapter helpers, package creation, dashboard publish, and the Linux dashboard probe passed where completed. Windows again encountered intermittent `OpenClipboard` Win32 error 5 and the Windows full build exceeded its time bound. No new current-main production C# or Rust defect follows from that report.

After the transfer, fetch and inspect the report branch:

```sh
git fetch origin refs/heads/CP_dashboard-runtime-reports:refs/remotes/origin/CP_dashboard-runtime-reports
git rev-parse refs/remotes/origin/CP_dashboard-runtime-reports
git show refs/remotes/origin/CP_dashboard-runtime-reports:docs/runtime-issues/LiveTestingErrors.md
```

For a current-main defect, assign a fresh nonblocking repair agent while root continues unrelated coordination. Root retains all integration and push authority.

## Windows capture evidence

The reviewed Windows x64 .NET 10 bitmap capture was tracked as a dated validation record, since removed from the tree and kept in Git history. Its original ZIP SHA-256 is `983b7a3d305d2692108949c9475ae53d6024a2ef2f59dada60d0b4559e8f2203`. The capture source was `31ebb9a38d2808ad6df18bcfe4df8b3fb2863765`; the host receipts identify Windows `10.0.26300`, X64, and genuine Windows Desktop runtime `10.0.13`. When restoring the capsule from history, verify its `SHA256SUMS`. It is a native oracle corpus, not standalone RPF acceptance. GitHub Actions had no credit at the stopping point, so local Windows capture was used.

## Rebuilt-environment bootstrap

The selected SDK is `11.0.100-rc.2.26504.105` from `global.json`. Runtime projects target net8, net9, net10, and net11. Use Rust stable; the retained Linux native build used Rust 1.99.0. Linux native compilation requires X11, Wayland, and xkbcommon development packages. Runtime UI checks additionally require Xvfb and the repository-documented runtime/font packages.

```sh
git clone https://github.com/${NEW_ORG}/ReactivePresentationFoundation.git
cd ReactivePresentationFoundation
git fetch --prune origin
git switch main
git pull --ff-only origin main
git log -1 --format='%H %G? %s'
git status --porcelain

dotnet --info
rustc --version
cargo --version
mkdir -p artifacts/packages
dotnet run tools/Build.cs -- native --rid linux-x64
dotnet restore RPF.slnx
dotnet build RPF.slnx -c Release -m:2 --disable-build-servers -nr:false
```

If the machine has constrained storage, use a clean target-specific gate such as `-p:TargetFrameworks=net10.0`, but do not claim it as the unrestricted four-framework result. Keep recovered dirty work outside the clean clone until its archive manifest is verified.

## GitHub organisation transfer checklist

Before transfer:

- Confirm source-owner administration rights, destination permission, repository-name availability, visibility, billing/LFS limits, and Actions policy.
- Record all heads and tags, especially `main` and `CP_dashboard-runtime-reports`; also record releases, issues, pull requests, wiki/Discussions, collaborators/teams, rulesets, branch protection, deploy keys, webhooks, GitHub Apps, and security settings.
- Export names and metadata for secrets and variables without printing values. The release environment uses `CERTUM_USER_ID`, `CERTUM_OTP_URI`, `CERTUM_CERT_FINGERPRINT`, and `NUGET_USER`.
- Preserve required Actions artifacts before transfer. Existing GitHub Actions credit was unavailable at handover.
- Update the NuGet trusted-publisher OIDC binding for the new owner/repository/environment. Keep `publishNuget=false` and `createGitHubRelease=false` until destination signing and package verification pass.
- Externally archive and verify the protected local work described above.

Perform a GitHub repository transfer so issues, pull requests, releases, and repository relationships move with the repository. After transfer:

```sh
NEW_REPOSITORY=${NEW_ORG}/ReactivePresentationFoundation
git remote set-url origin "https://github.com/${NEW_REPOSITORY}.git"
git fetch --prune origin
git remote -v
git rev-parse origin/main
git ls-remote --heads --tags origin
```

Then verify branch rules, unsigned direct-push permission for the authorized root maintainer, force-push/deletion protection, Actions permissions, the `release` environment, NuGet OIDC, workflows, releases, artifacts, Apps/webhooks, and the external runtime-report producer. Run a credential-free Actions smoke check when credit is available and record its URL and exact SHA.

Audit current-facing references to the old owner in a separate reviewed migration commit. Prioritize `Directory.Build.props` `RepositoryUrl`, `tools/GitHubCleanup.cs`, `tools/GitHubCommit.cs`, editor plugins, and current package/plugin READMEs. Preserve old URLs in historical evidence when they identify the actual source.

```sh
rg -n 'github\.com/ChrisPulman/ReactivePresentationFoundation|ChrisPulman/ReactivePresentationFoundation' \
  . --hidden -g '!.git/**'
```

## Paste-ready prompt for a new session

```text
You are the root coordinator resuming ReactivePresentationFoundation after a GitHub organisation transfer in a rebuilt environment with no prior context. Read docs/HANDOVER-ORGANISATION-MIGRATION-2026-10-20.md completely before acting and verify that origin/main is the unsigned commit containing it.

Continue toward the highest practical cross-platform WPF API and behavioural parity. Use C# and Rust; Python is permitted only for Certum signing. Use gpt-5.6-sol with xhigh reasoning. Assign a fresh agent to each technical task and a separate fresh agent to its documentation follow-up. Agents work in isolated exact-base clones; root alone tests, integrates, stages explicit paths, makes unsigned direct commits on main, and pushes each verified technical/docs commit. Never use git add -A or tools/GitHubCommit.cs.

Require at least 98% whole-file line and branch coverage for every new production or validation-tool executable file, all focused tests passing, strict analyzers/warnings, exact owner/API/behaviour/package/runtime evidence, and honest platform limits. Run broad existing suites/examples no more than once per rolling hour.

First verify the transferred origin, main SHA, report branch, toolchains, GitHub rules/environment/OIDC, Windows capture capsule, and any externally archived dirty work. Inspect CP_dashboard-runtime-reports read-only and classify findings against current main. Do not merge it. Then choose one pending sealed scope (InputScope, FileDialogCustomPlace, or LinkTarget), regenerate or transfer its packet, rebase to current main, and rerun every invalidated gate before committing. Follow it with a fresh documentation agent.
```
