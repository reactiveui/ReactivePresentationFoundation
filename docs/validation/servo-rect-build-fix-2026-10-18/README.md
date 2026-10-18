# Servo presenter build correction — 2026-10-18

`ServoFramePresenter.OnRender` now qualifies `System.Windows.Rect` when calling `PushClip`. The previous unqualified type prevented compilation in the report published at `7c00bfd6699993faeb41c951e38618d610c33bcd`, against source `05f64a0d08148a7be05af5c2b6411ceaf853d058`. Coordinates and control flow are unchanged.

Local verification used integrated main `490c2267` plus this correction and the six managed API additions. The actual Servo test project built in Release/net10.0 with normal repository analyzers: zero warnings/errors, 28.286 seconds. All four existing presenter tests passed under .NET 10.0.13 on Linux. They check pixel order, scaling, clearing and replacement at unchanged dimensions.

The retained raw Cobertura report covers the Servo module. The changed method, lines 34–44, passes the 98% gate at **5/5 executable lines and 2/2 branches**. This method result does not describe whole-module coverage (reported at 1.9%). All 177 output DLL/PDB hashes matched their pre-instrumentation values after restoration.

`build/`, `tests/` and `coverage/` contain actual command receipts, logs, report, settings, selection and gate result. `source.sha256` pins the corrected source. Original absolute paths in receipts are provenance; the temporary precoverage binary archive is external, with its checksum retained. These records do not constitute a complete executable/toolchain distribution.

Corrected-source Windows runs, all four target frameworks, full-solution packaging and dashboard publication remain pending external validation. The [runtime report](../../runtime-issues/LiveTestingErrors.md) preserves the reported failures and the unresolved clipboard investigation.
