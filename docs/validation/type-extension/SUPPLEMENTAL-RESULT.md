# TypeExtension supplemental public oracle result

All nine separately reviewed supplemental fresh children exited0 with valid exact official owner/BCL/registered-dynamic-proxy provenance and no loader/native blockers. Strict supplemental build001:0 warnings/errors,4.49s. The original34 source/actors/observations remain unchanged. Microsoft public APIs only; Linux CoreCLR10.0.12/WindowsDesktop10.0.13/R2Roff, not native Windows certification. Prior package/signature/unknown-revocation qualifications remain.

- A successful name-resolution cache allows ProvideValue(null) and bypasses the provider.
- Assigning an identical TypeName still clears the cached Type and resolves again. Assigning the identical cached Type still clears TypeName.
- A GetService or Resolve callback that assigns Type and then throws preserves that assigned Type; the exact original user exception escapes. Later null-provider calls return the callback-assigned Type.
- A GetService callback assigning Type but returning no resolver still causes InvalidOperationException for the missing service; the assigned Type survives for later calls. The outer operation does not restart after the callback.
- A Resolve callback assigning Type but returning null clears that Type, then throws InvalidOperationException. A following call sees no Type/name and throws the unset-name error.
- A Resolve callback changing TypeName but returning null keeps the changed name; its public error text uses that current name, and a later real provider resolves it.
- A successful nested ProvideValue during Resolve is overwritten with null when the outer Resolve returns null, causing InvalidOperationException. A later real provider resolves again rather than using the nested cache.

`records/supplemental-summary001.json` preserves all operation/state/trace data; `supplemental-observations001.sha256` pins36 raw JSON/exit/output files. No product algorithm is copied or inspected. These observations now support ordinary two-reference mutable state with an outer assignment only after Resolve returns, including a null result, and no assignment when a service/resolver callback throws. The method does not need provider retention, a revision engine, recursion guard, retry loop or global cache.
