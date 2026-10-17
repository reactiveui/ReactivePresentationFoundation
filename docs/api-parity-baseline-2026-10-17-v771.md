# WPF API declaration baseline — 17 October 2026, V771

The independently verified V770 inventory observes **752 present type names, 8,682 SDK-key matches and 8,448 strict declaration matches** with eight physical candidate assemblies. The denominator remains 22 canonical Microsoft Windows Desktop 10.0.13 reference assemblies, 2,428 reference types and 37,100 declaration rows including accessors. This is metadata evidence; zero types are certified complete, and no functional parity percentage is asserted.

| Frozen candidate scope | Present types | Absent types | SDK-key rows | Strict rows |
| --- | ---: | ---: | ---: | ---: |
| Historical-compatible six | 734 | 1,694 | 8,481 | 8,247 |
| Explicit expanded eight | 752 | 1,676 | 8,682 | 8,448 |

The six-owner comparison is unchanged. The eight-owner scope adds System.Windows.Input.Manipulations (15 types and 171 SDK-key/strict rows) and System.Windows.Controls.Ribbon (three types and 30 SDK-key/strict rows). The 18-name and 201-row increase reflects admitting these two owners into the inventory scope.

These are older frozen products from producer `f7dc8feda7e5170decdc708f80dabbb24df9d658`, version `0.1.0-preview.0.538`, with a guarded 21-package feed. The six DLL snapshots remain in `/tmp/api-inventory-v732`; two added DLLs are separately frozen in `/tmp/api-inventory-v770/owner-products`. Current-main converter and template changes are **not included in these older frozen counts**.

Input's exact original DLL was restored and matches its package entry. Ribbon uses only the exact `lib/net10.0/System.Windows.Controls.Ribbon.dll` entry from the guarded RPF.Ribbon package. Cleanup removed its original ignored output and PDB; this record makes no original Ribbon DLL-path or PDB provenance claim. Owner/source/package correspondence establishes metadata admission, not runtime load or behavioral acceptance.

SDK-key and strict matches retain the scanner's declaration contract, including assembly-independent signature type names and logical owner aliases. They do not certify raw binary identity, complete attribute/nullability parity, forwarding resolution, rendering, behavior or platform support. Historical dated snapshots remain unchanged.

The [validation capsule](validation/api-parity-baseline-2026-10-17-v771/README.md) retains bounded evidence, source recipe, negative controls and hashes. The authoritative eight-owner publication is the wrapped [summary](validation/api-parity-baseline-2026-10-17-v771/records/explicit-expanded8-V760-summary.json), whose actual candidateAssemblyCount is 8. The frozen V134 summarizer's raw intermediate still hardcodes six; its explicitly INTERNAL-labeled output is retained only for reproduction.
