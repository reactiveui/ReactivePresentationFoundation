# ContentOperations parent association

`System.Windows.ContentOperations` supplies `GetParent(ContentElement reference)` and `SetParent(ContentElement reference, DependencyObject parent)` in PresentationCore. The implementation introduced by `d73fb334` stores a real parent identity in an internal, child-owned strong reference on `ContentElement`.

A new child has no parent. Assignment preserves the exact object identity; replacement releases the previous parent and a null parent detaches. Several children can store the same parent. A live child retains its current parent, while the parent gains no child retention. Detach and replacement release the old retention; otherwise unreachable children and cycles can collect because there is no static parent registry.

Both accessors call the child's dispatcher `VerifyAccess`. A rejected foreign-thread write leaves its previous association intact. The parent can be any `DependencyObject`, including a foreign-thread object, the child itself, or another element that forms a cycle. Storing and retrieving the identity does not access the parent's members or traverse the association. Null `reference` throws `ArgumentNullException` with parameter name `reference` before child access.

These are explicit RPF candidate policies. Microsoft WindowsDesktop reference pack **10.0.13** public metadata and XML establish the utility's declaration and parent/reparent purpose; native implementation behavior for null validation, dispatcher ownership, accepted identities and lifetime policy remains unverified. Official PresentationCore execution on this Linux host is blocked by native DirectWriteForwarder/module initialization. No implementation bodies, private fields or private-member injection were used.

The recorded metadata comparison matches both the isolated module and actual product against 10.0.13: public static class flags, no constructors, method flags, return/parameter types, names, flags and default presence, plus effective `NullabilityInfoContext` read/write states. Every reference-type signature position is oblivious (`Unknown`), including the parent and `GetParent` return; `void` reports `NotNull`. Nullable annotations are disabled for these public signatures while the internal storage permits null.

The recorded actual-product run passes all six identity/replacement/detach, null validation, dispatcher rejection, arbitrary identity, retention/release and collection tests. The root rerun of its changed-code gate passes **10/10 changed executable lines**, **0/0 reported branches (percentage N/A)** at the **98%** threshold. Separately, the source-linked isolated `FocusedTests` run passes the same six tests and reports the same changed-code counts; that module is not a complete PresentationCore product. Whole-product coverage is not inferred from these focused results.

The root strict composed PresentationCore build took **22.64 seconds**, with **zero warnings and zero errors**, and includes the four InputEventRegistration source migrations. Source and dependency before/after inventories match. The frozen actual product DLL SHA256 is `2b73c6e5ae23e7e42ca6cbd976111d3915ff8ffbbd00adbbe4ba4058cd31584a`; its PDB is `72c8a556f61071e2c6ce11d53a427d60364d8b415b6bada97667e1c6b21c6a42`. The unchanged caller compiled against the genuine 10.0.13 references passes against that actual product, with before/after caller SHA256 `20cd6a48f4464837ea08b6c21d60445bf1bfc7aed1ade78daec5bc9fc930162c`.

This feature provides parent association only. Event routing, inherited properties and logical-tree integration are future work; accepting a cycle here supplies no traversal policy for future routing.

See [validation instructions and retained evidence](../validation/ContentOperations/README.md).
