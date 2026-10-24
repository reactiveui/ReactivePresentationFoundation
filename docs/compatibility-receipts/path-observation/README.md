# Parameterized PropertyPath observation

Implements the binding-worker use of exact DependencyProperty, PropertyInfo and
PropertyDescriptor accessors supplied through PropertyPath.PathParameters. No
public signature changes are introduced. Authority is dotnet/wpf v10.0.13:

- PresentationFramework/System/Windows/PropertyPath.cs
- PresentationFramework/MS/Internal/Data/PropertyPathWorker.cs

The worker reads/writes the actual accessor and reports its declared value type
and name. Dependency properties need neither a CLR wrapper nor a conventional
public field. Shadowed CLR members do not redirect an early-bound accessor.
Parenthesized names retain internal dot/slash characters. Existing separator and
collection-current-item policies remain distinct; an accessor already available
on a collection is not replaced by current-item lookup.

Dependency properties observe their exact identity; explicit PropertyInfo does
not infer an unrelated same-name dependency property. Descriptor registration
uses weak receiving edges and honors INPC preference. Cleanup handles retirement
inside AddValueChanged/RemoveValueChanged and preserves original failures.
Refresh generations prevent obsolete metadata/getter callbacks from publishing
values or removing newer tokens. Declared types are retained per resolved slot.
Reflective-mode readonly admission runs after subscription setup on a newly
resolved leaf, including metadata-default TwoWay and nonpublic setters.

The mutable parameter collection is not given invented immediate worker-change
notifications. Existing cached DP/PI accessors survive same-type owner changes;
a changed runtime type resolves the current parameter again. Descriptor accessors
resolve again for replacement owners. Retired owners are not retained solely to
remember this cache policy.

Linux Debug net10.0 framework/test builds pass with zero warnings/errors. All 29
new public-contract cases pass. Scoped regression passes 1,948 core plus 19 style
cases isolated from the existing throwing Decorator fixture: 1,967 distinct,
zero failed/skipped. This is not a full solution test run. Tests include mixed
paths, live updates, writes, source metadata/conversion types, readonly admission,
parameter mutation, currency, descriptor callback reentry and nonvisual routes.

PathProbe.cs passes under JIT and linux-x64 Native AOT for all three accessor
kinds, including live notification and explicit retirement. The standalone probe
project links the net10.0 Debug PresentationFramework output DLLs and references
the repository's existing ReactiveUI.Primitives 9.0.0 runtime dependency. Publish
uses Release, linux-x64 and PublishAot=true. AOT publication succeeds but emits
IL2104 aggregate trim warnings for WindowsBase, PresentationFramework, System.Xaml
and PresentationCore; these are retained in the receipt, not suppressed. This
scoped executable does not establish arbitrary-library metadata/AOT acceptance.

General indexer binding, named attached-owner resolution and arbitrary mutable
Path text worker rewrites remain broader WPF gaps. Existing plain-name getter
error/notification policy is retained here. Full WPF parity is not established.
The BAML compiler-path lowering can now be updated separately to retain its
source dependency-property identity instead of a CLR name. Required reactive-memory,
multi-agent and TUnit MCP services/skill were unavailable; direct collaboration
and local TUnit were used. Implementation and tests use C# only.
