# V499 source-only dependency closure adaptation

V485: Routes25Pass=true, ExactDependencyClosurePass=false. 144 failures: 64 missing Drawing.Common failures (one AssemblyRef and seven exported type paths in every role), plus 80 net11 BCL failures (40 in each role). No owner waiver or identity normalization is permitted. The generator observations retain 62 direct blockers, which differ from probe failures because the probe also traverses exported routes.

| Role | Drawing.Common | BCL |
|---|---:|---:|
| net8.0/compiler | 8 | 0 |
| net8.0/runtime | 8 | 0 |
| net9.0/compiler | 8 | 0 |
| net9.0/runtime | 8 | 0 |
| net10.0/compiler | 8 | 0 |
| net10.0/runtime | 8 | 0 |
| net11.0/compiler | 8 | 40 |
| net11.0/runtime | 8 | 40 |

The V499 utility preserves the original three reviewed package assets, canonical image, inventory, and framework directory selections. A sixth input supplies authenticated supplemental packages with explicit archive entries for every TFM and role. All packages are loaded before transitive AssemblyRef traversal; this covers Drawing.Common, SystemEvents if actually required, and further official dependencies discovered by root. Every selected physical PE identity is retained. No assembly loading occurs.

The supplemental template deliberately contains null pins and entries; it is not executable. Candidate 10.0.13 URLs are acquisition candidates, not proof of existence, content, or dependency requirements. Root must review downloaded nuspec groups and archive entries. Use net8 assets against net8 BCL and net9 assets against net9 BCL where provided. Do not accidentally choose net10 assets for all targets because the package version is 10.0.13. Compiler entries may use the actual suitable ref asset if one exists; otherwise the selected lib/runtime image must be explicit. Extensions retains its reviewed win runtime image in both roles for this diagnostic. net11 explicitly reuses the selected net10 supplemental assets, retains v10 AssemblyRefs and v11 framework images, and remains blocked where exact identities differ. Do not backfill net10 BCL images into net11 roles to disguise that condition.

No product files were changed; no build, execution, test, runtime probe, or Git command was performed by this worker.

NEXT product plan must migrate the unique System.Windows.Extensions physical owner from System.Xaml together with the portable Permissions dependency and reviewed Drawing/SystemEvents dependencies. Update owner declaration, package dependency, asset selection and payload atomically. Current physical owner remains System.Xaml until that authorized product change; this diagnostic manifest does not alter ownership.

Root subsequently fetched actual official Drawing.Common and SystemEvents 10.0.13 archives in `/tmp/foundation-portable-v501`. The populated supplemental manifest records measured archive/nuspec SHA256 and verifies archive membership for lib/net8, net9 and net10: Drawing.Common, System.Private.Windows.Core, System.Private.Windows.GdiPlus, and Microsoft.Win32.SystemEvents. Both compiler/runtime roles select those reviewed assets; net11 explicitly uses net10 assets. Exact AssemblyRefs still require root metadata probing; no successful closure is claimed. Drawing runtime support is Windows-only.

V508 source refactoring separates argument setup, reviewed archive extraction, authenticated supplemental extraction, target emission, and each exact role graph into named methods. Archive/nuspec byte equality, supplemental nuspec identity validation, path guards, duplicate ownership checks, and exact AssemblyRef identity comparison remain in place. No CA1505 suppression was added. The V425 probe project is scoped to `Probe/`, so its default compile glob does not include sibling ManifestSourceV473 or DependencyClosureV499 entry points; no exclusion is needed. Build and execution remain root-owned.
