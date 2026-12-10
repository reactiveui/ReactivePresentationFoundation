# RPF.Input.Manipulations

Portable BCL-only implementation of the canonical `System.Windows.Input.Manipulations` assembly: manipulation and inertia processors, parameter and behavior types, pivot, flags, deltas, velocities and event payloads.

The [actual-source acceptance record](../../docs/validation/manipulations-processors-2026-10-17/README.md) covers all **15 types and 171 strict declaration rows** against the .NET 10 baseline, advancing the earlier 74-row source slice. Three complete genuine public callers pass 7,476 inertia, 4,128 manipulation and 80 supplement observations with zero typed differences. Six focused TUnit tests pass, and all 20 changed executable files individually exceed 98% line and branch coverage. This is scoped Linux/.NET 10 evidence; native input and WPF gesture integration remain separate work.

All four runtime targets (`net8.0`, `net9.0`, `net10.0`, `net11.0`) build with zero warnings and errors. Strict .NET 8/9/11 metadata comparisons against the pinned .NET 10 baseline retain 42 BCL reference-assembly version differences each; these failures are preserved without normalization or waivers.

The earlier [twenty-one-package integration record](../../docs/validation/manipulations-package-integration-2026-10-17/README.md) contains only the older 14 Manipulator2D rows. [Verified version-538 local delivery](../../docs/validation/manipulations-package-delivery-2026-10-17/README.md) covers the expanded fifteen-type owner through the complete 21-package feed, 60 SDK cases and 50 CLI tests, with separate archive/metadata guards. Full SDK, native gesture, signing and release acceptance remain HOLD. RPF is a development preview: use matching verified artifacts and keep package versions aligned.

`ReactiveUI.RPF.Sdk` selects this package for portable `UseWPF=true` projects, including central package management. Native Windows WPF projects use the Microsoft owner. Other projects can reference `RPF.Input.Manipulations` explicitly at the matching artifact version or select it with `RPFPortablePackageReference`.

For manual input processing, create a `ManipulationProcessor2D`, subscribe to `Started`, `Delta` and `Completed`, and pass timestamped `Manipulator2D` collections to `ProcessManipulators`. Feed the resulting velocities into the corresponding `InertiaProcessor2D` behaviors and advance it through `Process`. The application supplies input, timestamps and scheduling; the assembly has no presentation, native or other RPF project dependency.

Assembly version is `10.0.0.0`, culture neutral, public-key token `b77a5c561934e089`. Public signing preserves compatibility identity and does not represent a Microsoft signature or provenance. Adapted .NET Foundation source retains `licenses/DOTNET-WPF-LICENSE.txt` and `licenses/NOTICE.txt`; packages also carry the repository MIT `LICENSE` and RPF product icon.
