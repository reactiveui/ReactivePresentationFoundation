# PresentationCore inertia behaviors — section dossier

Status: **PENDING root validation**. This dossier records a private source/documentation proposal, not an accepted runtime or metadata result. The [behavior guide](../../presentationcore-inertia-behaviors.md) describes the cohesive three-wrapper section and its internal angle helper. Existing [2D inertia evidence](../inertia-behaviors-2026-10-17/README.md) and [processor acceptance](../manipulations-processors-2026-10-17/README.md) retain their own actor and source scope.

## Proposed change

| Item | Scope |
| --- | --- |
| Product | `src/RPF.PresentationCore/Input/InertiaExpansionBehavior.cs`, `InertiaRotationBehavior.cs`, `InertiaTranslationBehavior.cs`, `AngleUtil.cs` |
| Dependency | One new PresentationCore project reference to the existing `RPF.Input.Manipulations` project |
| Focused tests | `tests/RPF.Presentation.Tests/InertiaBehaviorContracts.cs`: 20 proposed methods, 29 expanded cases; execution PENDING root |
| Expected public surface | Three extensible public types; 33 declared public member rows excluding type rows: expansion 13, rotation 10, translation 10. Exact reference/runtime metadata comparison PENDING root |
| Coverage request | All four complete product files; no excluded ranges or exemption attributes. Intended >=98% line and branch per file; zero branch denominators N/A. Measurements PENDING root |

The production bridge imports and constructs the existing genuine 2D behavior types and uses the existing `InertiaProcessor2D`. The proposal supplies no fake engine, replacement owner, public helper or change to the engine. Tests use reflection for internal access while retaining production visibility. Adding the dependency changes the compiler closure and requires restoration and strict builds of the affected graph.

## Source authority and licensing

The pinned source authority is [dotnet/wpf](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d), WPF 10.0.13, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. The unmodified originals below are retained under `authority/`; all four come from `src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/`. The MIT repository license is retained alongside them. Proposed product headers preserve the .NET Foundation attribution and source pin.

| Retained original | SHA-256 |
| --- | --- |
| `authority/AngleUtil.cs` | `bda545e4433e101e921077a49f37d84cfa7243310cddc93423360e31a983ac52` |
| `authority/InertiaExpansionBehavior.cs` | `732fc5eed8ae4a581980d32858f1a2e8592c0747fe3fb04c72781d7aa87d15f1` |
| `authority/InertiaRotationBehavior.cs` | `854b83906f6044ac72bc283efc0cc8948aee284b057310f737079d9b92c79040` |
| `authority/InertiaTranslationBehavior.cs` | `dd5a5dbde42e90938d0b0fb20db10a4f3a1842784cf6022d6fc5a7fa04ea458d` |
| `authority/LICENSE.TXT` | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |

These hashes identify source authority, not build, execution or coverage evidence. The source proposal's `AUTHORITY-SHA256SUMS`, `PROPOSAL-SHA256SUMS`, `CONTEXT-SHA256SUMS` and `coverage-scope.json` remain in `/workspace/scratch/inertia-behaviors-v3044/` for root review; source-preparation pins do not establish actual compiler inputs or outputs.

## Root evidence required

| Gate | Current result |
| --- | --- |
| Adoption and affected graph restoration | PENDING root |
| Strict main analyzers and affected builds | PENDING root |
| Actual assembly metadata versus pinned reference and runtime authority, including attributes, parameter names and nullable-oblivious contracts | PENDING root |
| Focused test discovery/execution and exception observations | PENDING root |
| Whole-file coverage for each of four product files | PENDING root |
| Independent source/input/output binding and evidence seals | PENDING root |
| Genuine implementation execution/comparison where available | PENDING root; source inspection alone supplies no runtime result |

The proposed cases address defaults and every explicit-set predicate path, null/unset no-ops, internal constructor semantics, fallback velocities, target replacement in both directions, vector copies, scalar rejection without state changes, delayed 2D validation, float overflow/underflow and signed zero, assignment order and installation atomicity, plus both angle conversion methods. These are intended checks, not pass counts.

No claim is made for device input, public manipulation routing, gesture scheduling, Windows execution, native manipulation, package delivery or full release acceptance. Root must populate actual evidence and measured results before changing the section status. Earlier engine results must not be copied into this wrapper's pending cells.
