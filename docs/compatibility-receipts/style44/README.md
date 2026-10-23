# Style sealing and ambient resources source receipt

Source reference: [dotnet/wpf at 4726a1a94599e1c2aa090f5326e2ca930f016c7d](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows).
This receipt records the source review and scoped Linux integration validation.

## Observable phases

`Style.cs`, `Seal`, checks dispatcher access before its already-sealed return,
validates target/inheritance compatibility, seals local setters, seals local
triggers, checks inheritance cycles, seals the current base style, makes the
current resource dictionary read-only, processes shared definition tables,
sets the style's sealed flag, then detaches dispatcher affinity.

The portable implementation retains that order with an explicit inheritance
continuation stack. It reads each next base after local callbacks and performs
shared setter processing against the live base chain after resource callbacks.
It does not use a global reentrancy guard or roll back completed phases.

`SetterBaseCollection.cs`, `TriggerCollection.cs`, and `ConditionCollection.cs`
set the collection's sealed flag before visiting children. Their `Seal` methods
do not skip traversal on a second call. Individual setters validate on every
occurrence. `Style.ProcessSetters` seals each setter collection again during
shared-table processing, including the current live inherited collections.
The portable tests count this additional validation phase.

`Condition.cs`, `Seal`, marks a condition sealed before validating it and
returns immediately on subsequent calls. Trigger classes seal their setter
collections and conditions in their respective source order. Earlier siblings
and collections therefore remain sealed after a later failure.

`Style.Resources` creates its dictionary lazily, allows replacement and null
while the style is unsealed, and makes a newly created dictionary read-only
when the style is already sealed. `IQueryAmbient` checks backing fields without
materializing resources or adding dispatcher verification. Resource callbacks
can replace resources during sealing; the replacement remains mutable when
the outer style completes, matching the source's single dictionary assignment.
Resources already provide their own locking; this work adds no synthetic
cross-thread-access flag.

## Scope and gaps

Portable style processing validates and applies the supported ordinary property
setters and trigger definitions. It does not reproduce WPF's internal property
value tables, event-dependent tables, resource-dependent sorting, event setters,
trigger actions, namescope lookup, or per-target expression allocation.
Named setter targets are rejected in ordinary styles; actual template trigger
validation retains its existing separate named-target allowance. Binding setter
values and values requiring unsupported per-instance creation remain explicitly
unsupported by the existing Setter implementation.

The continuation stack avoids recursive `BasedOn` sealing. Other consumers,
including existing `CollectValues`, can still recurse when applying inheritance.
Cycle checks use reference identity while every visited instance is exactly
Style, then preserve the source stack's object-equality callbacks for derived
styles. The fast path avoids quadratic comparison work inside each ordinary
inheritance scan without invoking user hash functions. No claim is made about
arbitrary cyclic graphs introduced during resource callbacks or a complete WPF shared-table
snapshot after such mutations. The source can itself recurse indefinitely for
some reentrant cycles, so no new global guard is introduced here.

Element resource lookup currently searches element resources, ancestors, and
application resources. It does not yet search Style or BasedOn dictionaries.
`Style.Resources` here supplies storage, sealing, and ambient availability only;
integrating style resources into element lookup is a separate compatibility gap.
`StaticResourceExtension` is also absent. Existing public TriggerBase ancestry
differences remain outside this sealing and ambient-resource change.

Existing portable validation can reject incomplete triggers or empty multi
conditions more strictly than WPF's internal table construction. This receipt
does not claim those unsupported or edge paths are fully compatible.

## Validation ownership

Source-backed tests cover ambient availability, partial failure, resource
replacement, live inheritance replacement during resource callbacks, repeated
shared setter occurrences, and derived-style equality during loop detection.
The touched unassigned Setter and sealed Style errors also match the source's
exception kind and English message. Earlier application fixtures incorrectly
required derived-style equality to be ignored during sealing; their application
checks now observe canonical loop-check comparisons, while separate fixtures
verify rejection when custom equality detects a loop.

The net10.0 strict build and subsequent test-only build complete with zero
warnings and errors. Focused style, trigger, resource, template, binding and XAML
results are recorded in `tests.json` alongside their logs. These checks establish
the inspected contracts and do not establish complete Style or framework parity.

`resources-metadata.txt` compares the property against the genuine Windows
Desktop 10.0.13 reference assembly using the included C# metadata reader.
The property retains Ambient metadata and oblivious read/write nullability,
without an added AllowNull contract. The runtime metadata test verifies both
nullability states and IsSealed's getter-only shape. The enclosing Style class
still has other annotation differences, so this is not a full attribute audit.
