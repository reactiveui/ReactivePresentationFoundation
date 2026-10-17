# MenuScrollingVisibilityConverterParityV1043

Focused validation of `System.Windows.Controls.MenuScrollingVisibilityConverter` and the declaration-only `System.Windows.Data.IMultiValueConverter` contract against genuine WindowsDesktop 10.0.13 metadata.

Six focused TUnit tests pass on .NET 10.0.13. Whole-converter coverage is 25/25 executable lines and 30/30 branches (100% each); the interface has zero executable lines and branches (N/A). Raw metadata equality holds independently for both types, with all 124 converter and 118 interface scalar mutation controls rejected.

Tests exercise operand validation and ordering, visibility short circuits, invariant parameter parsing, zero-range ordering, percentage clamps, floating-point tolerance, exact sentinel identity, fresh reverse-conversion arrays and a genuine-reference-compiled consumer. This is converter/interface evidence only; it does not establish a MultiBinding engine or menu integration.

See the [usage guide](../../docs/menu-scrolling-visibility-converter.md) and [sealed evidence record](../../docs/validation/menu-scrolling-visibility-converter-2026-10-17/README.md) for retained execution and provenance. Documentation assembly does not run builds or tests.
