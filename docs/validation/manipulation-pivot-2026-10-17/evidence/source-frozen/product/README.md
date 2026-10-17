# RPF.Input.Manipulations

Portable implementation of `System.Windows.Input.Manipulations.Manipulator2D` and the inertia parameter and behavior types in the canonical `System.Windows.Input.Manipulations` assembly.

The source supplies `Manipulator2D` and its 14 strict declaration rows, plus the 42 rows of `InertiaParameters2D`, `InertiaExpansionBehavior2D`, `InertiaRotationBehavior2D` and `InertiaTranslationBehavior2D`. The inertia behaviors preserve default float bits, finite/range validation, rejected-setter state, signed-zero equality and desired-target/deceleration reset behavior. The base is abstract with an internal constructor; the three behaviors are sealed.

The [inertia validation record](../../docs/validation/inertia-behaviors-2026-10-17/README.md) establishes strict metadata in both comparison modes, 4,492 exact ordered genuine-oracle rows and coverage of all five complete new source files on Linux/net10.0. This is source and actual-actor acceptance. The earlier [twenty-one-package/525-row integration record](../../docs/validation/manipulations-package-integration-2026-10-17/README.md) contains only the older 14 Manipulator2D rows; it does not establish delivery of the new quartet in packages or across all target frameworks. Manipulation and inertia processors, events, native manipulation and gesture handling remain unsupported.

RPF is a development preview. Obtain matching packages from a verified release artifact or a local feed and keep all RPF package versions aligned. The runtime target frameworks are `net8.0`, `net9.0`, `net10.0` and `net11.0`.

`RPF.Sdk` adds this package to portable projects with `UseWPF=true`, including projects using central package management. Native Windows WPF projects continue to use the Microsoft owner. Without `UseWPF=true`, reference `RPF.Input.Manipulations` explicitly at the matching artifact version, or use `RPFPortablePackageReference` in a project that selects between backends.

The assembly version is `10.0.0.0`, culture is neutral, and the public-key token is `b77a5c561934e089`. Public signing preserves compatibility identity and does not represent a Microsoft signature or provenance. The implementation depends only on the BCL and has no presentation, UI, native or RPF project dependency.

Adapted .NET Foundation source is covered by the accompanying `licenses/DOTNET-WPF-LICENSE.txt` and `licenses/NOTICE.txt`. The package also includes the repository MIT `LICENSE` and RPF product icon.
