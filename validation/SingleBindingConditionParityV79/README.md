# Single Binding condition transfers

Canonical source pin: dotnet/wpf `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.
Evidence was read from BindingExpression.cs TransferValue (1244–1495),
BindingExpressionBase.cs UseFallbackValue/IsNullValue (1544–1597), Value
(1998–2007), NoTargetProperty (2032–2034), and StyleHelper.cs
GetDataTriggerValue (2851 onward).

Single bindings used by DataTrigger and MultiDataTrigger now transfer to the
untargeted object contract rather than returning raw source values. Raw UnsetValue
skips application conversion; raw DoNothing can reach an explicit converter.
Null replacement occurs before DoNothing retention; fallback occurs afterward.
TargetNullValue=DoNothing retains the previous value, while an explicitly selected
FallbackValue=DoNothing transfers that object. Missing fallback resolves to the
NoTarget property default, null. Object targets ignore StringFormat.

Explicit null replacement recognizes CLR null, Convert.IsDBNull (including
IConvertible implementations) and SQL INullable.IsNull. Without replacement,
the actual DBNull singleton falls back when there is no user converter; a user
converter can preserve it. The shared null predicate also improves composite
null classification; other existing aggregate/child transfer policies are unchanged.

Every single transfer checks ownership and source revision after application
conversion and null callbacks. Invalidated passes settle through the existing
bounded retry mechanism. Converter errors propagate unchanged through independent
cleanup. A settled revision cache matches WPF's retained expression Value: unrelated
trigger reevaluation does not rerun converters, while source changes invalidate it.
No synthetic element or registered dependency property is created.

The 38 new cases use real producers and converters under both trigger owners,
covering sentinels, fallback/null behavior, converter caching, source reentry,
style replacement, late callbacks and exact error retention. A fresh source review
identified the convertible-null edge, which was corrected and covered before the
final run. All 1,163 selected cases pass in 113 groups on Linux x64. Three strict
builds complete with zero warnings/errors; see [receipts](../../docs/compatibility-receipts/single79/README.md).

OneTime subscription semantics, target Language culture resolution, full aggregate
transfer behavior, PriorityBinding and larger WPF compatibility remain separate
gaps. This section does not certify complete binding or WPF parity.
