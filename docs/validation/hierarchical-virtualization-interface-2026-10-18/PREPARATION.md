# IHierarchicalVirtualizationAndScrollInfo proposal — 2026-10-18

This dossier records a source proposal awaiting root validation. It does not record an accepted implementation or executed test results.

## Scope

One public interface is proposed at `src/RPF.PresentationFramework/Controls/Primitives/IHierarchicalVirtualizationAndScrollInfo.cs`; its tests are proposed at `tests/RPF.Presentation.Tests/HierarchicalVirtualizationAndScrollInfoTests.cs`. The [guide](../../guides/hierarchical-virtualization-interface.md) lists the six properties, ten accessor methods and sixteen public member rows. The four setters each have one parameter named `value`. All accessors are abstract instance members without method bodies. No inherited interface, generic parameter, event, field, constructor, default implementation or explicit genuine public attribute is added. `ItemsHost` returns `Panel` with genuine oblivious nullability.

Product changes are limited to this declaration. The existing constraints, header/item desired-size types and `Panel` are dependencies. No real control or virtualizing panel implementation is added or integrated.

## Genuine source authority

The source authority is the session's pinned WPF 10.0.13 source, dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`:

[Original IHierarchicalVirtualizationAndScrollInfo declaration](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/IHierarchicalVirtualizationAndScrollInfo.cs).

The source proposal retains the unmodified declaration and root MIT license under `authority/`, with `SHA256SUMS` covering proposal and authority bytes. Its adaptations are attribution, file-scoped namespace, XML documentation, formatting and nullable-annotation suppression; public signatures are intended to remain unchanged.

The recovery archive is `wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d.tar.gz`, with recorded SHA256 `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`. Root must retain the original source, license, hashes and actual validation receipts in the final evidence package. A source comparison is not an executed genuine-metadata comparison.

## Validation status

| Check | Status |
| --- | --- |
| Root build and focused test execution | **PENDING** |
| Nine proposed focused test cases | **PENDING**; no passes claimed |
| Genuine-reference versus candidate metadata validation | **PENDING** |
| Product executable line coverage | **N/A** — zero executable lines |
| Product executable branch coverage | **N/A** — zero executable branches |
| Native Windows/macOS validation | **PENDING**; no behavior claim |

The expected nine cases comprise one shape inspection, six property-metadata argument rows, one oblivious `ItemsHost` nullability check and one caller using every accessor through a private `HostFixture`. They are proposed, uncompiled and unexecuted in this handoff. The fixture stores values only; even a later passing fixture result would demonstrate interface use rather than a production virtualization algorithm or control integration.

No scrolling, realization, caching, recycling, layout coordination, background scheduling or end-to-end virtualization compatibility is established. Interface coverage denominators are N/A, and fixture executable code must not be reported as interface product coverage.

## Root publication requirements

Replace pending statuses only with actual root receipts. Preserve genuine source/license/hash authority and distinguish source inspection, raw metadata comparison, compiler checks and fixture execution. Link a retained validation package once it exists. This documentation preparation performed no managed execution, script execution, live repository write or Git operation.
