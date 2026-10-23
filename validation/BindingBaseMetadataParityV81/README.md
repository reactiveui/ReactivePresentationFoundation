# BindingBase metadata and serialization presence

Canonical source pin: dotnet/wpf `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.
BindingBase.cs declares the class markup-return/localization attributes, null
StringFormat and empty BindingGroupName default metadata, and EditorBrowsable(Never)
on both ShouldSerialize methods. Compiled reference metadata accompanies the receipts.

FallbackValue and TargetNullValue setters use the canonical two-argument SetValue
path. BindingBase forwards it to UncommonValueTable.SetValue, which records presence
without removing null or UnsetValue. ShouldSerialize uses HasValue rather than a
value comparison. RPF now tracks that distinction independently for both properties;
explicit sentinel assignment and reassignment remain serializable. Actual fallback,
formatting, null replacement and attachment algorithms are unchanged.

Existing public reference members now carry canonical oblivious nullable metadata;
internal nullable contracts remain enabled. C# field-backed properties retain the
values without extra backing-field declarations. No public convenience API was added.

The 21 new cases use Binding and MultiBinding instances, checking metadata,
nullability, untouched defaults, explicit null/empty/sentinel assignments, independent
presence, reassignment, and TypeDescriptor consumption. Existing transfer, validation,
group, trigger, composite and schema regressions also pass: 249 cases in 17 groups.
PresentationFramework and presentation-test strict builds report zero warnings/errors.
See [receipts](../../docs/compatibility-receipts/bindingbase81/README.md).

Delay requires real scheduling support and remains absent. Binding definition
sealing, cloning and broader API/behavior parity remain incomplete. This section
does not certify full BindingBase or WPF equivalence.
