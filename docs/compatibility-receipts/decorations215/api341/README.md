# Native support contracts for the ItemCollection migration (api341)

These are native-only C# controls for the uncommitted CollectionView-base migration. They are not evidence that the RPF migration builds or passes. The last validated runtime implementation remains refresh339023af620db4656ca28673985e7a3fd327dec58f9; the retained structural comparison is API34024ee7caf9a2a0d3ffb4d3dcf2d48e83e51ede801.

support/Program.cs records21 rows on each framework. It verifies cold SyncRoot's native NullReferenceException, stable SyncRoot after direct storage creation, source-mode NotSupportedException, local unsupported editable operations, retained unsupported live requests, actual source-view live/item-property capabilities, the legacy weak-listener false result, and null/no-refresh inherited Culture semantics. Both native outputs match. The source states' live support and item metadata also expose separate missing functionality in RPF's underlying ListCollectionView; wrapper delegation must remain truthful rather than fabricating those capabilities.

copy/Program.cs records nine rows on each framework, including cold no-view early return, null/rank/negative validation, warm bounds errors, incompatible array casting and projected copy. Both native outputs match. The rank error is the native ItemCollection message; actual typed-array copying retains runtime Array.Copy exception semantics.

Replay either directory in an isolated location outside repository-wide RPF build props. Build its Native.csproj with SDK11.0.100-rc.3.26522.148; execute native net10 with installed WindowsDesktop10.0.13 and native net11 with11.0.0-rc.3.26522.148. The native support worker and parent copy control built with zero warnings/errors, executed both targets, and compared identical per-program outputs. No desktop window was shown. The support fixture uses a minimal CollectionView-derived probe for the base-culture observation; it makes no assertion about CollectionView's abstract modifier.

## Pending analyzer choice

The prepared migration uses WPF's exact public parameter names and implicit interface slots. The latest production build C:/Temp/rpf-api341-build3.log reports only these naming conflicts:

| Public member | Native names | Rule conflict |
| --- | --- | --- |
| Add | newItem | CA1725 and SST1318 demand IList's value |
| Contains | containItem | CA1725 and SST1318 demand the base/interface name |
| Insert | insertIndex, insertItem | CA1725 demands index, value |
| Remove | removeItem | CA1725 demands value |
| RemoveAt | removeIndex | CA1725 demands index |

Renaming would contradict the API340 native signatures. Explicit interface bridge methods would leave the public mutation methods with different virtual/final metadata. The proposed remedy is a documented per-method suppression of only CA1725/SST1318 where reported. AGENTS.md requires the user's choice; that approval is pending. No suppression, NoWarn override or analyzer-disable build has been applied.

Production migration and caller/test edits remain uncommitted and unvalidated. New TUnit fixtures cover structural contracts, implicit interface mappings, sync-root behavior, local edit rejection, inherited culture and live-request delegation, but have not run. After approval, finish compiler/analyzer checks, run scoped and full TUnit/MTP suites, replay native API/runtime comparisons, review caller coverage, then commit implementation and checkpoint it separately. Broader cached local view, live engine/item metadata, annotation coverage and full WPF/native AOT acceptance remain incomplete.
