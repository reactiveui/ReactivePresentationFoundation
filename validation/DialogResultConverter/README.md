# DialogResultConverter validation

This harness validates `System.Windows.DialogResultConverter` in the actual frozen `PresentationFramework.dll`. Focused tests consume the binary actor and the unchanged canonical-reference caller; they do not embed product implementation source or rebuild the product.

## Contract and independent oracle

[canonical-metadata.json](records/canonical-metadata.json) records Microsoft.WindowsDesktop.App.Ref **10.0.13** declarations. Root [metadata](records/root/actual-metadata.json) and [comparison](records/root/actual-metadata-comparison.json) establish exact complete public/protected declared signatures, constructor-aware custom attributes, flags, parameter names, interfaces and effective NRT. The converter is public and non-sealed, derives from `TypeConverter`, has a public parameterless constructor and four public virtual non-final overrides. Reference-type parameters and object returns have oblivious (`Unknown`) nullability.

[Genuine/Calls.cs](Genuine/Calls.cs) is compiled against the canonical reference. Its unchanged DLL runs against the official **10.0.12 PresentationFramework** runtime and the frozen RPF actor. The retained [official observations](records/genuine-public-oracle.json), [root actual observations](records/root/actual-observations.json) and [comparison](records/root/actual-observation-comparison.json) establish **498/498 exact matches**, with no dropped or filtered rows. Results include type/value and exception type/message/parameter name.

The matrix covers seven types including null, nine values including null and a hostile `ToString`, null and hostile contexts, and null, invariant and French cultures. It also covers inherited convenience conversions, validation and standard-value/property/instance capabilities, plus `TypeDescriptor` discovery on a custom nullable Boolean property.

Both capability overrides always return `false`. Both conversion overrides always throw `InvalidOperationException` with the exact message `DialogResult property cannot be set in markup or serialized to string.` Null destination types receive this same exception. The converter ignores context, culture and values. The custom property consumer verifies failed parsing preserves its prior value and rejects serialization; this evidence makes no claim that RPF exposes `Window.DialogResult` or implements window behavior.

[Evidence/provenance.json](Evidence/provenance.json) distinguishes canonical metadata, genuine runtime observations and public MIT [WPF v10.0.0 source guidance](https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/DialogResultConverter.cs). The retained [source](Evidence/DialogResultConverter.wpf-v10.cs.txt), [license](Evidence/LICENSE.wpf.txt) and [source-guidance hashes](records/source-guidance.sha256) preserve that guidance. No private Microsoft reflection is used. Localization beyond the installed genuine runtime satellites is not claimed.

## Focused execution and coverage

[FocusedTests/Contracts.cs](FocusedTests/Contracts.cs) contains five tests: every oracle observation; custom property discovery, failure preservation and derived virtual dispatch; null and hostile boundaries plus inherited behavior; canonical declarations and NRT; and loaded actor/caller identity against independent prelaunch pins.

The independent root [run log](records/root/actual-run.log.gz) records **5/5 passed, 0 failed, 0 skipped**. The [coverage receipt](records/root/actual-coverage-receipt.json) selects the whole `src/RPF.PresentationFramework/DialogResultConverter.cs` file from one [unfiltered actual-DLL Cobertura report](records/root/actual.cobertura.xml.gz): **4/4 executable lines (100%)**, passing the **98%** gate. There are **0 branch sequence points**, so branch coverage is **N/A**, not measured 100%. No collection inclusion/exclusion filters, source/member exclusions, line ranges or merged reports are used. Assembly-wide coverage percentages do not represent this file. Worker results remain separately under `records/worker`; root acceptance is recorded in `artifacts/root-dialog-result-review-v13.log`.

## Producer and identity evidence

The strict PresentationFramework producer [build log](records/product-build/pf-build.log) records **54.79 seconds, 0 warnings and 0 errors**. The [source pins](records/product-build/pf-sources-before.sha256), [source recheck](records/product-build/pf-sources-after-check.txt), [dependency pins](records/product-build/pf-deps-before.sha256), [dependency recheck](records/product-build/pf-deps-after-check.txt) and [actor hashes](records/product-build/actor.sha256) retain producer integrity evidence. Its frozen actor directory is `artifacts/input-culture-converters-composed-v12/actor`. The [root prelaunch manifest](records/root/actual-manifest.json) retains these identities:

| Artifact | Identity |
| --- | --- |
| `PresentationFramework.dll` SHA256 | `820eabe09d565f051a407dc6448689a374e5e855318c0a329e27ca090126fdaa` |
| `PresentationFramework.dll` MVID | `5ced638b-fb5e-4ed1-975c-9e83861d13ca` |
| `PresentationFramework.pdb` SHA256 | `dac4d60275bff459f92b772378462d434c1fe0d089b6f4a8916f231e1106eb5f` |
| Product source SHA256 | `dfcaea2e886cb1cdd959d64bddaa70c66877030ecbc2d3835c0a5ee480bd45c9` |
| Canonical caller DLL SHA256 | `1c6f9bbfd5f4e690814cfcf2a07b5e325e3ff3619cbe1803350e8b444e6501dd` |
| Canonical caller DLL MVID | `6952d716-e58c-474e-a9cd-b6154f40c0ca` |
| Canonical caller PDB SHA256 | `d4bb3b577f10021241593a361a496aa3b7ee868adea494caa064acf1b0d0e50e` |

[Launcher/Program.cs](Launcher/Program.cs) compares frozen actor/caller DLL and PDB bytes with runner copies before launching the collector, then pins SHA256, DLL MVID and source/runtime paths in an immutable manifest. The focused runtime identity test checks loaded actor/caller paths and MVIDs against those prebound values. Collector instrumentation may rewrite runner bytes during collection; pristine runner SHA is not asserted during that interval. The [restoration receipt](records/root/actual-restoration.json) records exit code 0, exact postcollector hashes for all pinned DLL/PDB files and an unchanged manifest. Frozen originals remain unchanged. [Source](records/frozen-source.sha256) and [caller pins](records/frozen-caller.sha256) are checked before and after the orchestration.

## Reproduction

Preserve the frozen actor and canonical caller DLL/PDB outputs. The shared `ChangedCodeCoverage` gate must already exist. The root rerun used this command from the repository root; it requires a fresh empty runner directory:

```bash
bash validation/DialogResultConverter/run-actual.sh \
  artifacts/input-culture-converters-composed-v12/actor \
  validation/DialogResultConverter/bin/root-actual-v13 \
  validation/DialogResultConverter/records/root/actual
```

For another run, choose new runner and record-prefix paths to preserve the root evidence. [run-actual.sh](run-actual.sh) builds only validation consumers, supplies `CandidateDir` explicitly, compares metadata and all observations, launches coverage with independent pins, checks restoration, invokes the whole-file coverage gate, rechecks source/caller hashes and compresses raw logs/report. It never builds the product actor. Initial failed preflight logs remain retained separately from the accepted root result.
