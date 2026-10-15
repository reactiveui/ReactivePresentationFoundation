# Current root integration: independent caller and allocation checks

This Linux x64 check covers the dependency-property identity feature integrated
on parent `990090c4b1ae26272dd070d9a23b593b48fa8318`, including the canonical
`ValidateValueCallback` declaration correction. It uses the final root
`products002` closure, not the earlier identity-only build or the historical
worker candidate described in the parent guide.

The actual updated WindowsBase owner is
`45bbddcd8deb3479d161c7de015eb6f81cd5127df9c8e93d27e38832c1ceed0b`;
PresentationFramework is
`f715114e9c63b84b9ee4f04c7a99f1f4929dc4e60d31c2f61a0981b8f8fcbcaf`.
The before products are the frozen main IsSealed integration: WindowsBase
`af37ceb9b39164c2409798309de5eede07cf10e37913b330a98aeefcecc74b2c`
and PresentationFramework
`77ecc60f2db48d8fbb761193e025a18605079037a0ae0340d0e3312bdc6b812f`.
Both copied runtime closures contain all 18 products, with their managed
dependencies, and have 66 files each. All copies have distinct inodes. The 22
files shared with main's frozen Sealing presentation runtime match its bytes;
the complete 18-product baseline is separately checked against its main ledger.
Unused retained compatibility fixtures in the small managed closure are not
additional test results.

The original observer DLL remains unchanged:
`de99923131e0b806f5ad93b8d06084d4bde58ca0a43c3b9dacd051576601afdf`.
It executes the same genuine WPF-reference caller DLL
`87cc08bec35f1c3a07aa9171db2785a3f31aa129f507c2690e55ce4db21e6aa9`
before and after integration. The actual RPF SDK additionally compiles the same
physical `IdentityCalls.cs`, hash
`4535737b4afc65a6f876e4552061b2c2b579b500cc4850c4a58b352c069a98b4`.
Its new DLL hash is
`de543b6b1a66b0e9be0c67de1fed96a8ae6805b92f6a321e4de2e209c9c1608e`.
The strict SDK build passes with zero warnings/errors; its 172 resolved references
include the six actual `products002` assemblies. The source and resulting binary
hashes are distinct evidence.

| Unchanged genuine call | Main before | Current genuine | Current SDK |
| --- | --- | --- | --- |
| `Common` read/write and validation control | 31, exit 0 | 31, exit 0 | 31, exit 0 |
| `Index` registration/owner/metadata identity | MissingMethod, exit 2 | 31, exit 0 | 31, exit 0 |
| `TypeOnly` CLR checks without validator calls | MissingMethod, exit 2 | 31, exit 0 | 31, exit 0 |
| `Representations` string/hash checks | 1, exit 1 | 31, exit 0 | 31, exit 0 |

The supplemental, previously built private-context observer reruns the eight
successful current genuine/SDK entries. Each receipt records marker 31, unchanged
caller bytes, actual loaded assembly paths/hashes and the FrameworkElement
inheritance chain's actual DependencyObject owner. Every loaded candidate actor
is in the private context, including WindowsBase `45bbddcd…` and
PresentationFramework `f715114e…`. These ownership checks supplement the original
observer; they are not extra unique test cases.

The same frozen genuine allocation actor runs 128 warm-ups and 4,096 measured
operations on each runtime. All available cases have numeric exit 0, unchanged
thread, a live sink and zero generation-0 collections in this observation.

| Operation | Main before, B/op | Current, B/op |
| --- | ---: | ---: |
| DependencyObject construction | 120 | 120 |
| Warm GetValue | 0 | 0 |
| Warm IsValidValue | 0 | 0 |
| Registration, including name, metadata and inventory growth | 1071.029296875 | 1079.029296875 |
| Warm IsValidType | unavailable, exit 2 | 0 |
| Warm GlobalIndex | unavailable, exit 2 | 0 |
| Hash/string representations | 0 | 0 |
| Allocation positive control | 4120 | 4120 |

Registration increases by 8 bytes per property in this actor. No per-object
construction or warm lookup allocation increase was observed. Baseline missing
methods are exceptions, not zero-byte observations. Raw elapsed ticks and clock
frequency remain in each JSON; shared-host timing does not certify throughput,
CPU optimization or comparison with native WPF.

The separate reviewer's unchanged [metadata payloads](metadata/final-summary.json)
are copied with their original manifest. Four new method/accessor declarations
and the GlobalIndex property match the genuine public metadata, including
slots, recursive nullable positions and noncompiler attributes. The corrected
ValidateValueCallback type, constructor and three generated delegate methods
also match; its `value` reference position is Unknown. Existing IsValidValue's
Nullable `value` parameter remains unchanged from the main Sealing baseline.
That existing declaration is not claimed as an exact WPF nullable match.
Only public reference metadata was inspected; no Microsoft implementation body
was read or executed.

[Guards](guards/) record successful before/after checks of all 18 final root
products, 521 producer inputs, both complete 66-file private runtimes, seven
observer/caller files and 11 actor/source inputs. Additional SDK project-local
build imports, compiler DLL and resolved-reference hashes are also checked.
The classifier verifies actual markers, exception kinds and numeric process
exits rather than inferring success from file existence. The copied metadata
manifest passes both before and after copying.

The [setup logs](setup/) preserve two distinct unsuccessful SDK attempts: the
first passed a compiler directory instead of its DLL; the second exposed two
CS8605 diagnostics from the old Nullable validator input. The caller source was
not weakened. The canonical delegate correction fixes those diagnostics, and
[sdk/source-sdk-build003.txt](sdk/source-sdk-build003.txt) is the final successful
build. Original root logs remain untouched.

The orchestrator separately reports the final coherent regression runs:
176 freshly compiled WindowsBase tests, 1,488 retained Presentation tests and
159 retained Skia tests, all passing with zero failures/skips (1,823 total).
Those reports are in [the root integration records](../root/); they were not
rerun or double-counted by this independent observer. Earlier worker and
identity-only stage results remain historical.

The retained `run-current.sh.txt` and `classify.sh.txt` document exact local
staging and invocations; their artifact paths describe this integration epoch.
The reusable fixture and observer sources remain under
[validation/DependencyPropertyIdentity](../../../../validation/DependencyPropertyIdentity).
No browser or native component was changed. Windows/macOS execution, native WPF
behavior, unrelated APIs and full WPF parity are outside this result.

`files.sha256` hashes this directory's payloads relative to this directory,
excluding the manifest itself. No binary runtime or multi-megabyte test report
is redistributed in this bundle.
