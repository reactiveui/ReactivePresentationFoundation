# Application equality after accepted storage

Native WPF 10.0.13 and 11.0.0-rc.3.26522.148 invoke application value equality after storing the incoming dependency-property value. RPF previously compared during preparation and again during typed notification. A throwing comparison consequently observed the old value and prevented the native storage result.

Application equality now runs after acceptance. Typed notification reuses that result when its previous/current identities match the owner pair; a distinct deferred typed projection retains its independent comparison. Transactions record their accepted transition before comparison can throw. Metadata receives both accepted transitions when equality performs a nested setter, while later authority-sensitive hooks retain their cancellation checks.

Callback-free identity and intrinsic scalar comparisons plan existing precommit document, layout, and ownership bookkeeping. Custom value types enter their change hook after their post-storage comparison establishes a change. Equal custom values enter no public change hooks. Scope release still certifies a distinct equal identity's actual write, and cleanup preserves the first exception.

Six new TUnit cases check comparison timing/count, the original exception, same-box suppression, typed observers, and nested metadata order. Existing binding failure/disposal assertions now distinguish preparation from accepted storage. The priority fixture retains the original coercion proposal as a separate case and also tests a proposal equal to the actual accepted value.

## Evidence

`validation-summary.json` records the strict builds, regression cohorts, complete verification runs, and package checks. `tested-source-hashes.json` records eight matching Windows/Fedora C# files and their normalized Git blobs. Both archive manifests were checked by reading every member back. Native and RPF probes are separate programs with actual assembly paths. RPF on Windows and Fedora matches four rows captured from native WPF on Windows, for both target frameworks. The native binding probe separately records modifier retirement after a comparison exception.

Raw coverage reports and unchanged class-node projections support the MTP queries. The patch covers 57 of 59 added executable lines across twelve raw reports. The two unexecuted lines return from defensive publication cancellation checks; this receipt does not claim complete branch coverage. Automatic merged guard reports are not used to inflate the result.

## Remaining parity work

Legacy FrameworkElement bindings still project their raw source through `ReadLocalValue` after modifier retirement, where native WPF projects the binding expression. This increment checks accepted raw ownership and retained binding identity without claiming that API discrepancy is fixed. Exact value-source/template ownership APIs, fallback/physical comparison controls, sentinel display, allocation measurement, broader WPF contracts, and native AOT acceptance remain open.
