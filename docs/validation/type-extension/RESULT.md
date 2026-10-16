# TypeExtension public managed oracle: 34 observations

All34 fresh children returned actual0: both healthy controls and the32 remaining finite cases. Each report validates the exact official System.Xaml owner, BCL/probe paths/hashes/contexts and the explicitly registered DispatchProxy-generated dynamic assembly. There was no loader/native/ownership blocker. The source was reviewed before official execution; source002 corrected only explicit healthy-result ReferenceEquals comparisons and a descriptor-instance nullable guard after source001's three strict compiler diagnostics. Final strict build002:0 warnings/errors, actual0,2.22seconds.

This is Microsoft WindowsDesktop System.Xaml10.0.13 public managed behavior on Linux CoreCLR10.0.12 with ReadyToRun disabled, **not native Windows certification**. No Microsoft method body/private field/source was inspected. The already signed/verified NuGet package and assembly remain read-only outside any delivery; eight unreachable-CRL/unknown-revocation warnings remain explicit. No product source is authored here.

## Observed state and cache

- Default getters are null. Null string/Type constructor arguments throw ArgumentNullException with `typeName`/`type` respectively. Empty and actual-whitespace names (space/tab/space) are retained and passed unchanged to the user resolver.
- Null Type/TypeName setters throw ArgumentNullException(`value`) before altering the prior state. Setting Type clears TypeName; setting TypeName clears Type. These are mutable open-class properties, not independent retained modes.
- Successful name resolution **does populate the public Type getter** while retaining TypeName. This directly contradicts the older public documentation prose preserved in the prior addendum. The raw observations, version and host must accompany this finding; do not treat that prose or the held no-cache proposal as the current behavior.
- Subsequent ProvideValue calls with the same or a different provider return the cached Type, without any further GetService/Resolve calls. Setting TypeName after resolution clears that cache; the next provider resolves the new name. Setting Type after resolution clears TypeName and directly returns the assigned Type, even with null provider.

## Observed error order and identity

| Public operation | Observation |
|---|---|
| Default ProvideValue(null), or default with real provider | InvalidOperationException before any service request |
| Name mode ProvideValue(null) | ArgumentNullException(`serviceProvider`) |
| Missing or wrong IXamlTypeResolver service | InvalidOperationException |
| Resolver returns null | InvalidOperationException; subsequent calls retry, with no successful cache |
| GetService throws user sentinel | Same original exception object escapes |
| Resolve throws user sentinel | Same original exception object escapes; subsequent calls retry |

Raw public Message values and error identities/ParamName are retained in each report. They are observations for this host/culture, not a claim about every native localized message. A subsequent valid provider recovers after missing/wrong/throwing/null-result failures in the tested unchanged-state cases.

## Observed callback order and authority

ProvideValue requests the actual public IXamlTypeResolver Type. In GetService mutation cases, the subsequently supplied Resolve argument is the **current** TypeName after that callback: the changed name, or null when the callback assigned Type and cleared TypeName. It does not reuse an entry-captured name in these cases.

In successful Resolve mutation and finite nested ProvideValue cases, the outer successful result becomes the Type stored after the callback, overriding the callback/nested successful Type. TypeName retains the callback's latest name/null. Later ProvideValue returns the outer cached result without provider work. These observations deliberately do not impose a new revision/transaction mechanism to make a different outcome look preferable.

The complete trace includes operation begin/end/errors, public getter snapshots, GetService requested Type and JSON-escaped resolver name. Nested operation records are appended on completion; trace indices/global trace are authoritative for call chronology.

## Descriptor observation

The real TypeDescriptor returns writable Type and TypeName descriptors, with the expected DefaultValue/ConstructorArgument and DesignerSerializationVisibility attributes. Its converter is the ordinary BCL TypeConverter, with CanConvertFrom(string)=false and CanConvertTo(string)=true. Descriptor attributes include BCL type-derived metadata; do not mistake all merged descriptor attributes for CLR attributes declared on TypeExtension.

## Receipts and limits

`observations002.sha256` pins all136 original JSON/stdout/stderr/exit files. Every child exit file contains0. `records/matrix-summary002.json` retains all public operation/state/trace data without repetitive assembly tables; the raw individual reports remain authoritative. `source001.sha256`, `source002.sha256` and `actor002.sha256` pin the reviewed original/final source and executable actor. `records/operations002.tsv` is a convenience projection, not a replacement for raw JSON.

The outer matrix-wrapper001 returned1 solely because its final old relative official-asset ledger was checked from the new workspace rather than the original ledger base. That failed post-check remains preserved. Corrected `post-matrix-official-check002` uses the original base and returns0; neither probe nor target actor changed. All34 child exits had already been persisted as0. This setup correction is not represented as a target failure or an initially successful wrapper.

The matrix does not yet combine callback mutation/reentry with a **failing** resolver result, test equal-value setter invalidation, or explicitly pass null provider after a name-mode cache success. These bounded gaps must remain named in the next repair admission; success-path authority is not proof of failure-path publication. `REPAIR-PLAN.md` proposes the exact implementation boundary and a small supplemental oracle before those details are chosen.
