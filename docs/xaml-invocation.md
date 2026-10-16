# XAML schema invocation

`XamlMemberInvoker` and `XamlTypeInvoker` are the execution boundary between XAML schema metadata and application objects. They invoke member accessors, constructors, collection methods and serialization probes. `XamlValueConverter<TConverter>` carries converter type, target type and name information, and lazily creates converter instances. The three `XamlSet*EventArgs` classes carry callback state; their `CallBase` methods continue the current type's handler chain.

The current frozen parity corpus exercises these contracts against the actual RPF assembly:

- Member invocation covers scalar, attached, event, directive, read-only and write-only members; null and incompatible receivers/values; exceptions thrown by accessors; unknown invokers; cached underlying-accessor lookups; and `ShouldSerialize` results and failures.
- Type invocation covers default and argument constructors, constructor lookup failures and thrown exceptions, unknown types, collection and dictionary mutation, item enumeration, selected `Add`/`GetEnumerator` methods, generic and duck-typed collections, and incompatible or ambiguous collection shapes.
- Converter cases cover target/type/name combinations, enum and converter construction failures, lazy cache identity, retry after a null result, names and equality/hash behavior.
- Event-argument cases cover their stored values and null construction inputs. Markup-extension and type-converter callbacks exercise `CallBase` through a three-level chain and through a base type supplied by a custom invoker. The assertions ensure repeated calls at one handler do not repeat its base handler.

For invoker calls, null receiver checks are distinct from reflection failures caused by an incompatible receiver. Missing accessors and unsupported operations throw `NotSupportedException`; reflected user code exceptions are surfaced as `TargetInvocationException` with the original exception as `InnerException`. `ShouldSerializeValue` preserves the `ShouldSerializeResult` contract: a discovered `ShouldSerializeX` returning `true` or `false` maps accordingly, absence returns `Default`, and invalid return types or invocation failures remain observable. Static serialization probes can be called with a null receiver; instance probes cannot.

Type creation follows the constructor selected by the invoker and preserves reflection's failure shape: an unavailable applicable constructor yields `MissingMethodException`, and a throwing constructor yields `TargetInvocationException`. Collection operations are type-directed. The chosen add method or enumerator is observable, while unsupported operations, incompatible item types and ambiguous collection shapes surface as exceptions. This layer exposes those calls; it does not imply that a XAML reader or writer is using them.

Converter construction is lazy. A successfully created converter is reused; a null result can be retried. Converter equality is based on the represented converter and target/name state, not on a fresh converter instance. These behaviors are limited to the tested cases in the frozen corpus.

The behavior guide is bounded to these schema invocation and callback types. It does not claim integration with the later reader/writer pipeline, object initialization, name-scope settlement, markup-extension evaluation, or general XAML loading. See [the parity and evidence record](../validation/XamlInvocationParity/README.md) for exact sources, oracle versions, artifacts, and the shared-host acceptance status.
