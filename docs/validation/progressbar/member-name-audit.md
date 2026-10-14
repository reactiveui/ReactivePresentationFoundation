# ProgressBar member-name inventory — Partial

This audit describes the guarded ProgressBar feature overlay built against base commit `f56d8fde0d0da3fabbb4abe34611aa9792bc39f8`. Against Microsoft WindowsDesktop reference metadata, the overlay removes three missing declared names for `System.Windows.Controls.ProgressBar`: `IsIndeterminateProperty`, `get_IsIndeterminate` and `set_IsIndeterminate`. The row remains **Partial** with five missing declared names:

- `OnApplyTemplate`
- `OnCreateAutomationPeer`
- `OnMaximumChanged`
- `OnMinimumChanged`
- `OnValueChanged`

The fresh source-derived audit reports 185 public types: 51 Partial, 134 Missing and zero Implemented. These audit totals are distinct from the committed compatibility JSON totals, which remain 48 Partial and 137 Missing. The separate proposed catalog correction changes only the ProgressBar row's missing-name list; its Partial status, reference member count, ancestry/native-family fields, other specialized rows and header fields remain unchanged.

The [current audit inventory](raw/current/019-progressbar-f56-metadata-guarded-inventory.json), [before hash list](raw/current/020-progressbar-f56-metadata-guarded-before.sha256) and [after hash list](raw/current/021-progressbar-f56-metadata-guarded-after.sha256) have matching source guards. The [raw evidence map](raw-mapping.json) identifies these current publication targets and keeps the earlier 1e8 pre-hook audit files labeled historical.

Member-name presence is a lower-bound inventory only. It does not establish matching signatures, protected override behavior, interfaces, automation, theme/style semantics, timing, rendering, or Microsoft WPF parity.
