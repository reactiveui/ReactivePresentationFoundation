# Descriptor nullable source compatibility

This correction applies on top of the dependency-object descriptor feature.
It changes only the public declaration annotations of `DependencyObjectType`,
`DependencyObject.DependencyObjectType`, and the two new
`DependencyProperty.GetMetadata` overloads accepting an instance or descriptor.
The existing `GetMetadata(Type)` contract is outside this correction.

The pinned WPF reference is `Microsoft.WindowsDesktop.App.Ref` version
10.0.13. Its reference-bearing positions on these new members are nullable
oblivious (`Unknown`), including `BaseType`, which legitimately returns null
for the root descriptor. Only public metadata and XML documentation were
inspected; Microsoft implementation bodies were neither read nor executed.

The [unchanged caller](../../../../validation/DependencyObjectTypes/NullableCompatibility/Shared/Caller.cs)
enables nullable analysis and treats warnings as errors. Its known base
return uses `typeof(Freezable)`, whose dependency-object base exists. Its other
methods prove compilation of nullable forwarding and null inputs; these null
input methods are deliberately not executed. Runtime argument validation
continues to reject invalid inputs. There are no caller warning suppressions.

| Strict build | Result |
| --- | --- |
| Genuine WPF references | Zero warnings and errors |
| Previous isolated descriptor products | Five errors: CS8603, CS8604, three CS8625 |
| Corrected isolated products, identical source | Zero warnings and errors |

The first fixture draft also triggered an unrelated CA1812 style error for
an unused private derived class. Before product edits, that draft was replaced
with the existing public `Freezable` type and the successful genuine caller
was frozen. The reported comparison uses only that final unchanged source.

The correction uses `#nullable disable annotations` only around each affected
public declaration and restores annotations before method/accessor bodies.
Nullable warnings remain enabled. Private nullable state, implementation
bodies, interning, lifetime policy and dispatcher behavior are unchanged.
All 11 new public method/accessor rows now match the pinned reference at every
nullable position: 12 differing positions before, zero after. The independent
CLR declaration audit still finds 12 exact descriptor declaration rows, zero
missing/additional rows, and matching inheritance and forwarding.

Only `RPF.WindowsBase` and its `WindowsBase` facade were rebuilt, with strict
analyzers: zero warnings/errors in 30.61 and 12.06 seconds respectively. The
other four product families remain the frozen feature inputs. The same
genuine WPF-reference eight-case DLL passed before and after, including the
contract marker 31. The same frozen test DLL passed all 143 cases before and
after, including six descriptor scenarios covering interning, inheritance,
invalid arguments, owner metadata, threading and collectible type release.
These are isolated Linux results; the orchestrator must validate the composed
products before publication. Windows and macOS execution remains outstanding.

The caller's warmed measurements remain 120 bytes per ordinary object
construction and zero bytes per existing or new metadata/descriptor lookup.
Elapsed ticks on the shared host are diagnostic, not a performance ranking.

Reproduce the strict source check with matching runtime products:

```sh
dotnet build validation/DependencyObjectTypes/NullableCompatibility/Genuine -c Release \
  -m:1 -nr:false -p:UseSharedCompilation=false
dotnet build validation/DependencyObjectTypes/NullableCompatibility/Candidate -c Release \
  -m:1 -nr:false -p:UseSharedCompilation=false \
  -p:CandidateRuntimeDirectory=/absolute/path/to/frozen-products
```

`products-after.sha256` guards the actual 18-file candidate closure.
`source-actor-before.sha256` and the caller guards identify the original
feature source, the unchanged genuine eight-case caller, and the frozen test
module. `new-members-before.jsonl` and `new-members-after.jsonl` record the
complete bounded nullable comparison. `files.sha256` covers these curated
text receipts; binaries remain in ignored execution artifacts. The source
patch and these receipts do not claim complete WPF property-system parity.
