Source-only explicit-version overlay after all root's18 actual publish/pack child processes exited0, but the preserved original inspection failed its exact0.0.0-sdk-validation version assertion. Actual repository versioning output generated all17 packages and baked SDK props as0.1.0-preview.0.127. The failed receipt remains a failure; no package is relabelled or modified.

The new CLI requires an explicit EXPECTED_VERSION: run|inspect SOURCE OUTPUT EXPECTED_VERSION [CORE_NATIVE_ROOT]. No expected version is derived from an archive or current baked props. Every existing exact package-version, first-party dependency and baked SDK runtime-version assertion still compares against this explicit expected value. All payload, source, native, licensing and CLR assertions remain unchanged. The inspection receipt records expectedVersionArg, actual input package hashes and actual dependency/payload inventories.

Root builds proposed/PackageContract.csproj strictly and invokes:

```
dotnet ACTUAL_COMPILED_DLL inspect /workspace/ReactivePresentationFoundation/artifacts/viewport-controls-gate/source /workspace/ReactivePresentationFoundation/artifacts/sdk-provider-package-contract-execution 0.1.0-preview.0.127 /workspace/ReactivePresentationFoundation/artifacts/native
```

Inspect writes separate inspection-receipt.json, preserving the failed process receipt and all actual publish/pack logs. This establishes an actual local net10.0 package contract at the explicitly admitted version, not test-version override behavior or full multi-framework/six-RID distribution validity. No author build, execution, product source edits, archive edits or suppression.
