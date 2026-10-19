# Collection View Parity — 2026-10-19

> Historical evidence. This receipt records the earlier explicit-source collection-view slice and preserves the gaps known at that point. It is superseded for current `CollectionViewSource.Source` binding and slash/current-item support by the [master-detail evidence](../collection-view-master-detail-2026-10-19/README.md); the original observations below are intentionally unchanged.

This receipt validates the shared-source [CollectionViewWorkspaceSample](../../../samples/CollectionViewWorkspaceSample/README.md) against genuine Windows WPF and Portable RPF on Windows, WSL2 X11/XWayland, and WSL2 native Wayland.

The unchanged application sources compose two independent workspaces. Each workspace shares one explicit `CollectionViewSource` view across a `ListBox`, `ComboBox`, and current-item detail binding while retaining the source's stable default view. The deterministic scenario covers default-view identity, explicit-view independence, filtering, multi-key sorting, currency, `IsSynchronizedWithCurrentItem`, nested detail bindings, nested `DeferRefresh`, add/move/replace/remove notifications, explicit refresh after item changes, and workspace isolation.

## Evidence

| Route | Strict build | Deterministic receipt | GUI inspection |
|---|---:|---:|---:|
| Windows WPF | Pass | `RPF_COLLECTION_VIEW_RECEIPT PASS` | Pass |
| Windows Portable RPF | Pass | `RPF_COLLECTION_VIEW_RECEIPT PASS` | Pass |
| WSL2 X11/XWayland | Pass | `RPF_COLLECTION_VIEW_RECEIPT PASS` | Pass |
| WSL2 native Wayland | Pass | `RPF_COLLECTION_VIEW_RECEIPT PASS` | Pass |

All four routes completed strict analyzers-as-errors builds with the same deterministic result. Exact receipts are available for [Windows WPF](windows-wpf.txt), [Windows Portable RPF](windows-rpf.txt), [WSL2 X11/XWayland](linux-x11.txt), and [WSL2 native Wayland](linux-wayland.txt). GUI evidence is captured for [Windows Portable RPF](windows-rpf.png), [WSL2 X11/XWayland](linux-x11.png), and [WSL2 native Wayland](linux-wayland.png).

## Compatibility boundary

This increment intentionally reports `CanGroup == false`: group hierarchy maintenance and grouped container presentation remain a portable compatibility gap. Live shaping, editable collection transactions, slash (`/`) binding paths, and declarative `CollectionViewSource` resource grammar also remain follow-on work. These are not Windows-only features.

Actual Windows UI Automation providers, HWND hosting, and shell/COM facilities remain Windows-only integrations. Portable RPF must instead preserve the equivalent in-process collection, selection, visual, and input behavior exposed by this sample.
