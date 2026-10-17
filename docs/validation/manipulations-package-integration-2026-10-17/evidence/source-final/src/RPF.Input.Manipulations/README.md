# RPF.Input.Manipulations

Portable implementation of `System.Windows.Input.Manipulations.Manipulator2D` in the canonical `System.Windows.Input.Manipulations` assembly.

The package supplies one mutable value type and its 14 strict declaration rows: a finite-coordinate constructor, identifier and coordinate properties, object equality, equality operators and the canonical hash behavior. Manipulation and inertia processors, events, gesture handling and the rest of the desktop assembly are outside its implemented scope.

RPF is a development preview. Obtain matching packages from a verified release artifact or a local feed and keep all RPF package versions aligned. The runtime target frameworks are `net8.0`, `net9.0`, `net10.0` and `net11.0`.

`RPF.Sdk` adds this package to portable projects with `UseWPF=true`, including projects using central package management. Native Windows WPF projects continue to use the Microsoft owner. Without `UseWPF=true`, reference `RPF.Input.Manipulations` explicitly at the matching artifact version, or use `RPFPortablePackageReference` in a project that selects between backends.

The assembly version is `10.0.0.0`, culture is neutral, and the public-key token is `b77a5c561934e089`. Public signing preserves compatibility identity and does not represent a Microsoft signature or provenance. The implementation depends only on the BCL and has no presentation, UI, native or RPF project dependency.

Adapted .NET Foundation source is covered by the accompanying `licenses/DOTNET-WPF-LICENSE.txt` and `licenses/NOTICE.txt`. The package also includes the repository MIT `LICENSE` and RPF product icon.
