# WPF schema and member compatibility

This note describes the internal WPF-aware XAML schema/member path currently implemented in this repository and the limits of that path. The adaptation is based on [`dotnet/wpf` commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d), specifically the WPF `WpfXamlType`, `WpfXamlMember`, and `WpfMemberInvoker` behavior. It is a compatibility layer for selected schema/member semantics; it does not claim full WPF BAML or XAML parity.

## Type and member discovery

`WpfSharedXamlSchemaContext` is a process-wide schema context with a concurrent cache keyed by CLR `Type`. It returns a `WpfXamlType` for each type. `WpfXamlType` keeps distinct concurrent caches for ordinary and attachable members, so a text-XAML lookup that must distinguish `Type.Property` from `Owner.Property` does not conflate those forms.

The shared context enables markup extensions with duplicate constructor arity and requires actual runtime `Type` instances, preserving WPF's rejection of reflection wrappers such as `TypeDelegator`.

Member lookup checks the WPF dependency-property registry first, then the routed-event registry, and finally delegates to ordinary `XamlType` reflection. For a dependency property, the wrapper carries the actual `DependencyProperty` and reports its registered property type. A regular CLR property accessor is retained when reflection finds one; a regular registered dependency property can still be represented without a CLR property. For an attached dependency property, the attached getter/setter accessors are required for lookup to succeed. The wrapper preserves those methods from the reflected attachable member. This distinction lets regular DP members use WPF storage semantics while avoiding synthesis of an attached accessor pair that the CLR type does not expose.

Routed-event descriptors similarly retain reflected event or attached adder information when available. A routed event found without a usable reflected event member is still represented by a WPF member descriptor, but invocation depends on the target being supported by the invoker.

`LookupAllMembers` reapplies WPF metadata to reflected members. Content-property lookup returns a content-specific member variant for a DP so the invoker can apply the legacy getter behavior described below. `ResourceDictionary` itself is not a name scope. A subtype is considered one only when its `INameScope.RegisterName` implementation is declared outside `ResourceDictionary`; other types use the base schema rule.

## Invocation and serialization

`WpfMemberInvoker` writes a dependency property directly with `DependencyObject.SetValue` when the instance is a `DependencyObject`. This deliberately takes the DP route even when a CLR wrapper property exists, preserving dependency-property storage and metadata behavior. Other values fall back to the normal `XamlMemberInvoker` implementation.

Reading a DP normally returns `DependencyObject.GetValue`. For a content-property member with the fallback flag, the CLR property getter is called only when the stored DP value is `null` and an underlying CLR member exists. A non-null DP value always wins; a null value on a member without that content fallback remains null.

Serialization follows WPF precedence. If a matching `ShouldSerialize{Name}(DependencyObject)` method exists, its result decides `True` or `False`. Otherwise, if the member is a DP and `DependencyObject.ShouldSerializeProperty` says the property is unset, the result is `False`. For a set DP, the invoker delegates to the base implementation, which can return the default/unknown decision. Thus the code does not turn every set DP into an unconditional `True`.

The routed-event invoker registers delegate values with `AddHandler` on `UIElement` and `ContentElement`. Other dependency objects are rejected with ArgumentException; the current implementation does not add `UIElement3D` handling.

## Mapper integration

`XamlTypeMapper` uses its own schema context to honor explicit namespace mappings, mapper instructions, assembly paths, and visibility policy. For public CLR types, `MapperSchemaContext.GetXamlType(Type)` shares descriptors from `WpfSharedXamlSchemaContext`. Non-public descriptors are cached per mapper: admitted internal types receive a plain `XamlType` that masks public visibility, while denied types retain their shared descriptor. The [visibility compatibility note](xaml-type-visibility-compatibility.md) describes reader and friend-assembly checks. The mapper also exports explicit and processing-instruction namespace mappings (ordinary observed `clr-namespace:` URIs remain omitted by the pinned source guard) so the loader can place them on the root object's `XmlNamespaceMaps` property.

The loader recognizes both the XAML `Space` directive and the attached member backed by `XmlAttributeProperties.XmlSpaceProperty`. It records the setting on the current frame and applies it after object completion. A real XML regression checks the attached-property spelling through the shared schema.

## Target services

The object writer now obtains `IProvideValueTarget.TargetProperty` directly from a schema member that implements that service. `WpfSchemaServicesTests` exercises a real markup extension on a registered dependency property whose identifier field deliberately has a nonconventional name. The extension receives the exact dependency-property identity and the CLR wrapper is bypassed.

## Known gaps

The pinned failure contracts for CLR member-name collisions are retained: a dependency property colliding with a CLR event throws `NotImplementedException`, and a routed event colliding with a CLR property throws `InvalidCastException`. The former has method-scoped analyzer suppressions because it is a deliberate WPF failure contract rather than unfinished implementation. Both cases have regression tests.

The implementation does not yet reproduce WPF's generated known-type and known-member lookup through the BAML tables. The repository has BAML record and known-type/property tables, but this schema path does not implement the reference `WpfXamlType` known-member fast path and full BAML-specific member behavior. Historical collection classification also lacks the `DocumentReferenceCollection` and `PageContentCollection` exceptions; it currently handles arrays, `IDictionary`, `XmlNamespaceMappingCollection`, and `IList` under its legacy-rule switch.

Routed-event registration does not include `UIElement3D`. Other known differences include the absent generated BAML known-type integration and the remaining restrictive-schema, asynchronous, and public-reader paths. Navigation journal persistence remains unimplemented; internal journal-member skipping is covered in [the journal compatibility note](wpf-journal-loader-compatibility.md). These gaps mean this note records implemented behavior and selected compatibility decisions, not complete compatibility. The focused schema member, routed-event, and collision tests passed locally on Linux, alongside a strict net10.0 presentation-test build with zero warnings and zero errors.

Local Linux validation passed 40 tests across the schema, services, routing, collision, loader, mapper, namespace-map export, and existing runtime XAML service cohorts. The [test receipts](compatibility-receipts/wpf-schema26/tests.json) and [strict build output](compatibility-receipts/wpf-schema26/build.txt) retain the exact scoped results.
