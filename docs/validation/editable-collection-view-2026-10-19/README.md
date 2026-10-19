# Editable collection-view parity evidence — 2026-10-19

This record covers the shared-source `EditableCollectionWorkspace` extension inspired by Microsoft's WPF editing-collection samples. The application XAML and C# are identical for genuine WPF and RPF; the validation project selects the backend through `RPFBackend`.

The deterministic receipt checks `IEditableCollectionViewAddNewItem` capability discovery, placeholder positions, pending items bypassing sort and filter, constructed and caller-supplied additions, commit and cancel callbacks, `IEditableObject` rollback and commit, transaction refresh rejection, committed repositioning, and view-relative removal. The runtime TUnit cases additionally cover generic type inference, WPF's guarded equality behavior, a mutable custom `IList` that reports `IsReadOnly`, unreliable `IList.Add` indexes, null additions, invalid placeholder values, external reset/removal, source replacement, local `ItemCollection` projection, transaction configuration guards, and API visibility.

## Route results

| Route | Result | Editable segment | Receipt SHA-256 |
| --- | --- | --- | --- |
| Windows genuine WPF | PASS | `editable[True]` | `7386F605281A90DEEC3ACBC2C92D03021A617989788AC776D42D3BCC10F14030` |
| Windows Portable RPF | PASS | `editable[True]` | `7386F605281A90DEEC3ACBC2C92D03021A617989788AC776D42D3BCC10F14030` |
| WSL2 X11/XWayland | PASS | `editable[True]` | `7386F605281A90DEEC3ACBC2C92D03021A617989788AC776D42D3BCC10F14030` |
| WSL2 native Wayland | PASS | `editable[True]` | `7386F605281A90DEEC3ACBC2C92D03021A617989788AC776D42D3BCC10F14030` |

Every route ended with `final=Committed,Complete,<placeholder>`. The Windows WPF and Portable builds both completed with zero warnings and zero errors under analyzers and warnings-as-errors. The self-contained Linux publish also completed with zero warnings and zero errors.

## Automated verification

- `EditableCollectionViewTests`: 10/10 passed using TUnit assertions.
- `RPF.Presentation.Tests`: 2,573/2,573 passed.
- Focused Cobertura analysis through `Mtpunittestmcp`: `ListCollectionView` 79.32% line and 70.69% branch coverage; `ItemCollection` 58.64% line and 45.03% branch coverage from the editable test slice.
- Genuine WPF oracle: .NET 10 WPF verified pending placement, callback order, capability flags, invalid operations, source mutation behavior, and committed filter/sort semantics before the portable implementation was changed.

The automated Linux routes validate native window creation, loading, layout, dispatcher execution, collection-view behavior, receipt I/O, and clean close on both WSLg backends. They do not claim physical pointer or keyboard input coverage.
