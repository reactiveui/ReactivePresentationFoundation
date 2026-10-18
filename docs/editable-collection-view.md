# Editable collection-view contract

`System.ComponentModel.IEditableCollectionView` describes optional add, remove,
and edit operations supplied by a collection view. RPF declares this interface
and its `NewItemPlaceholderPosition` enum directly in
`RPF.WindowsBase.Facade`, which produces the canonical `WindowsBase` assembly
identity.

Applications can implement the interface themselves. Declaring the interface
does not make an existing view editable or provide RPF's `CollectionView`
implementation, transaction storage, rollback, item creation, placeholder
management, or UI editing behavior. The interface has no inherited interfaces;
in particular, it does not inherit
[`ICollectionView`](collection-view-interface.md).

## Members

The interface declares eight properties and eight ordinary methods. With nine
property accessors, these form seventeen abstract methods/accessors. There are
no default method bodies.

| Member | Contract purpose |
| --- | --- |
| `NewItemPlaceholderPosition NewItemPlaceholderPosition { get; set; }` | Gets or sets where the new-item placeholder belongs. |
| `bool CanAddNew { get; }` | Reports whether the view supports adding an item. |
| `object AddNew()` | Begins an add transaction and returns the new item. |
| `void CommitNew()` | Commits the current add transaction. |
| `void CancelNew()` | Cancels the current add transaction. |
| `bool IsAddingNew { get; }` | Reports whether an add transaction is in progress. |
| `object CurrentAddItem { get; }` | Returns the current added item, or null when there is none. |
| `bool CanRemove { get; }` | Reports whether the view supports removing an item. |
| `void RemoveAt(int index)` | Removes the item at a view index. |
| `void Remove(object item)` | Removes the supplied item. |
| `void EditItem(object item)` | Begins an edit transaction for the supplied item. |
| `void CommitEdit()` | Commits the current edit transaction. |
| `void CancelEdit()` | Cancels the current edit transaction. |
| `bool CanCancelEdit { get; }` | Reports whether a pending edit can be canceled. |
| `bool IsEditingItem { get; }` | Reports whether an edit transaction is in progress. |
| `object CurrentEditItem { get; }` | Returns the current edited item, or null when there is none. |

The `object` positions retain the canonical nullable-oblivious annotations.
For example, `CurrentAddItem` and `CurrentEditItem` can return null even though
their declarations use `object`. This is not a new non-null guarantee.

The implementer supplies the behavior behind each capability and transaction.
The declaration alone does not establish exception behavior, transaction
ordering rules, change notifications, or rollback of an item's property values.
Consumers should use the capabilities and state reported by their supplied
implementation.

## Placeholder position

`System.ComponentModel.NewItemPlaceholderPosition` has an `Int32` underlying
type and three named values:

| Value | Number | Meaning |
| --- | --- | --- |
| `None` | `0` | No new-item placeholder. |
| `AtBeginning` | `1` | Placeholder at the beginning of the view. |
| `AtEnd` | `2` | Placeholder at the end of the view. |

These values describe a requested position. The enum does not create a
placeholder object, and setting the interface property has no RPF-supplied
implementation in this declaration unit.

## Ownership and validation scope

Both types are direct public definitions in the facade's output:
`WindowsBase, Version=10.0.0.0, PublicKeyToken=31bf3856ad364e35`.
They add no type forwarders and do not change the existing `ICollectionView`
forwarder. They do not follow the physical-owner arrangement described for the
older [collection-view capability interfaces](collection-view-interfaces.md).

The [collection-view contract validation record](validation/collection-view-contracts-2026-10-18/README.md)
records checks against the captured v1817 candidate snapshot. Root validation
reported a strict build with zero warnings and errors, full canonical metadata
comparisons for both types, direct-owner PE checks, and successful genuine-reference
and SDK caller dispatch. The PE checks found seventeen abstract
methods/accessors, eight properties, and the three enum values, with zero
production IL bodies.

The retained checks also cover the baseline assembly guard, semantic mutation
rejection, whitespace acceptance, the expected `CS0535` compile failure for an
implementer missing `CancelEdit`, and missing-file, bad-hash, duplicate-entry,
and extra-entry candidate guards. The restored candidate passed its positive
guard check. These results apply to that captured candidate snapshot; they do
not establish an exact Git revision. Dispatch through the application-owned
fixture implementer demonstrates the declaration contract, not production
collection-view editing behavior.

The production additions contain zero executable method bodies.
Production line and branch coverage are **N/A**, not a percentage. Native
editing behavior and a production collection-view engine are outside this unit.
