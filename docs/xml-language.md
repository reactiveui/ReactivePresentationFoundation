# XML language tags and conversion

`System.Windows.Markup.XmlLanguage` and `XmlLanguageConverter` are implemented in PresentationCore. The frozen 2026-10-16 v11 review matches the canonical Windows Desktop 10.0.13 declarations and passes the focused actual-product checks described in the [validation guide](../validation/XmlLanguage/README.md). Genuine Microsoft PresentationCore behavior remains unverified on this Linux host because its native CRT module cannot load.

## Tags and culture lookup

`XmlLanguage.GetLanguage` accepts an empty string or RFC 3066 grammar: a primary subtag of one to eight ASCII letters, followed by zero or more hyphen-separated subtags of one to eight ASCII letters or digits. It does not trim whitespace or accept underscores, non-ASCII text, empty subtags, or digits in the primary subtag. Null throws `ArgumentNullException` with parameter `ietfLanguageTag`; malformed input throws `ArgumentException` with that parameter.

Tags normalize with invariant ASCII lowercase and share a cached object across casing and concurrent callers. `IetfLanguageTag` and `ToString()` return that normalized tag. `Empty` is the object for `""`. `"und"` has a distinct tag and object, while both empty and undetermined tags resolve to invariant culture.

`GetEquivalentCulture()` asks the platform's `CultureInfo.GetCultureInfoByIetfLanguageTag` for an exact equivalent, translating argument failures to `InvalidOperationException` with the original inner exception. `GetSpecificCulture()` returns a cached read-only non-neutral culture, maps a neutral culture through `CreateSpecificCulture`, or searches progressively shorter hyphen-delimited prefixes after an equivalent lookup fails. If no related non-neutral culture exists, it throws `InvalidOperationException`; the no-compatible-culture case has no inner exception.

Successful results are cached. A failed equivalent lookup is remembered for the compatible-prefix path, preventing another equivalent failure and its message formatting during `GetSpecificCulture()`. Direct calls to `GetEquivalentCulture()` can retry. Error messages are formatted lazily using `CultureInfo.CurrentCulture`, including a custom `ICustomFormatter`; successful lookups do not format error messages.

Culture registration follows the host BCL. Linux ICU and Windows NLS can differ, including private/unknown tags and legacy Chinese names. Validation derives expected culture results from the platform APIs and does not impose an unsupported-culture allowlist.

## Conversion and consumers

`XmlLanguage` carries `[TypeConverter(typeof(XmlLanguageConverter))]`. `TypeDescriptor.GetConverter(typeof(XmlLanguage))` therefore supports string input and normalized string output. The converter also emits a complete `InstanceDescriptor` for `XmlLanguage.GetLanguage(string)`; invoking it returns the interned language. Conversion does not depend on the supplied context or culture. Unsupported values/destinations throw `NotSupportedException`; a null destination type throws `ArgumentNullException` for `destinationType`.

The focused integration check reads an `xml:lang='FR-ca'` attribute with `XmlReader`, converts it through `TypeDescriptor`, verifies `fr-ca` and its equivalent culture, and invokes its serialization descriptor. This checks the consumer path without claiming a complete XAML loader implementation.

## Evidence boundary

Canonical metadata comparison covers public/protected members, properties and accessors, interfaces, flags, parameter names, declaration nullability, and attribute constructor signatures. In particular, the `TypeConverterAttribute(Type)` constructor is checked separately from its payload; a string constructor with a similar name would fail. Both types retain canonical oblivious nullability and non-sealed declarations; `XmlLanguage` exposes no public constructor.

The genuine Desktop 10.0.12 public probe is retained with its missing `api-ms-win-crt-heap-l1-1-0.dll` failure, including the `COMPlus_ReadyToRun=0` attempt. Explicitly authorized public [WPF v10.0.0 source](https://github.com/dotnet/wpf/tree/v10.0.0), its MIT license, resource text, URLs, and hashes are retained under [validation/XmlLanguage/Evidence](../validation/XmlLanguage/Evidence). A supplementary oracle compiles those unmodified source files with a resource/`SR.Format` adapter on Linux ICU. It supplies source-guidance evidence, not genuine Microsoft runtime behavior.

The independent root v11 plain and coverage runs each passed 10/10 tests. One unfiltered actual-DLL Cobertura report covers the two complete source files at 89/89 executable lines (100%) and 67/68 branches (98.5294117647%), passing the 98% gate. The remaining branch selects the specific-culture error factory when `CreateSpecificCulture` or its subsequent registered-culture lookup throws; that trigger was unavailable in the retained Linux ICU probes. These figures describe this frozen scope and do not establish repository-wide or native-runtime parity.
