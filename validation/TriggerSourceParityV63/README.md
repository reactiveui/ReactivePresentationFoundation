# Trigger XAML conversion and named sources

Source pin: dotnet/wpf `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, Trigger,
template name scopes and trigger/style processing. Reference declarations are
Windows Desktop 10.0.13.

Trigger declares its canonical content/converter metadata, explicit IAddChild
and ISupportInitialize contracts, SourceName, declared Setters property and
ReceiveTypeConverter. The existing setter collection identity is retained.
Property permits null and read-only dependency properties. Value defaults to
UnsetValue, normalizes NullExtension and rejects other markup extensions and
expressions. Deferred initialization resolves Property before Value, clearing
each attempted raw assignment independently and releasing context after success.

Runtime property triggers resolve names to actual DependencyObjects in the
admitted template instance, caching identity for observation and matching.
Observations deduplicate by source identity and property. A null source uses the
container; empty, missing and non-DependencyObject sources fail explicitly.
Ordinary styles reject named sources. Existing binding and multi-condition paths
retain their behavior.

Construction suppresses incomplete observation callbacks. Each template evaluator
receives the exact root/revision authority predicate from Control, checking it
around callback boundaries. Existing owner-tagged trigger value layers prevent
retired cleanup from removing a replacement evaluator's values. Teardown preserves
the first exact exception while progressing independent releases and removals.

The C# XAML compiler accepts SourceName on single property triggers only, requires
an actual known template name, uses its declared type for unqualified properties,
and preserves qualified-owner precedence. Name scans exclude nested template and
resource scopes. Both x:Name and runtime Name aliases are covered by generated
consumer execution tests.

This closes a bounded Trigger contract and execution path. TriggerBase still
differs in inheritance/abstraction and lacks canonical trigger actions. Data
template trigger execution, complete multi-trigger source contracts, WPF sealing
and optimized records, theme/BAML integration and binary compatibility remain
unfinished. Execution receipts are recorded separately after validation.
