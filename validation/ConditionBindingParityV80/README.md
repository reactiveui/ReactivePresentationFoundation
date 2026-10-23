# Condition binding object compilation

Canonical source pin: dotnet/wpf
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Evidence was read from the
pinned Git objects in `/tmp/rpf-arc-foundation23/wpf`:

- `src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Condition.cs`
  lines 95–115 declare a `BindingBase` binding property; lines 118–144 preserve
  object-valued comparisons and reject markup extensions and expressions. Lines
  202–207 require a binding when sealing a data condition.
- `src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/MultiDataTrigger.cs`
  lines 96–115 seal the collection as data conditions, reject only nonempty
  `SourceName`, and capture each condition's binding and value.

The compiler now accepts one `Condition.Binding` property element containing a
presentation `Binding` or `MultiBinding` object within a `MultiDataTrigger`.
This reuses the binding-property compiler used by `DataTrigger`, including lexical
converter resources, binding options, validation rules, ordered composite children,
and template rule context. Comparison literals remain strings for runtime
conversion. Omitted and explicit empty `SourceName` retain their existing distinct
metadata; nonempty values keep the canonical69 diagnostic.

Compiler tests cover both object forms, named template setter targets, resource
converters and validation rules, attribute syntax, literal strings, missing values,
duplicate assignments, wrong namespaces, object counts, unsupported children and
attributes, nonwhitespace text, and property-trigger child rejection. Four actual
generated consumers exercise Binding and MultiBinding conditions in styles and
templates through data-context replacement, inactive-value restoration, and
retirement. Style consumers also inspect string comparison values and source
metadata. Existing empty-conjunction compiler behavior is preserved.

Binding resource lookup captures lexical framework scopes before generated
ancestors are attached. A generated local function gives each resource evaluation
its own lookup variables, allowing repeated converter/fallback references without
duplicate local declarations. Template consumers verify an ancestor-declared
converter and multiple resource uses.

All 146 selected SDK cases pass in eleven groups on Linux x64, with no failures
or skips. Compiler and SDK-test strict builds report zero warnings and errors.
See [execution receipts](../../docs/compatibility-receipts/conditionbinding80/README.md).
This change contains no runtime implementation changes.
It does not complete PriorityBinding, `Condition.Value` property-object
syntax, trigger actions, DataTemplate trigger execution, BAML, prebuilt WPF binary
support, or full WPF behavior. See also
[condition source parity](../ConditionParityV69/README.md),
[DataTrigger binding compilation](../DataTriggerParityV71/README.md), and
[empty conjunction compilation](../EmptyTriggerConditionsParityV76/README.md).
