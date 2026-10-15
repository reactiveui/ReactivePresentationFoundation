# Converter ownership and discovery investigation

This is source/documentation preparation only. No converter, attribute or product source has changed, and no new compiler lease is held. The earlier immutable converter fixture/contract stage ef2c87d768ed7dfff15a45cf7c7cb599cdbf8b1624c1237f3575f452021bd35c remains intact; its proposed WB-owned converter implementation is superseded as an architecture proposal, not as implemented product behavior.

The initial source parent was 7967acdec75a3cea10a4c9688d50054f2a4f1b07. After literal geometry publication, the clean sparse clone was freshly pulled to d08565f383ed72e83a4370e92cfaa8ca6d7dc4d3. Pull current main again before implementation or any candidate gate if other features publish first.

Pinned PresentationFramework 10.0.13 public metadata establishes two physical public TypeDefs: System.Windows.ThicknessConverter and System.Windows.CornerRadiusConverter. Each is a nonsealed TypeConverter subclass with the previously recorded five declared members. The public TypeConverterAttribute blobs on the geometry structs contain unqualified serialized fixed arguments System.Windows.ThicknessConverter and System.Windows.CornerRadiusConverter. The existing raw reader did not record constructor argument types. Both a string and a System.Type argument serialize a name; public WPF docs show typeof converter arguments. A metadata-only constructor-signature probe is prepared. The runtime ConverterTypeName property has not been executed and cannot be inferred to be unqualified from the raw blob. WPF geometry and converters co-reside in PresentationFramework. No implementation bodies or private implementation fields were examined.

The proposed architecture places real functional converter classes in RPF.PresentationFramework, preserving their physical canonical owner. Geometry remains in RPF.WindowsBase behind the already-published PF forwards. String attributes on those WB structs can name System.Windows.ThicknessConverter, PresentationFramework and System.Windows.CornerRadiusConverter, PresentationFramework without introducing a WB-to-PF compile dependency. No new PF converter forwards are necessary because there are no existing converter implementations to preserve in WB.

This changes attribute representation from the pinned serialized fixed argument and may use a different constructor overload. It can establish working discovery and canonical physical converter ownership, but must not be described as exact attribute-constructor/string identity. The runtime WPF ConverterTypeName value remains unverified. Thickness's separate LocalizabilityAttribute gap also remains outside this slice.

The captured public BCL TypeConverterAttribute documentation supports its string constructor and describes ConverterTypeName as the fully qualified converter type name. TypeDescriptor.GetConverter documentation describes consulting TypeConverterAttribute and fallback through the base type hierarchy. These statements do not establish the assembly/context resolution details for this split geometry/converter architecture. AssemblyLoadContext public documentation describes load-context/dependency boundaries; it does not prove this particular discovery path. The captured XML and SHA-256 map are public documentation only.

Before product implementation, compile the existing unchanged genuine converter caller fixture and record its four baseline TypeLoad failures against the published mutable geometry closure. Add a separately frozen owner/discovery caller before candidate implementation: check actual converter assembly name PresentationFramework, public class identity, real ConvertFrom/ConvertTo behavior and TypeDescriptor returning that exact converter. Do not let a TypeConverter fallback count as discovery success.

The following runtime matrix is proposed; outcomes remain unverified:

| Probe | Required observation |
| --- | --- |
| Default load context, PF listed in application dependencies but not eagerly touched | TypeDescriptor lookup resolves and instantiates the canonical PF converter; a documented invariant conversion returns the actual geometry value. Record assembly-load events and pre/post loaded-assembly identities. |
| Default context with PF already loaded | Same actual converter identity and functional conversion. |
| Existing genuine-reference fixture loader | Unchanged genuine constructor/virtual-call/TypeDescriptor cases pass through the current RPF assembly mapping, with no replacement by a source-recompiled caller. |
| Isolated custom context used by an actual supported host | Record actual converter and value load contexts, assembly identities and conversion results; contextual-reflection behavior is measured rather than inferred. |
| WB-only closure with PF absent | Record the actual exception/fallback classification. It must never be counted as a working converter; document the PF dependency required for this WPF-owned feature. |

In the delayed-load probe, avoid typeof(ThicknessConverter) or other PF TypeRefs before requesting TypeDescriptor lookup, since JIT/type resolution could otherwise load PF early and invalidate the observation. Verify the returned type's full name/assembly after lookup and then perform functional conversion, so a generic TypeConverter fallback cannot pass.

A bounded standalone resolution-control fixture may use a genuine functional test converter in its own assembly to distinguish string resolution from a base TypeConverter fallback. Such a fixture is only a loader control, never a replacement for the real geometry converters or their product attributes. No timing, culture/list-separator policy or error family is inferred from these ownership/discovery probes.
