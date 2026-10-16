# DateTimeValueSerializer policy 002 — root-selected cleanroom contract

This replaces the capability/instance-identity choices in the frozen initial PLAN, without changing that historical proposal. It is a read-only implementation-admission packet: no product source or full product build. Root selected the policies below; independent review and final implementation admission are pending.

**Canonical:** public nonsealed/nonabstract DateTimeValueSerializer : ValueSerializer, public parameterless constructor, four public/nonfinal reuse-slot overrides and exact value/context parameter names; ten reference positions Unknown; no TypeReferences override. Public reference metadata/XML are frozen in the parent plan directory. Inherited helper behavior stays unchanged. System.Xaml XML explicitly requires NotSupportedException for ConvertFromString(null), ConvertToString(null) and ConvertToString(non-DateTime). This class must not reuse S1's InvalidOperationException-returning helpers for those cases.

**Selected native-unverified runtime policy:**

| Position | Behavior |
|---|---|
| CanConvertFromString | false for null; true for every non-null string, including empty/whitespace/malformed. This reports general string capability and never parses/allocates a parse exception. |
| CanConvertToString | true exactly for boxed DateTime; false for null/other objects, including DateTimeOffset. |
| ConvertFromString | explicit NotSupportedException for null; otherwise XmlConvert.ToDateTime(value, RoundtripKind), preserving its actual success/FormatException behavior. No exception wrapping or catch/retry. |
| ConvertToString | explicit NotSupportedException for null/non-DateTime without ToString; otherwise XmlConvert.ToString(date, RoundtripKind). |
| Context | concrete conversions/capabilities do not inspect it or invoke any context/provider/user converter callback. Factory discovery retains its existing callback behavior and exception identity. |
| Discovery | return the named public DateTimeValueSerializer after existing context, property/type ValueSerializerAttribute and property-converter precedence; explicit-null attribute still suppresses fallback; provider freshness remains. Follow S1's string-specialcase placement before type-converter fallback. |
| Factory identity | one stateless built-in DateTimeValueSerializer instance; public construction/subclassing remains independent and operational. Store only a fixed built-in reference, with zero instance fields and no cache of user contexts/types/providers. Proposed placement is an internal static readonly Instance field on the concrete class; no fields added to ValueSerializer or DependencyObject. |

Writer output is invariant complete date/time with BCL fractional trimming, Z/zone-free/local offset according to Kind. Reading generated values preserves all 100-ns ticks and Kind for Unspecified/Utc and valid same-zone Local times. DateTime cannot retain an independent original textual offset: arbitrary explicit offsets normalize to local time. **Nonexistent Local wall times in DST gaps may normalize** (observed New York 2026-03-08 02:30 -05:00 reads as 03:30 Local). Root explicitly accepted this BCL behavior; do not claim all Local wall ticks are preserved or add an ad-hoc normalization fix. Min/Max all three Kinds and ambiguous fall-back time preserve ticks/Kind in the measured UTC/New York boundary matrix.

Reader acceptance is **the public BCL XmlConvert behavior, not strict ISO/XML validation or native WPF behavior**. Actual matrices retain full timestamps, dates, year/year-month, surrounding whitespace, >7 fractional-digit rounding, arbitrary numeric offsets including observed +14:01, and time-only using today's date. Empty/whitespace-only/malformed/calendar-invalid/slash-culture/lowercase t-z/24-hour/leap-second examples throw FormatException. The source fixture bounds its time-only comparison across a possible midnight rollover. Current local date and zone dependence is explicit. No extra grammar restrictions, forced UTC conversion or converter fallback.

Native WPF has not run. Capability-content semantics, exact wire text, broadened lexical acceptance, context nonuse and factory singleton identity remain explicitly native-unverified. Public BCL behavior is an engineering mechanism and test reference, not a native oracle. Invariant DateTimeConverter was rejected for reuse: the actual public BCL probe loses subsecond ticks and Utc/Local Kind for ordinary examples despite both capability booleans.

## Frozen admission artifacts

- Source epoch: fresh sparse published f4dd1a718bdd870f4ccf065716734416c43c4ed1; reuse parent-confirmed exact S1 18-product/563-producer closure (parent PLAN and baseline hashes).
- `Calls.cs`: one physical approximately 11KB nullable/named-argument source set used by genuine WPF and actual RPF SDK projects. It covers general capability, NotSupported versus Format failures, hostile ToString/context, ticks/Kind, exact lexical/BCL comparisons, cultures, four overrides and inherited helpers, named public factory singleton, DateTime property/context/attribute/converter/null/provider precedence.
- Genuine strict build has actual zero warnings/errors. Same binary before: healthy private Control31; eight policy entries fail with actual missing-type TypeLoadException. Original independent admission fixture additionally proves existing context selection31 and DateTime factory-null marker0. Full raw observations stay ignored; `before-summary.json` and SHA guards are the compact entry inventory.
- Actual SDK compiles the same physical Calls.cs and reports the actual missing DateTimeValueSerializer CS0246, not an invented placeholder result; use its actual exit and unique diagnostic count.
- Original public BCL data: `../BclCandidate-UTC.json` and `../BclCandidate-America_New_York.json`, each three cultures; separate boundary files pin Min/Max every Kind, DST gap and ambiguity. `source.sha256`, `actors.sha256`, `runtime.sha256` bind physical inputs. Managed dependencies are hardlinked; no native asset was copied or rebuilt.

## Bounded product plan after review

Only new DateTimeValueSerializer.cs plus the narrow existing discovery branch, meaningful permanent tests, one real C# dotnet-run sample, concise guide/provenance and compact evidence/input ledgers. Do not duplicate the S1 raw packet/checker framework. Keep XML-specified errors and canonical all-properties metadata exact with no exclusions. Permanent tests include the accepted DST gap normalization, culture/ticks/Kind and context/attribute/provider precedence, hostile callbacks, bounded two physical threads and release/positive-root controls. Sample exercises direct plus actual factory conversion, not a schema placeholder.

Measure constructor, singleton discovery, both capabilities (including malformed strings), object-return parse boxing, output strings and roundtrip with cold/warm batches and positive allocation. Reuse guarded S1/baseline actors and ordinary DO120B/GetValue0 controls; no unrelated rebuild/repetition without a changed concern. Strict affected products/tests and unchanged genuine/SDK before-after run only after compiler-lane and product admission. Root owns integration, README/worklist and unsigned commit. Browser, other 31 named serializers, schema/reader/writer/compiler work and native code stay out of scope.
