# Pre-base fixture SafeHandle ownership annotation

Source-only field-scoped CA2213 annotation atop Program `8a3811209d7851d2fd44ab9fe4a059c17e9c7ea0540440883c8870f7865a314c`. The first deterministic `AllocationHost.Dispose` call directly disposes `_allocation`, records deterministic release, closes the host, and deliberately throws the supplied later fixture error. Subsequent calls return through the idempotence guard. The annotation explains this exceptional-return fixture path; it changes no statements, scenarios, requirements, counters, or public API calls.

The two actual 64-byte SafeHandles retain fallback release. Actual frees and deterministic host disposals remain separately observed, and the existing probe requires both counts to equal two and live bytes to be zero. A fallback free alone cannot satisfy mandatory host cleanup. The existing method-level SST1485 annotation remains restricted to its intentional fault injection.

Actual parent build evidence recorded zero warnings, one CA2213 error at the fixture allocation field, and 3.74 seconds. This overlay has not been compiled or executed. Root owns strict validation and all gate changes; the product matrix source remains untouched.

The runnable project under `probe/` is byte-identical to bootstrap-task overlay project `2313bdbf3debb2dbc9dcf7bce20f3fb8ba33d5c70f2eeb959c02919d7f280644`. It requires reviewed bootstrap b701 and complete composed runtime through `RPFSDKRuntimeDirectory`; root may explicitly supply the exact gate bootstrap. All four switch combinations, source/runtime guards, observations, evidence limitations, and fresh-process requirements from `artifacts/sdk-prebase-bootstrap-task-overlay-stage/README.md` continue to apply. Original stages remain unchanged.
