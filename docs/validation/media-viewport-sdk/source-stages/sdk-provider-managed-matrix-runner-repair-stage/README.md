# Runner analyzer repair source stage

This stage repairs the previously authored runner source after root reported one CA2219 diagnostic and two AD0001 exceptions from Microsoft DoNotPassDisposablesIntoUnawaitedTasksAnalyzer. The author performed source inspection only and did not compile, execute, restore, or modify the original stage, live repository sources, or gate.

Root should verify the original hashes in `manifest.json`, review the proposed files, and compile the isolated project in `proposed/SdkProviderManagedMatrixRunner.csproj` with the same Recommended analyzer settings. They remain fully enabled. No analyzer exception is treated as a pass.

The missing-runtime-bundle branch now records the failure inside finally, preserving any first execution error through `stepFailure ??=`, then stops through the existing throw after finally. The async output pump now creates, flushes, and disposes its own FileStream. This avoids passing caller-owned output streams into pending tasks. A nondisposable state object retains observed and retained bytes; capture is complete only when its task completed successfully and EOF/flush completed. The process and both pumps remain under the original deadline and cleanup limits.

Configuration, source closure, ordered execution, build arguments, result-count admission, per-log cap, module identities, runtime guards and receipt format are unchanged. See the original stage README and config schema for the API. The project body equals the file app after removing its first seven lines.

Exact runnable file-app copy: `/tmp/rpf-sdk-provider-managed-matrix-runner-repaired.cs`. SHA-256: `77e27084b040ec9024b7d4a4b928da6308ec5a14efbb6cceae05d6fc4e78c878`. Root owns all compiler and execution evidence.
