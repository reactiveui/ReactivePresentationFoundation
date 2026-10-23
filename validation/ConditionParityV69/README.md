# Conditions, canonical collections and named conjunctions

Canonical source pin: dotnet/wpf `4726a1a94599e1c2aa090f5326e2ca930f016c7d`;
reference metadata: Windows Desktop 10.0.13.

Condition exposes the canonical constructors, BindingBase-valued Binding,
SourceName, XAML receivers, initialization interface and property metadata.
Its value defaults to UnsetValue and rejects all markup extensions, including
NullExtension. Source exclusivity checks apply even to a proposed null assignment.
Deferred property conversion precedes value conversion and clears attempted raw
assignments independently, retaining context until successful completion.

ConditionCollection derives from Collection<Condition>, exposes IsSealed and
checks sealing before mutation/null validation. Sealing publishes each condition's
sealed state before validation and visits in order. MultiTrigger and MultiDataTrigger
declare canonical Conditions and Setters members and markup content contracts.
Empty condition collections retain WPF's mutable-after-trigger-seal behavior.
MultiDataTrigger checks nonempty SourceName only after sealing the whole collection.
Empty conjunctions also permit setters: WPF property-value lookup starts with a
successful match and has no condition to reject it. This is distinct from WPF's
empty-condition action state; trigger actions remain outside this section.
Condition comparisons use the snapshot captured during successful trigger sealing.
Later edits to a publicly mutable empty collection do not change compiled setters
or introduce new observations. Conditions added by setter-sealing callbacks before
condition preparation do participate in the snapshot.

Runtime property conjunctions resolve and retain each actual named source, sharing
subscriptions only for identical source/property pairs. Self conditions keep their
container effective-value path. The compiler emits independent source names and
uses each named element's declared property owner, with exact scoped-name validation.
Data conditions accept explicit empty source names and reject nonempty names.

Composite condition bindings observe actual element-context leaf bindings rather
than proxy elements. Conversion, retained DoNothing values, fallback, target-null
policies, callback revisions and independent teardown are validated separately.
Untargeted condition bindings have object-valued targets; StringFormat does not
become an effective string formatter merely because it is present.

Style application records retirement failures separately from admission failures,
preserving existing property callback timing. Retired evaluators relinquish
ownership before cleanup. Failed cleanup does not recreate retired subscriptions,
failed admission retains its original exception through rollback, and request
revisions prevent an older failure from restoring over a newer callback-selected
style. Regression tests use real throwing source unsubscriptions and captured late
notifications.
Local style publication also fences dependency-property prepublication reads while
retaining normal property-change callback timing. Both null assignment and actual
ClearValue preserve a newer style selected by a retirement callback.

The four existing tests changed to explicit `new Binding(...)` previously relied
on a narrower RPF Condition.Binding property and target-typed construction. The
canonical abstract BindingBase type requires an explicit concrete constructor.
Their tested behavior remains unchanged.

Execution receipts are recorded after local validation. This scope does not
establish complete binding infrastructure, PriorityBinding (still absent), trigger
actions, data-template trigger execution, BAML, binary compatibility or full WPF
parity. Existing unrelated target-expression validation gaps remain separate.
