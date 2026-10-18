# Internal accepted property storage

The accepted-storage seam gives trusted framework code a synchronous boundary after an owner's effective store accepts a write and before post-storage Core equality or reactive observer delivery. It records a storage fact, including an equal assignment, rather than a property-change notification or proof that logical content changed.

The accepted implementation has passed the root strict build, focused runtime checks, whole-scope coverage gate and exact public metadata comparison described below. The [accepted validation record](validation/accepted-property-storage-2026-10-18/README.md) is the evidence destination. No document-cursor or native WPF parity result is claimed.

## Internal surface and owner binding

The implementation spans three production files:

- [ReactivePropertyStore.cs](../src/RPF.Core/ReactivePropertyStore.cs) adds an internal constructor accepting `Action<object, object?, object?>?`, retains it in a readonly field, and calls it at accepted assignments and successful removals.
- [DependencyObject.cs](../src/RPF.WindowsBase/DependencyObject.cs) binds the existing lazy `GetPropertyStore` factory to the owning instance's `OnPropertyStorageAccepted` method.
- [DependencyObject.AcceptedStorage.cs](../src/RPF.WindowsBase/DependencyObject.AcceptedStorage.cs) supplies the internal virtual hook, whose default implementation does nothing.

The explicit public parameterless Core constructor preserves the previously implicit public constructor. The additional constructor is internal. WindowsBase gains no public or protected API, and the seam adds no WPF public API or application callback registration. Existing friend-assembly access is sufficient; no new visibility grant is added.

Each `DependencyObject` binds its own instance method when its exclusively owned effective store is first created. The callback is installed before any write; construction alone invokes no callback. Lazy allocation and the creating-thread access check remain in place. No mutable global owner, registration map, property-name lookup or staged transaction token supplies attribution.

The `storage` argument is the exact Core `ReactiveProperty<T>` key. Internal dependency-property consumers compare it by reference with the relevant `DependencyProperty.Storage`. A shared property key across two owners does not imply shared owner identity: the bound instance determines the owner. Names, metadata and equal values are not substitutes for key identity.

## Acceptance ordering

For an admitted Core assignment, the internal `SetValue<T>(..., ref bool committed)` path performs these steps:

1. Clear `committed`, check the key and thread through `GetValue`, and retain the existing prevalidation value for public notification history.
2. Validate the requested value. Validation may invoke application code and reenter the store.
3. For a hooked store, read the actual previous stored/default value again after validation, immediately before assignment.
4. Assign the dictionary entry and set `committed = true`.
5. Invoke the trusted accepted-storage callback with the exact key and actual before/after values.
6. Run Core `Notify`, including its equality comparison and synchronous subscriber delivery.

The accepted value is readable from the store when the hook runs. A later throwing equality comparison or observer does not undo that acceptance. A later reentrant write can replace the value, but cannot erase the earlier write's acceptance. Existing exception propagation, subscriber snapshot iteration and public notification history remain unchanged. In particular, the public old-value payload keeps its original prevalidation snapshot even if validation performed a nested write; the hook instead receives the actual value replaced by the outer assignment.

The ordering guarantee applies to **post-storage Core equality** and reactive delivery. Dependency-property preparation can invoke application equality, validation, coercion, expression evaluation or other callbacks before storage acceptance. This is not a boundary before all application equality.

The existing `EnterPropertyCommit` hook runs before the write and an attempt can still be superseded afterward. A caller's `finally`, including publication release or cleanup, runs after synchronous post-write comparison or observers. Those points do not provide this accepted-storage boundary. The implementation leaves the existing publication, initialization, expression and coercion machinery intact; effective writes continue to converge on the real Core store.

## Trusted callback contract

`OnPropertyStorageAccepted` and the internal Core constructor callback must be nonthrowing, nonreentrant and free of application callouts. They must not invoke user equality, observers or other user code. This is an internal implementation/review contract, not a mechanism that catches callback failures. A violating callback could throw after storage has changed and before notification; arbitrary application code in the hook is outside the contract.

A future internal consumer may update already-known invalidation state using callback-free comparisons of known content and explicit owner/domain rules. The acceptance callback itself introduces no equality call. It supplies neither a logical-content comparison nor a document ownership policy.

## Writes, initialization and removal

| Operation or boundary | Accepted-storage callback |
| --- | --- |
| Construct an owner or store | None. |
| Successful assignment, including an equal value or explicit Core default | One for the actual write, even when Core equality suppresses notification. |
| Effective-store initialization | One if initialization reaches the write, including an equal/default write. |
| Initialization abandoned or superseded before storage | None for the abandoned candidate. A nested accepted write has its own callback. |
| Failed validation, invalid key or wrong-thread access before assignment | None for that attempted write. Validation may independently perform a nested accepted write. |
| Successful Core `ClearValue` removal | One after removal, before Core equality and notification, reporting the previous value and Core default. |
| Core `ClearValue` with no entry | None. |
| Equality or observer failure after assignment/removal | Acceptance already occurred; the existing failure propagates. |

For initialization into absent storage, `previous` is the Core key's default. It must not be interpreted as a metadata-specific default, a recomputed dependency-property value or the previous logical content. The current value can likewise reflect initialization rather than an application-originated content edit. Merely requesting observation can initialize effective storage before value replay.

A successful Core removal is certified even when the stored value equals its default: local storage disappears, the callback can receive equal before/after values, and no effective notification is required. Repeating the absent clear produces no callback. DependencyObject local-value clearing is a separate precedence/publication operation; do not equate it with removing an entry from the Core effective store. An absent DependencyObject clear does not itself certify a write, either before initialization or after observation has initialized the effective default. See [lazy dependency-property storage](dependency-property-storage.md) and [publication authority](dependency-property-publication-authority.md) for those existing boundaries.

## Validation status and scope

The focused `AcceptedStorageHookParityV1782` fixture exercises the real Core store and DependencyObject owner hook, including exact key/owner attribution, equal writes, equal-default removal, absent clears, initialization, reentrant validation, post-write equality/observer failure, superseded attempts and production binding transfer. Root recorded **17/17 passing tests** in the plain run and **17/17 passing tests** in the covered run.

The strict build completed with **zero warnings and zero errors** in 18.89 seconds. The frozen validation bundle contains six DLL/PDB pairs plus four runtime dependency DLLs: ten DLLs and six PDBs in total, with 1,129 PDB source records. The whole-scope coverage result is **23/23 lines and 14/14 branches, 100% for both**, exceeding the required 98% line and branch gates. The scope covers the full changed/new production-method union:

- Both `ReactivePropertyStore` constructors, including `_ownerThread`, `_subscribers` and `_acceptedStorage` initialization.
- Complete `ReactivePropertyStore.ClearValue<T>` and internal `ReactivePropertyStore.SetValue<T>(..., ref bool)` methods.
- Complete `DependencyObject.GetPropertyStore` and the entire new `DependencyObject.AcceptedStorage.cs` file.

The scope includes all constructor field initializers and any generated constructor/delegate/cache paths; it is not a touched-lines-only filter. Exact public metadata comparison between the before and accepted frozen bundles was unchanged: Core retained 313 leaves and cardinality 177, and DependencyObject retained 1,760 leaves and cardinality 854. Deliberate metadata mutations were rejected by the comparison.

Earlier fixture setup failures were corrected by supplying the missing `ReactiveUI.Primitives.Core` and `ReactiveUI.Disposables` dependencies and fixing a fixture cast for a property on the wrong owner. These were fixture corrections, not production behavior defects. The accepted validation record retains the detailed receipts and their limits; the focused result does not imply unreported platform or broader-suite results.

The seam implements no TextElement content invalidation, generation counter, TextContainer, document cursor, reparenting policy or inherited-iteration policy. A future consumer must establish those behaviors and their validation independently; this internal storage boundary alone establishes no cursor parity.
