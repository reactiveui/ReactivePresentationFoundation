# ResourceDictionary read-only compatibility receipt

This receipt records the focused contract added for `ResourceDictionary.IsReadOnly`.
The reference is dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
using the `ResourceDictionary.cs` and `StyleHelper.cs` implementations inspected
for this change (the property setter and value sealing logic around lines 342–364).

The test file is
[`ResourceDictionaryReadOnlyTests.cs`](../../../tests/RPF.Presentation.Tests/ResourceDictionaryReadOnlyTests.cs).
It covers the public getter/internal setter shape, setter transitions, local
mutator rejection order, sealing of current Freezable and Style values, value
sealing failures, `Source` side effects, and propagation to current merged
dictionaries. It also records that merged collection edits remain available and
newly added children do not inherit the parent's read-only flag.

The setter marks its own dictionary read-only before sealing local values, then
propagates the requested state by iterating the live merged collection.
An exception during value sealing therefore leaves the dictionary's flag set.
Successful transitions to read-only freeze Freezable values that can freeze and
seal Style values; clearing the flag does not reverse those value changes.
Indexing, adding, clearing, and removing local entries reject read-only state,
including no-op removes and clears. Adding or replacing a value attempts to seal
that proposed value before the mutation guard, so rejected calls may still seal
the value supplied by the caller.

Resource values are offered the dictionary's definition inheritance context
before storage guards. Shared merged occurrences repeat seal attempts, matching
WPF's traversal; a path guard prevents unbounded recursion through cyclic merges.
Merged occurrences added by a child's sealing callback are visited in that same
transition, while children added after the setter returns remain writable.

`Source` validates null and empty URIs before considering the read-only state.
For a valid URI assigned to a read-only dictionary, the URI is stored before
clearing local entries reaches the read-only guard; the source factory
is not invoked. This preserves the observed setter ordering, including the
stored URI after the exception.

The implementation also corrects the former RPF null-Source reset behavior.
Clear local entries and the merged collection explicitly when clearing resources.

Build and focused regression logs accompany this receipt.

Application/theme ownership, FrameworkTemplate sealing and general URI-backed
Source loading remain separate compatibility work. The compiled source factory
registry continues to provide its existing loading path. This receipt does not
establish complete WPF resource-dictionary or framework parity.
