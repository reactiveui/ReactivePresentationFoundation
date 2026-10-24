# Native current/coercion controls for the next acceptance increment

Independent public-API C# controls against Windows WPF .NET 10.0.13; this is native evidence for remaining work, not an implementation or parity claim.

The 64-line matrix covers default/local sources, pre-existing current modifiers, equal/different requests, identity/distinct metadata coercion, and explicit recoercion. A coercer executes once for an equal-default request. An unchanged equal local request does not create a new current modifier. A distinct coercion result owns coercion instead of current value; a later CoerceValue reevaluates its preserved raw base rather than retaining the superseded current proposal. Identity-coerced genuine current modifiers survive recoercion.

These controls must be compared with the current RPF implementation before changing generic admission, no-op optimization, or modifier retirement. They supplement the pending captured-metadata dispatch and generic coercion reentry/freeze controls; they do not replace those protocols with source-flag facades.

Current RPF comparison is now executed (rpf-before.txt, exact helper/project and producer DLL hashes retained). Concrete differences include two coercer invocations instead of one on first distinct current assignments, and recoercing a previously distinct-coerced current proposal from the superseded proposal instead of the native preserved raw base. RPF also retains a coercion modifier after native has removed it. The RPF helper uses existing internal modifier inspection because the public DependencyPropertyHelper remains absent; effective values, local projections and coercer counts are direct public observations. Do not interpret its internal flags as complete native public source API coverage.

The readable RpfCurrentMatrix.cs copy has trailing whitespace normalized. Its exact original bytes, including the source hash referenced by the execution identities, remain in ../physical-run291/probe-source-originals.zip with a verified per-member manifest.
