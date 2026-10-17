# KeyTime family: declaration and canonical-attempt handoff (v134)

Status: ready for a fresh implementation agent. This task changed only `validation/KeyTimeParity`. It contains no product implementation or product test result. Root owns product acceptance, builds, integration and commits.

## Evidence and limits

* `records/contract.json`: complete selected public/protected metadata, constructor-aware attributes, interfaces, return/parameter identities, modifiers, names, defaults, recursive nullability, fields, property accessors and method flags. Read through `MetadataLoadContext`; no reference assembly was executed.
* `records/reference-raw.json`: raw signature/attribute blobs, declaring and referenced assembly identities, assembly/module attribute scope, and SHA/MVIDs for official `Microsoft.WindowsDesktop.App.Ref 10.0.13` PresentationCore, WindowsBase and System.Xaml. Only public type names and public/protected declarations were inspected; no Microsoft method bodies or private state were read.
* `records/genuine-runtime-identities.json` and `directwrite-identity.json`: pre-execution identity verification of the genuine implementations from `artifacts/resource-reference-exception/oracle`. Assembly version is `10.0.0.0`; informational version is `10.0.12-servicing.26422.108+95017c711e6afc1085133d440e42b4bd78155701`, file version `10.0.1226.42308`. These are implementation patch 10.0.12, not 10.0.13 implementations.
* `Caller/Program.cs`: unique canonical caller `KeyTimeParity.CanonicalCaller.v134`, compiled only against the official 10.0.13 references. `Host` resolves unchanged genuine dependency files. Runtime uses `COMPlus_ReadyToRun=0`.
* `records/genuine-oracle.json`: 254 independent attempted cases; **all 254 are native-blocked**, zero observed KeyTime behavior cases. Each entry retains recursively typed errors, HResult, message, argument details and the complete raw error/stack. The leaf error is `DllNotFoundException` for `api-ms-win-crt-heap-l1-1-0.dll` in DirectWriteForwarder/PresentationCore module initialization. Do not compare these failures to product behavior or claim runtime parity.
* `frozen/expected-genuine-blocked.json.gz`: complete raw/typed canonical blocked observations, compressed without deleting exception details. `records/oracle-summary.json` categorizes every case as blocked.
* `records/genuine-oracle.stderr`: actual loaded caller/host/PresentationCore/DirectWriteForwarder paths, SHA-256 and MVID. WindowsBase/System.Xaml were pinned in the runtime directory but did not reach loaded status before initialization failed. Do not claim otherwise.
* `records/prelaunch-manifest.json` / `postlaunch-manifest.json`: byte-identical manifests, all checks true; source checksums, matching PE CodeView GUID+stamp versus portable PDB ID, source/DLL/PDB gzip restoration, genuine runtime copies and runtime paths/SHA/MVID are pinned. All generated PDB source documents are also retained compressed.
* `records/rerun-comparison.txt`: a second execution using the frozen caller produced byte-identical canonical stdout and loaded-identity stderr. `RunCanonical.sh` reproduces without compiling the caller against a product. Earlier incomplete/default dependency-resolution attempts are explicitly labeled `attempt1-*` / `attempt2-*`; the final genuine attempt used the genuine DirectWriteForwarder and reached the native CRT blocker.
* `Guidance`: official public MIT WPF `v10.0.0` C# sources, resource file and license. URLs, SHA-256 and acquisition notes are in `records/provenance.json`. These are **source guidance**, not observations from genuine execution. No guidance source was compiled or executed.

## Exact public contract to implement

All three types are declared in PresentationCore. The converter's namespace differs from the value's namespace.

```csharp
namespace System.Windows.Media.Animation
{
    public enum KeyTimeType : byte
    {
        Uniform = 0, Percent = 1, TimeSpan = 2, Paced = 3
    }

    [System.ComponentModel.TypeConverter(typeof(System.Windows.KeyTimeConverter))]
    public struct KeyTime : System.IEquatable<KeyTime>
    {
        public static KeyTime FromPercent(double percent);
        public static KeyTime FromTimeSpan(System.TimeSpan timeSpan);
        public static KeyTime Uniform { get; }
        public static KeyTime Paced { get; }
        public System.TimeSpan TimeSpan { get; }
        public double Percent { get; }
        public KeyTimeType Type { get; }
        public static bool Equals(KeyTime keyTime1, KeyTime keyTime2);
        public bool Equals(KeyTime value);
        public override bool Equals(object value);
        public override int GetHashCode();
        public override string ToString();
        public static bool operator ==(KeyTime keyTime1, KeyTime keyTime2);
        public static bool operator !=(KeyTime keyTime1, KeyTime keyTime2);
        public static implicit operator KeyTime(System.TimeSpan timeSpan);
    }
}

namespace System.Windows
{
    public class KeyTimeConverter : System.ComponentModel.TypeConverter
    {
        public KeyTimeConverter();
        public override bool CanConvertFrom(System.ComponentModel.ITypeDescriptorContext typeDescriptorContext, System.Type type);
        public override bool CanConvertTo(System.ComponentModel.ITypeDescriptorContext typeDescriptorContext, System.Type type);
        public override object ConvertFrom(System.ComponentModel.ITypeDescriptorContext typeDescriptorContext, System.Globalization.CultureInfo cultureInfo, object value);
        public override object ConvertTo(System.ComponentModel.ITypeDescriptorContext typeDescriptorContext, System.Globalization.CultureInfo cultureInfo, object value, System.Type destinationType);
    }
}
```

This is declaration notation, not compilable implementation. Metadata details remain authoritative:

* `KeyTimeType` has **Byte** underlying storage (`value__`), not Int32. It is `Public, Sealed`; fields have `Public, Static, Literal, HasDefault` flags. No Flags attribute.
* `KeyTime` is `Public, SequentialLayout, Sealed, BeforeFieldInit`, with the sole interface `IEquatable<KeyTime>`. It is not declared readonly and does not implement IFormattable. There is no public/protected constructor method. Its typed Equals is the interface implementation (`Public, Final, Virtual, HideBySig, VtableLayoutMask`); Object overrides and operators retain their recorded flags.
* `KeyTimeConverter` is `Public, BeforeFieldInit`, inherits the BCL TypeConverter, is **unsealed**, and has a public parameterless constructor. There are no additional declared protected members.
* The TypeConverterAttribute uses **`.ctor(System.Type)`**, not `.ctor(string)`. Raw constructor signature in the pinned PresentationCore reference: `2001011280a5`; raw attribute value `01001f53797374656d2e57696e646f77732e4b657954696d65436f6e7665727465720000`.
* Public reference/member reference-type nullability is oblivious (Unknown), with no declaration-level NullableContext/Nullable annotations. Preserve parameter names exactly, including `typeDescriptorContext`, `type`, `cultureInfo` and `destinationType`; the BCL override's preferred parameter names are not the canonical names.
* `KeyTime` has no ValueSerializerAttribute. No public type containing `KeyTime` exists in the pinned WindowsBase/System.Xaml references, and PresentationCore exposes exactly these three selected public types. Do **not** invent a `KeyTimeValueSerializer`. `ValueSerializer.GetSerializerFor(typeof(KeyTime))` is attempted in the caller but blocked; absence of an attached serializer attribute does not prove that generic serializer discovery returns null.
* Preserve canonical scope identities: `KeyTime`/enum/converter are PresentationCore; `IEquatable<>`, `TimeSpan`, enum primitives and Type/CultureInfo use the recorded System.Runtime identities; `TypeConverter`/`ITypeDescriptorContext` use System.ComponentModel.TypeConverter; TypeConverterAttribute uses System.ObjectModel. The full assembly-qualified identities and raw reference tables are retained. Product comparison must map only documented product assembly scopes (for example genuine WindowsBase versus RPF.WindowsBase); never erase all dependency identities to make a comparison pass.
* Reference `ClassLayout.Size = 1` is stripped reference metadata, **not** runtime size evidence. Public MIT source uses an object value and a KeyTimeType tag. Any production storage/layout choice must be explained as source-guided; no genuine private state was inspected and no genuine runtime size was observed.

## Source-guided behavior for implementation and focused tests

The following expectations are derived from retained public WPF v10.0.0 sources. They have not been confirmed by the native-blocked canonical run.

1. Default equals Uniform. Uniform and Paced carry their distinct tags. FromTimeSpan accepts zero, one tick and TimeSpan.MaxValue; it rejects any negative span with ArgumentOutOfRangeException parameter `timeSpan`. Implicit conversion calls the same factory. FromPercent rejects only `percent < 0.0 || percent > 1.0`: **NaN is accepted**, infinities are rejected, signed zero is preserved by the factory, and the inclusive boundaries are 0 and 1. Do not add finite-only validation.
2. Percent and TimeSpan accessors return only their matching payload and otherwise throw a parameterless InvalidOperationException. Type always returns the tag.
3. Equality compares tags first. Uniform equals Uniform and Paced equals Paced; different modes never compare equal. Percent payload equality uses the floating-point `!=` comparison, not Double.Equals: **NaN KeyTime is unequal to itself and another NaN**, while signed zeros compare equal. TimeSpan compares ticks through its usual equality. Typed/boxed/static/operators agree, and boxed null/foreign objects return false. Use IEquatable<KeyTime> as well as all public equality routes in focused tests.
4. Hashing uses the boxed payload's BCL GetHashCode when present; otherwise it uses the byte enum tag. Uniform/default hashes to 0; Paced hashes to 3. Equal signed zeros have equal hashes; cross-mode collisions are allowed. Do not add tag mixing to payload hashes.
5. ToString constructs KeyTimeConverter and uses its ordinary ConvertToString path. Uniform/Paced output their case-sensitive tokens. Percent conversion formats `Percent * 100.0` using TypeDescriptor's Double converter and appends the literal `%` character; it is not a localized percent-format operation. TimeSpan conversion delegates to TypeDescriptor's TimeSpan converter. Test current culture and explicit converter cultures separately, including null culture and BCL converter callbacks/context forwarding.
6. CanConvertFrom handles string, otherwise delegates to base TypeConverter. CanConvertTo handles InstanceDescriptor/string, otherwise delegates to base. Base fallback matters for null and InstanceDescriptor inputs; do not replace it with a bare false return. ConvertFrom nonstring/null values delegates to base.
7. String parsing trims outer whitespace; recognizes exact `Uniform`/`Paced`; otherwise indexes the final character. Therefore **empty or whitespace-only input reaches IndexOutOfRangeException**, rather than an invented validation error. Percent parsing uses TrimEnd('%'), removing **all** trailing percent characters, and delegates numeric parsing through TypeDescriptor.DoubleConverter with the original context/culture. Parsed 0 maps exactly to positive 0, parsed 100 maps exactly to 1, other values are divided by 100 before FromPercent. Thus repeated suffixes, signed zero, NaN, exponent syntax, culture-specific separators and numeric overflow follow those exact operations. Other strings delegate to TypeDescriptor.TimeSpanConverter and FromTimeSpan. Retain wrapped BCL parse failures and inner errors; do not flatten them.
8. ConvertTo handles a non-null KeyTime plus recognized destination; other value/destination combinations delegate to base TypeConverter. Preserve base error behavior for null/unsupported destination and non-KeyTime/null input. InstanceDescriptor uses public static **FromPercent(double)** / **FromTimeSpan(TimeSpan)** method members and the public **Uniform** / **Paced** property members, not getters or invented constructors. Factory descriptors have one exact payload argument, property descriptors have zero arguments; all use the ordinary complete InstanceDescriptor constructors. Invoke and verify every mode.
9. Factory resource errors use ArgumentOutOfRangeException(paramName, message), so ActualValue is null. The retained resources are:
   * `Animation_KeyTime_InvalidPercentValue`: `'{0}' is not a valid Percent value for a KeyTime. The Percent value must be a number from 0.0 to 1.0.`
   * `Animation_KeyTime_LessThanZero`: `Cannot create a KeyTime with the value '{0}' because it is less than zero.`
   Resource interpolation uses the current culture through the WPF SR.Format path. Existing product conventions may implement the exact source-guided English message through string.Format(CurrentCulture,...). This remains source-guided, including custom formatter callbacks; do not present it as canonical runtime observation.

## Implementation scope and acceptance work remaining

Recommended product locations follow existing `src/RPF.PresentationCore/Animation`: `KeyTime.cs`, `KeyTimeType.cs`, and `KeyTimeConverter.cs` (converter namespace still System.Windows). No consumer edit was identified: current src occurrences are the two already-present canonical type-name strings in `src/RPF.Baml/BamlKnownTypes.cs`; those do not implement the types. Do not expand to KeyFrames, animation clocks or a serializer dependency family.

The fresh implementation agent should implement only the three types, add focused actual-assembly validation and concise behavior/provenance documentation, preserve the project copyright/MIT adaptation notices, and retain these frozen inputs unchanged. It should report exact added product files and source-guided limitations to root. No Rust/native layer is required for the managed value/converter unless a separately justified existing integration demands it.

Acceptance remains root's work: highest applicable API baseline metadata comparison, strict necessary product builds, independent canonical-compiled caller/actual product execution with frozen DLL/PDB/source identity checks, meaningful focused positive/error/context/culture/descriptor tests, and **at least 98% whole-file line and branch coverage for all new executable C# and Rust product code**. Declaration-only enum coverage is N/A only with actual PE plus matching PDB proof of zero executable methods/sequence points. Passing local BCL delegation or source-guided tests cannot turn the native-blocked genuine attempt into a parity claim. Never execute reference assemblies, use stubs, inspect Microsoft private IL/state, run Python/Git, or invoke product builds/tests as part of this design task.

The frozen caller covers factories/accessors, defaults/tags, signed-zero and percent boundaries, NaN/infinities, negative/max spans, equality across ordinary modes, hashes/text, five cultures, invalid input/destinations and InstanceDescriptor round trips. Since every case is blocked, implementation-focused tests must explicitly add NaN equality/nonreflexivity, IEquatable invocation, descriptor-to-ConvertFrom base fallback, null culture and context/TypeDescriptor forwarding cases rather than inferring success from the canonical case count.

## Pinned canonical caller

| Input | SHA-256 |
| --- | --- |
| Caller/Program.cs | `8c376e056363ec0f505e25f734d1c9dcab83617d423ebeeb3b98c5e7011262bf` |
| CanonicalCaller.v134.dll | `e750fa9cba11df1ccd5dd3b75972e4183c9d59e71a9c5724ba23d35d6593b8a4` |
| CanonicalCaller.v134.pdb | `8d7e31f4f0fdc5e46e4ba494b7d36670b5fccbc318a9379d38cfb1954ab271a3` |

Caller MVID: `9b09da61-bf4e-4e57-985c-40f0d561ca9b`; CodeView/PDB GUID: `f9d70598-41ec-4076-bf91-83d5b70c644b`; matching PDB stamp: `3162153120`. `records/frozen.sha256` pins all compressed inputs and the complete expected blocked data.
