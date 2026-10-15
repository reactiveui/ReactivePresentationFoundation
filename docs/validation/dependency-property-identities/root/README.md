# Current identity integration

Parent `990090c4b1ae26272dd070d9a23b593b48fa8318` includes the preceding descriptor,
serialization, sealed-state, namescope, resource, binding and dispatcher-lifetime
foundations. The patch preserves the newer metadata overloads and collectible
type cache policy.

WindowsBase, its facade, PresentationFramework and the fresh WindowsBase actor
build with zero warnings/errors. Final actual product hashes are:

| Product | SHA-256 |
| --- | --- |
| RPF.WindowsBase.dll | `45bbddcd8deb3479d161c7de015eb6f81cd5127df9c8e93d27e38832c1ceed0b` |
| PresentationFramework.dll | `f715114e9c63b84b9ee4f04c7a99f1f4929dc4e60d31c2f61a0981b8f8fcbcaf` |
| WindowsBase.dll facade | `9ada9e11d687eeb5b27f2416e375df4464d880b68e91cf254066393fee8b7f04` |

The other three managed families are retained unchanged. `products002.sha256`
covers all 18 DLL/PDB/XML files. The producer ledger covers 518 source/project
inputs across six families, plus the event schema, C# generator and build
target: 521 entries. All retain their hashes after testing.

| Linux actor against final products | Compilation | Passed | Failed / skipped |
| --- | --- | ---: | ---: |
| WindowsBase | Fresh strict build, seven new identity/type/lifetime/reentry cases | 176 | 0 / 0 |
| Presentation | Retained current sealed-state/serialization actor | 1,488 | 0 / 0 |
| Skia | Retained current rendering actor | 159 | 0 / 0 |
| **Total** | | **1,823** | **0 / 0** |

These are final `run003` results after the callback correction. All three
complete staged runtimes retain their hashes. Immutable dependencies are
hardlinked; candidate products are copied separately. Logs, numeric exits,
actor hashes and TRX hashes/counters accompany this record. Full current TRX
files remain ignored local artifacts.

New public identity declarations match genuine WPF slots, parameter names,
nullable trees and noncompiler attributes. A second audit matches the
`ValidateValueCallback` type and all four generated delegate methods. Existing
`IsValidValue(object?)` annotations remain unchanged from the preceding baseline;
that annotation difference is outside the matched new-member claim. The
metadata probes do not read Microsoft bodies or execution-load references.

The same physical genuine-reference caller builds through the actual RPF SDK
with zero warnings/errors in 2.68 seconds (`source-sdk-build003`). Both its
frozen genuine DLL and fresh SDK binary pass four entries in private RPF
contexts. Against the exact parent closure the genuine DLL retains its missing
identity/type members and previous string-result failure; the existing
validation control passes before and after. Supplemental receipts identify
actual loaded owners and hashes. See [independent evidence](../root-independent/README.md).

Strict SDK admission exposed generated `ValidateValueCallback(object? value)`
rejecting two unchanged unboxing callbacks with CS8605. Only that schema
declaration is replaced by a handwritten C# delegate with the canonical
nullable-oblivious header. No callback execution code changes. Nullable
warnings stay enabled; the original caller has no added suppression or `!`.

Earlier setup failures remain recorded: `presentation-run001` named a
nonexistent test DLL, and `source-sdk-build001` passed a compiler directory
instead of its DLL. Corrected harness arguments resolve those independently
of product changes. `source-sdk-build002` records the genuine CS8605 failures.
Initial identity-only products/builds are distinct from the final closure.

The unchanged allocation actor preserves DO construction at 120 B, warmed
GetValue/value validation at 0 B, and new warmed type/index/representation
checks at 0 B; the positive control is 4120 B. Registration increases from
1071.029296875 to 1079.029296875 B/operation, including names/inventory growth:
8 B after alignment for the per-property identity. There is no new DO field,
strong registration root or lookup allocation. Shared-host elapsed observations
do not establish CPU improvement or native WPF performance. Windows/macOS
execution and complete property-system parity remain open.
