# WPF 11 window sizing oracle (in progress)

This Windows-only TUnit fixture uses the installed Microsoft .NET 11.0.0 and
Windows Desktop runtime without RPF product references. On 7 December 2026,
the Release build completed with repository analyzers enabled and no warnings.
Twelve tests passed against the genuine runtime on an STA thread. They check
runtime identity, explicit dimensions after `EnsureHandle` and `Show`, direct
`Show` with one unset axis, min/max outer-size constraints, a width change,
client content dimensions under all three content-sizing modes, and a
content-sized minimum outer width. Native
rectangles are converted from pixels using the window DPI; the tested dimensions
allow a one-DIP rounding tolerance.

The latest run report is local to
`C:/Temp/rpf-window-size-oracle-1207/results/WindowSizeWpf11Oracle_net11.0-windows7.0_x64.trx`.
An earlier Cobertura report contains no packages, and the Mtpunittestmcp
project query found no coverage for the fixture; no coverage claim is made.
The observed cases do not establish RPF behavior, other DPI settings, other
styles, or other operating systems.

This validation remains in progress. Add both dimensions unset, managed values
for unset dimensions, more constraint combinations, and state transitions
before completing the cohort. Preserve useful regression
tests under `tests/`; when validation is complete, record it in
`validation/COHORTS.md` and remove this temporary harness in the same commit.
