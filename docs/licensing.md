# Licensing

The managed contract adaptations retain .NET Foundation MIT attribution from pinned WPF 10.0.13 source. The linked five section dossiers retain complete unmodified upstream source files, full MIT licenses and hashes for the inertia wrappers and AngleUtil, ValueSource and the internal enum, XML attributes, hierarchical interface and ValidationError. The packet records archive provenance without claiming a newly sealed full archive.

The six [WindowsBase enum declarations](wpf-enum-contracts.md) derive from .NET Foundation WPF commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Their dated evidence retains the unmodified upstream sources, complete MIT license and source hashes.

Reactive Presentation Foundation's independently implemented source is available under the MIT License, Copyright (c) 2019-2026 Chris Pulman and contributors, whose terms appear first in the repository's `LICENSE` file.

`LICENSE` is the canonical repository license file and the only root license file carried in every first-party NuGet package. Package metadata points to `LICENSE`. It includes notices for the actual derived metadata and native dependencies described below; compatibility goals and reference-only upstream projects do not establish included third-party content.

`src/RPF.Baml/BamlKnownTypes.cs` and `src/RPF.Baml/BamlKnownProperties.cs` contain known BAML type and property identifier names derived from Microsoft's `dotnet/wpf` `KnownTypes.cs`. That derived metadata is covered by the .NET Foundation and Contributors MIT License, reproduced in full after the RPF license in `LICENSE` and separately in `src/RPF.Baml/DOTNET-WPF-LICENSE.txt`. Its source and attribution are recorded in `src/RPF.Baml/NOTICE.txt`.

The BAML parser and hydrator are independently implemented. No Microsoft WPF parser/runtime implementation or unrelated upstream dependency code is included. Microsoft SDK-built BAML test fixtures are identified in `tests/RPF.Baml.Tests/Fixtures/README.md`.

`src/RPF.Ribbon` contains adaptations of the .NET Foundation's `dotnet/wpf` RibbonControlLength, RibbonControlLengthConverter and RibbonControlLengthUnitType source. Its upstream MIT license and source attribution are retained in `src/RPF.Ribbon/DOTNET-WPF-LICENSE.txt` and `src/RPF.Ribbon/NOTICE.txt` and included in the package.

`src/RPF.Input.Manipulations` contains adaptations of the .NET Foundation's `dotnet/wpf` Manipulator2D, InertiaParameters2D, InertiaExpansionBehavior2D, InertiaRotationBehavior2D, InertiaTranslationBehavior2D, ManipulationParameters2D, ManipulationPivot2D and Manipulations2D sources, the used finite/nonnegative/radius and pivot finite-or-NaN validation and argument-range exception paths, and corresponding English validation resources. Its upstream MIT license and source attribution are retained in `src/RPF.Input.Manipulations/DOTNET-WPF-LICENSE.txt` and `src/RPF.Input.Manipulations/NOTICE.txt`; the package includes these under `licenses/`. Retained upstream guidance and provenance are recorded in `validation/ManipulationsCohortV371/README.md` and `validation/InertiaBehaviorParityV398/Guidance/PROVENANCE.md`. The verified inertia record preserves the source attribution and bounded validation evidence; the verified pivot record and `validation/ManipulationPivotParityV413/Guidance/PROVENANCE.md` preserve the additional source attribution and bounded 18-row evidence. The processor and shared-source adaptations are additionally inventoried in `validation/ManipulationsFullIntegrationV482/SOURCE-INVENTORY.tsv`, with repair records and the actual promotion inventory linked from `src/RPF.Input.Manipulations/NOTICE.txt`. The processor acceptance record covers actual source for all 171 owner rows on Linux/.NET 10; earlier package evidence covers only Manipulator2D. These adaptations remain subject to the retained upstream MIT notice.

The native window and clipboard dependency notices, source evidence, selected licenses, and outstanding distribution reviews are documented in [native-window-licensing.md](native-window-licensing.md). The separately deployed external Servo engine is outside this package notice inventory.

The public-key metadata used for compatibility assembly identities is documented in `build/keys/README.md`; public signing does not represent a Microsoft signature or provenance.

The upstream licence is available in [Microsoft WPF's LICENSE.TXT](https://github.com/dotnet/wpf/blob/main/LICENSE.TXT). Preserve the combined notices when redistributing RPF source or packages.
