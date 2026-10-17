# Manipulations integration V383 — source-only proposal

Prepared 17 October 2026 against the working sources supplied by root, whose stated base is `ebb961b6`. No Git command was used to verify or change that base. This directory contains unapplied exact `apply_patch`-format patches, an independent 21-ID package contract, and the root-owned validation plan. Only this new validation directory was written. No build, test, product edit, genuine execution, Git, Python or Node command was performed.

The product already exists at `src/RPF.Input.Manipulations/RPF.Input.Manipulations.csproj`. Root has reported a strict net10 build; public API and genuine-runtime acceptance are still pending. This proposal supplies no new acceptance result and does not duplicate or change `Manipulator2D.cs`, the project scaffold, the retained upstream license or the notice.

## Promotion order

The files are separate review phases. Apply them together before producing a distributable 21-package feed; registration alone would leave inspection/release expecting 20 packages.

| Patch | Purpose |
| --- | --- |
| `01-registration.patch` | Prioritized minimum: solution discovery, explicit portable SDK dependencies in both Version and CPM VersionOverride lists, Build's package list, required package README |
| `02-package-contracts.patch` | Inspector's 21-ID contract, exact Manipulations identity and four DLL entries, Release's 21 IDs and owned-payload name, existing SDK release fixture's 21-ID contract and diagnostic |
| `03-loader.patch` | Separately reviewable addition of the canonical assembly name to existing portable-runtime resolution |
| `04-documentation.patch` | Architecture, consumer package list, license inventory, key identity documentation and conceptual current release counts |
| `05-sdk-regressions.patch` | Assertions in existing SDK evaluation cases for normal portable, CPM portable, native Windows and no-UseWPF behavior |

`source-inputs.sha256` records the shared source inputs inspected for these patches. Recheck affected source bytes before promotion and adapt contexts if root has advanced them. The patches are repository-relative; they have not been applied or exercised. Patches do not modify `Directory.Build.targets`, generator registrations, schema, existing product API bodies or assembly signing policy.

## Product and delivery contract

| Field | Required value |
| --- | --- |
| Project / package | `src/RPF.Input.Manipulations/RPF.Input.Manipulations.csproj` / `RPF.Input.Manipulations` |
| Canonical owner | `System.Windows.Input.Manipulations` |
| Version / culture / token | `10.0.0.0` / neutral / `b77a5c561934e089` |
| Exact ECMA public-key blob | `00000000000000000400000000000000`, with AssemblyFlags.PublicKey |
| Public surface | One `System.Windows.Input.Manipulations.Manipulator2D`, 14 canonical declaration rows including accessors |
| Intended runtime assets | Exactly one canonical DLL under each of `lib/net8.0`, `lib/net9.0`, `lib/net10.0`, `lib/net11.0` |
| Dependency boundary | BCL only; no PresentationCore, PresentationFramework, WindowsBase, System.Xaml, RPF engine, native, rendering or UI dependency |
| Backend exposure | SDK adds package only for portable `UseWPF=true`; both normal and CPM paths; headless explicit package remains available |
| Retained license/notice | Existing `DOTNET-WPF-LICENSE.txt` and `NOTICE.txt`, packaged under `licenses/`; common root LICENSE/icon/README conventions remain in effect |

The complete package set is the independent 21-line `expected-package-ids.txt`, preserving every current 20-package identity. Package/file/informational versions remain MinVer-controlled and aligned with the actual artifact version. No guessed MinVer version is inserted. The BCL-only project inherits all four runtime TFMs; the root-owned validation must establish that all four are actually delivered. Public signing preserves compatibility identity and supplies no Microsoft signature or provenance.

The explicit SDK dependency belongs in the two portable app/library groups beside System.Xaml. A fake PresentationCore dependency would change this leaf's graph to solve SDK delivery indirectly and is unnecessary. Neither the WindowsWpf package groups nor executable-only native/backend groups need modification. Ribbon remains optional as before. `GenerateWpfApi` is unnecessary for this handwritten 14-row cohort and is deliberately left alone, as required by V371's integration notes.

## Inspector and release behavior

`02-package-contracts.patch` validates the new package's lib DLLs through `ManagedAssemblyInspector.ValidateManipulations`: canonical name, assembly version, neutral culture, full ECMA blob and PublicKey flag. The canonical name is not added to the general supported-name allowlist. A canonical Manipulations DLL placed in a different package's inspected `lib/` payload continues to fail through that package's existing validation path.

`ManipulationsPackageInspector.Validate` applies only to `RPF.Input.Manipulations`. Its four-path set accepts exactly one DLL per required TFM, rejects duplicate canonical entries and rejects additional, renamed, case-varied or misplaced DLL paths anywhere in that package, including `tools/`, `ref/` and `runtimes/`. Non-DLL artifacts such as README, XML docs, PDBs, license files and package metadata remain governed by existing packaging rules. The standard framework inspector still runs. This change validates asset TFM paths; it does not inspect TargetFrameworkAttribute or independently prove build provenance, the 14 public rows, BCL-only AssemblyRefs or upstream runtime parity. Those are explicit additional gates in `validation-plan.md`.

Release preserves its existing `lib/` / `tools/` payload selection policy and adds the exact canonical DLL filename. Its package-set guard requires 21 identities at the planned version. The diagnostic and the existing malformed-package SDK fixture are updated together. This selector change does not validate package signature trust or alter the approved genuine System.Windows.Extensions bytes, hashes or owner policy.

## Loader decision

The canonical name does not begin with `RPF.` and is absent from `CompatibilityLoadContext.IsPortableRuntime`. Adding it there makes the existing app-local portable selection and missing-dependency behavior apply, just as for Ribbon and System.Xaml. The new leaf does not reference the compatibility host and needs no new loader dependency. This one-name mapping is directly related to the canonical assembly registration but is separated in `03-loader.patch` because it changes runtime selection policy. Root must validate app-local selection, loaded actor identity, missing assembly behavior and an unrelated dependency control before promoting that phase. A normal SDK/headless package consumer can be validated independently of the compatibility-host phase.

## Historical boundaries and outstanding work

Do not rewrite `validation/RibbonProjectIntegrationV305`, `validation/RibbonPackageIntegrationV321`, V350 profiles, the retained `0.1.0-preview.0.515` feed, their independent 20-ID arrays, evidence or reported results. Historical 20-feed results remain historical. New 21-feed evidence must use a fresh output root and a new validation identity, with the actual new package among 21 real first-party packages.

Root retains sole ownership of applying patches, builds, fresh pack/SDK restore, CLI actor compilation, tests, coverage, genuine-runtime probes and Git. The detailed delta and >=98% executable line/branch requirements are in `validation-plan.md`. This proposal contains no runnable harness or coverage receipt and makes no assertion that its patches compile, apply cleanly, pass analyzers, pass tests or satisfy the coverage gate.
