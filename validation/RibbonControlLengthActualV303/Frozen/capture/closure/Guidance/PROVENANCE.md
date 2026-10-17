# Research and input provenance

Prepared 2026-10-17. This file records inspected inputs and downloaded research; it is not execution evidence.

The canonical `validation/ApiBaselineV134/capture/references/System.Windows.Controls.Ribbon.dll` is byte-identical to `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Windows.Controls.Ribbon.dll`:

```text
42a2ea8057eb03957bdc53fb12f9824a2570c55dbcf6111f37fb7dc4bbfab448
```

The official XML documentation alongside the cached reference has SHA256 `66c74f2de89c9a92b4534ab9fb4e600537b9fcd819a88b921f70d795e64ba20f`. It names exactly `System.Windows.Controls.Ribbon.RibbonControlLengthUnitType`, including `Auto`, `Pixel`, `Item`, and `Star`; `IsAbsolute` includes Pixel and Item. All three cohort types belong to `System.Windows.Controls.Ribbon`, not PresentationFramework. The current worklist marks all three absent with 20 + 5 + 5 declaration rows. `worklist-cohort.json` is a selected snapshot of `docs/api-parity-worklist.json`, whose preparation-time SHA256 is `9329ae40d9138e67e3af19cad35bc8ee623c9dfaf4ba05098ae0179bb064a366`. This is a frozen inventory observation and not a claim about current work in other directories.

The retained genuine runtime is `artifacts/resource-reference-exception/oracle/System.Windows.Controls.Ribbon.dll`, SHA256 `892f63a39fbc2894bb92458b8541d96e0f53813991684b11d51263bfc60088fa`. Its bytes match the member `runtimes/win-x64/lib/net10.0/System.Windows.Controls.Ribbon.dll` extracted from the retained package `artifacts/reference-extension-oracle/microsoft.windowsdesktop.app.runtime.win-x64.10.0.12.nupkg`, SHA256 `68bce56d2402969d82ac77fbd2b2a54f55fda86ea060366e6ddb832353dab80a`. The package's canonical NuGet URL is https://api.nuget.org/v3-flatcontainer/microsoft.windowsdesktop.app.runtime.win-x64/10.0.12/microsoft.windowsdesktop.app.runtime.win-x64.10.0.12.nupkg . Preparation compared the retained member; it did not redownload or independently reverify the package signature. Runtime 10.0.12 and reference 10.0.13 are deliberately reported separately. No 10.0.13 runtime or Windows execution is claimed.

The following files were downloaded directly over HTTPS from dotnet/wpf main on 2026-10-17, retaining original MIT headers and LICENSE.TXT:

- https://raw.githubusercontent.com/dotnet/wpf/main/src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonControlLength.cs
- https://raw.githubusercontent.com/dotnet/wpf/main/src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonControlLengthConverter.cs
- https://raw.githubusercontent.com/dotnet/wpf/main/src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonControlLengthUnitType.cs
- https://raw.githubusercontent.com/dotnet/wpf/main/LICENSE.TXT

The GitHub commits API request for the RibbonControlLength source path returned HTTP 403. These are content-hash-pinned main downloads, not a claimed commit-pinned or runtime-version-matched source snapshot:

```text
d8e2636409445caeb127388f2729a53860bf22b6ea16271facf886ad48812199  RibbonControlLength.cs
e9376a869243a6d08d48102e0b68a23d435a4a1b29885002ac12054d4acb9ecb  RibbonControlLengthConverter.cs
d45a1dac184b493d44e9fbc285ac57a10d207f40f07e20c9cce562a100145341  RibbonControlLengthUnitType.cs
ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b  LICENSE.TXT
```

The sources use the `RIBBON_IN_FRAMEWORK` preprocessor branch for the System.Windows namespace and depend on Microsoft ribbon resources and `MS.Internal.DoubleUtil`. They are research inputs excluded from both projects. No source has been substituted for genuine runtime execution. Research suggests distinct NaN constructor rejection versus numeric converter NaN-to-Auto behavior, infinity rejection only for Star, stored Auto normalization, integer-cast hash behavior, tolerant near-one Star formatting, and `items` / `px` / `*` / `in` / `cm` / `pt` parsing. These claims remain hypotheses until root reviews genuine observations.

`input-identities.sha256` pins the inspected reference/XML/runtime/package paths. `PREPARED.sha256` pins the complete preparation source/document set. The capture script checks both, copies source/doc/reference closure, records all runtime DLL hashes plus full managed PE SHA256/MVID/reference identities and native PE hashes, and compares before/after inputs. The root executor remains responsible for validating genuine availability, expected API errors, observed behavior, and any later product replay.
