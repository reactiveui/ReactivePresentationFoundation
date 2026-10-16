# Markup extension return-type evidence

The new `System.Xaml` attribute was implemented from public WPF reference declarations and XML documentation. The Microsoft reference-pack input is version 10.0.13. No Microsoft implementation method bodies were read or executed. The baseline is the six-family product snapshot under `artifacts/resource-collection-root/products`; the worker checkout is commit `36fbd224e5f0dcccc774cc148947c847ebe96ed4`. The candidate replaces only the three `System.Xaml` product files in that 18-file closure.

The genuine caller was compiled and frozen before adding the product class. Its SHA-256 is `fe3a7afefadf134f7c66b6f2251a8ef1db0f99f42455d030f07bc73bdbf36096`. The unchanged caller reports the expected baseline `TypeLoadException` and then marker 31/exit 0 with the candidate. Each JSON outcome records the actual private-context implementation path/hash and the caller hash before and after execution. The candidate `System.Xaml.dll` SHA-256 is `910ec8ac95437a54a6228dc8cfbeb47e7feb18aea04ac458bd1e94fe7eb9f534`.

| Gate | Result |
| --- | --- |
| Strict System.Xaml build | 0 warnings/errors, exit 0 |
| Genuine WPF-reference caller | marker 31, exit 0 |
| Same-source strict nullable RPF caller | 0 warnings/errors; marker 31, exit 0 |
| Public custom-attribute/member record comparison | identical after removing only file path/hash, comparison exit 0 |
| Invalid application compiler probe | identical CS0579/CS0592 diagnostics |
| Legacy API compiler probe | identical two CS0618 diagnostics and messages |
| Caller/source/product guards | pass |

The runtime fixture exercises supplied, default, null and legacy values; inherited/replacement attributes; `TypeDescriptor` lookup; sealing and base type; class-only/single/inherited usage; oblivious constructor/property nullability; exact obsolete messages and warning-only severity; and the absence of an erroneous obsolete marker on the property getter. Strict compilation uses the same shared source against WPF and RPF. The intentionally invalid builds exit 1; their normalized diagnostic comparisons exit 0. They are negative test successes, not successful compilations.

`MetadataReader` reads declaration flags and public custom-attribute blobs, never method bodies. The comparison covers the attribute/type flags, member attributes and parameter annotation records it emits; genuine binary binding and strict source compilation verify the actual constructor/getter signatures. This is a bounded type contract check, not a full assembly API audit. The metadata reader and fixtures are reusable C# projects under `validation/MarkupReturnType`.

Private backing fields use `Type?` in a narrowly enabled annotation scope, accurately describing their unset state while preserving the public WPF-oblivious headers. Nullable warnings remain enabled. The unchanged genuine caller and the frozen strict-nullable source caller both pass after this implementation refinement; a fresh strict source compilation also passes. The complete audited attribute record remains identical before and after refinement. A separate SupportingAudit pass over all six assembly families produces byte-identical public/protected declaration projections, both SHA-256 `77039dbf8823a6c488b3ae29fa36c89fc7cefff0ba1ed8b4bed42c7d74625a3e`. That broader scanner excludes custom attributes; the attribute-specific reader and runtime nullability checks separately cover those contract positions. No public type-level nullable-context change occurred.

The public documentation does not fully specify native default/null or legacy `ExpressionType` storage behavior. RPF preserves the supplied values and uses null for unspecified state; those assertions are explicit cleanroom inferences, not claims of native Windows observation. Native Windows/macOS execution and full parser behavior are unverified. No RelativeSource, MarkupExtension base, WebBrowser, repository-root README, or work-list files were modified by this worker.

`products-before.sha256` and `products-after.sha256` identify all 18 managed product files by local filename. Other ledgers preserve original worker paths. `files.sha256` covers the published evidence in this directory. Earlier style-only build attempts remain ignored development artifacts; the final guarded build is the one recorded here.
