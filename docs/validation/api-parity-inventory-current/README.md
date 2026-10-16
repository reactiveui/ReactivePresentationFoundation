# Current reviewed API declaration snapshot

This read-only metadata refresh uses the validated DispatcherOperation Events
18-product closure. Product execution parent is `36674ea9a290e58c37da49c849952f8d474aadc7`;
publication is `aee78ede868c6a289b9aecf5ae306250cefe3056`. The browser-guide-only
publication continuity was established by the root feature receipt. This audit
performs no product build, runtime execution or platform certification.

`inputs-expanded.json` pins every current candidate DLL's absolute path, byte
length and SHA256, plus all 18 snapshot products. The other 12 products are also
scanner evidence inputs, alongside the exact product ledger, 538-producer ledger,
current control ledger and executable/source identities. All 22 reference records
are byte-identical JSON to the frozen planner inputs: Microsoft.WindowsDesktop.App.Ref
10.0.13, same scopes, same sole System.Printing ReferenceAssemblyAttribute exception.
The source/product guards pass both before and after. Original input manifests
remain unchanged. Root subsequently adopts the reviewed candidate as
`docs/api-parity-worklist.json`; the preceding queue remains in Git history.

Existing C# scanner and planner exit 0; all 19 planner tests pass. Candidate graph
contains 2,428 assembly-qualified reference TypeDefs and 1,557 ordered direct
inheritance/interface/containing edges, with no cycle. Presence rises 373→378;
absence falls 2,055→2,050. The five newly present nodes are INameScope,
INameScopeDictionary, NameScope, DependencyObjectType and DispatcherOperation<T>.
`delta.json` lists every changed debt entry.

There are 37,100 reference declaration rows, including accessors and properties.
Among present types, SDK signature debt changes 4,173→4,140 and exact declaration
row debt 4,482→4,443. Including absent types, those raw counts change
31,969→31,888 and 32,278→32,191. These are row counts, never feature-completion
percentages. Nullable and custom-attribute fixes are mostly beyond this scanner's
comparison contract; the separately published feature gates remain authoritative.
A private property writer can change its raw property row despite no public
writer, and an inherited declaration can satisfy a caller without same-type
placement. Those differences require triage before implementation.

All 378 present nodes have scoped owner correctness: 372 direct definitions and
six definitions admitted through a matching WPF-owner facade forward. There are
57 raw forward rows and zero ambiguous candidate full names. This validates the
378 present identities, not every extension forward's destination or a future
runtime load. Twenty-one base, 54 encoded direct-interface and 12 type-shape
comparison flags remain; aggregate counts are unchanged, and extra interfaces
are not automatically defects. `owner-forwarder-review.json` preserves all rows.

The unmodified planner's priority order and source guard inputs remain embedded
in `worklist-candidate.json`. `priority-candidate.json` exposes eligible absent
bases; eligible means no *absent* direct prerequisite, not a certified completed
prerequisite. `fanout-present-debt.json` highlights high-impact present bases.
Concrete next reviews, working from the base upward:

1. DependencyObject: missing InvalidateProperty; GetValue, SetValue(dp,value),
   ClearValue(dp), SetCurrentValue are virtual in RPF but nonvirtual in WPF.
   Migration needs internal hooks and override-chain tests, not just flag edits.
   OnPropertyChanged's parameter is args rather than canonical e; a frozen
   separate repair is available. Freezable inherits the same named-parameter debt.
2. Existing shape branches: Visual remains nonabstract with the wrong constructor
   exposure; UIElementCollection has the wrong base. Frozen isolated repair work
   exists, but is not counted as integrated by this Events snapshot. Validate the
   actual ownership, virtual dispatch and lifecycle paths when composing it.
3. ValueSerializer: highest-fanout eligible missing XAML base, 32 transitive
   dependents and 12 declared rows, with only external System.Object prerequisite.
   Follow with XamlException, XamlReader, IXamlLineInfo and the reader/writer service
   contracts in the graph's base-first order; operational markup support requires
   separate callers and producer tests.
4. DispatcherOperation: Priority setter is missing (one method plus the property's
   companion shape row); Dispatcher itself has 33 SDK-debt rows. Preserve Events,
   Result, task identity, cancellation and queue/lifetime gates while extending it.

PropertyMetadata's apparent one-row exact debt is its private IsSealed setter;
public getter shape and effective nullability were separately established. It is
not permission to expose or remove that writer solely to silence this inventory.
RelativeSource, template ownership and broad UIElement/FrameworkElement debt remain
visible in the raw records; no queued worker output or name presence closes them.
Browser/BrowserInteropHelper rows remain excluded/user-owned.

Reproduction uses the existing [C# priority planner](../../../tools/WpfApiPriorityPlan/README.md)
and [C# metadata scanner](../../wpf-supporting-api-inventory/README.md). Build them
as those instructions specify, then use the recorded manifest with fresh output
paths:

```sh
dotnet tools/WpfApiPriorityPlan/bin/Release/net10.0/WpfApiPriorityPlan.dll self-test
dotnet docs/wpf-supporting-api-inventory/tool/bin/Release/net10.0/SupportingAudit.dll docs/validation/api-parity-inventory-current/inputs-expanded.json NEW-AUDIT-DIRECTORY
dotnet tools/WpfApiPriorityPlan/bin/Release/net10.0/WpfApiPriorityPlan.dll plan NEW-AUDIT-DIRECTORY docs/validation/api-parity-inventory-current/inputs-expanded.json NEW-WORKLIST.json
```

Exact replay needs the recorded product and evidence bytes at the manifest's
absolute paths. A new product snapshot requires a separately guarded manifest.
The original 33 MB audit and 2.2 MB candidate queue stay in the ignored artifact;
they are not copied into this compact record or substituted for the published
worklist. `candidate-outputs.sha256` preserves their identities and original
artifact-relative names, rather than acting as this directory's payload manifest.
The input, tool/source and product identities remain sufficient to identify the
reviewed snapshot without shipping executables. Scanner declaration/comparison
outputs are trusted scanner products: the execution record's manifest hash alone
does not independently authenticate their contents.

The [Events integration record](../dispatcher-operation-events-root/README.md)
retains full producer and product guard inputs and its separate 1,954 runtime
regression results; the [Events independent gate](../dispatcher-operation-events-root-independent/README.md)
retains selected actual caller, metadata, allocation and lifetime evidence. This
inventory does not rerun or extend those runtime claims.

Shell/jq were used only to assemble the ignored manifest and editorial summary.
A first summary expression failed a parenthesis syntax check; a later tool-ledger
recheck used the wrong working directory and failed to locate relative source
paths. Both were corrected without changing raw audit inputs or rerunning the
successful scanner/planner. Final tool/source, producer and product guards all
pass with explicit counts in `guard-summary.json`. Consumers need neither jq nor
Python to run the C# scanner/planner above. No new application dependency, native
build or API implementation is introduced here.

This directory is a reviewed snapshot for later worklist publication. Type
presence never certifies completion, and excluded Browser rows remain user-owned.
`files.sha256` covers every shipped payload except itself.
