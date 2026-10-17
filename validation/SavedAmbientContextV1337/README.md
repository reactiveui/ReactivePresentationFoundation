# SavedAmbientContextV1337 validation draft

Root validation passed the final official-reference and RPF SDK callers, 25 composed TUnit entrypoints, the frozen 200-observation comparison, and the complete changed-method coverage gate (252/252 lines, 181/184 branches). See the [dated evidence record](../../docs/validation/xaml-saved-ambient-context-2026-10-17/README.md). The attempted Microsoft WPF runtime could not execute on Linux; new cases are canonical-source-guided. Original preparation notes below describe remaining limits rather than overriding those receipts.

Calls.Run is a public shared caller entry point. Genuine compiles against the official Microsoft.NET.Sdk net10.0-windows UseWPF reference surface; SourceSdk compiles the identical source through RPF.Sdk. The SourceSdk build is an additional compatibility check, not a substitute for an official-built caller. Coverage tooling targets the SDK 11 host; product execution uses .NET 10.0.13.

Present focused assertions:
- Factory acquisition from extension, scalar converter, deferred loader.
- Completed/Cleared/Disposed parent; mutable retained owner; fresh independent factory requests.
- Parent reuse with a different root and namespace does not retarget old factories.
- Child Clear retains saved namespace baseline; local shadowing; siblings and nested capture without duplicate ancestry.
- WeakReference writer/current-extension retention; factory stays strongly reachable.
- Live-only excludes saved frames; saved availability toggle; null returned property.
- Ordered mixed types/properties, repeated requests, availability/getter order.
- GetAll eager effects; property GetFirst finishes first frame and does not visit outer owner.
- Ambient type-only GetAll/GetFirst; mixed nonambient type allowed; invalid null arrays/entries/nonambient types/properties.
- Bottom-up value bypasses getter and availability; current markup extension suppressed.
- Exact derived ceiling includes matching frame; base ceiling does not stop derived; saved ceiling.
- Exact live ceiling prevents saved traversal; null-instance initialization ceiling; null ceiling entries and a nonrestartable ceiling enumerable.
- Retained scalar provider after EndMember/Clear/Dispose, two later factory requests, and retained child provider after Clear with a null ceiling stopping at the saved isolation separator.
- Requests through one retained scalar provider before and after Clear plus a controlled namespace replacement retain their respective namespace snapshots.
- Nonrestartable mixed requested-types enumerable succeeds over one visited frame and throws on a second frame, matching canonical per-frame enumeration rather than ceiling-list materialization.
- Delayed non-direct name-fixup replay after the original owner completes: replay ambient owner and newly requested factory must retain original local ancestry.
- Unrelated owner without IQueryAmbient; attachable ambient declaring-type distinction; unknown-property validation with canonical parameter name.
- UsableDuringInitialization getter path, saved bottom-up frame shape, and explicit child-root isolation regression.
- x:Initialization scalar conversion and XamlSetTypeConverter receiver factory capture.
- Nested factory before child Clear, local ambient shadowing, live-only saved boundary, throwing outer getter first-stop.
- Independent GetParentSettings copies, context base URI versus settings SourceBamlUri and supplied child settings; deferred-reader/writer weak retention with intended owner kept alive.
- Empty root ambient first-value queries, unavailable service lookup, namespace enumeration/miss, qualified language type resolution, empty name enumeration, and both fixup-token overload shapes.
- Mixed ambient type query at an uninitialized matching frame excludes its absent instance.
- Delayed replay namespace lookup/enumeration, resolved name enumeration, mutable replay URI retained after completion, and a subsequent factory inheriting that URI.
- Handled XamlSetMarkupExtension receiver assigns its own destination, receives the actual target services, captures an ambient-aware factory, and suppresses ProvideValue entirely.
- Public custom XamlMember converter metadata uses a XamlValueConverter<TypeConverter> subclass whose CreateInstance returns null despite a nonnull ConverterType; writing preserves the original string and never dispatches the type-converter receiver. This follows the existing XamlTypeConverterReceiverParityV1246 MetadataFallbacks public API pattern, rather than supplying an invalid converter implementation type (which throws XamlSchemaException).

Additional cases above were drafted from the first whole-method coverage report without running builds or tests. The defensive null-Type arms in Ambient.cs AddAmbientProperties/AddAmbientProperty/AddAmbientTypes need explicit reachability review: public object frames have a Type, the isolation separator has both null Type and null Instance, and the null-Type scalar frame is the current value rather than an ambient owner. These branches remain in the coverage denominator; this fixture makes no exemption or passing claim.

Still required for full v1328 acceptance:
- Run these fixtures against the genuine v10 host before interpreting any drafted assertion as an observed oracle. No compile or runtime checks have been performed by the fixture author.
- Child-local name removal after Clear is not asserted: retained upstream ObjectWriterContext template construction places its root namescope at SavedDepth, while canonical XamlObjectWriter.Clear pops only LiveDepth. That namescope survives this boundary, so expecting removal would invent a different contract. Fresh child name registration and full name-scope lifecycle remain outside this ambient prerequisite.
- Full parent/child root-object and ancestor-name-scope services remain outside this bounded ambient prerequisite; these fixtures do not certify template consumers requiring those services.

Coverage gate: Coverage/Program.cs accepts COBERTURA PRODUCT_REPO SYSTEM_XAML_DLL SYSTEM_XAML_PDB FRESH_RECEIPT. After integrating into product validation, its ChangedCodeCoverage reference resolves to the existing gate. It checks paired PE/PDB identity, SHA256 source checksums, complete selected executable start-line denominator, all new-file executable methods, and entire changed methods including preexisting branches. It requires >=98% lines AND branches, with no exclusions or changed-line-only denominator. Genuine equality, immutable launch manifest/authenticated runtime bindings, existing global gates, and report provenance remain separate mandatory root checks. This draft has no coverage receipt and makes no passing claim.
