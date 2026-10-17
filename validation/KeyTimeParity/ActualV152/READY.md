# READY — root execution only

Prepared, never built or executed by this worker. Root alone builds Focused/Launcher and runs tests. The source-guided Program.cs is included unchanged; a single nonparallel TUnit test invokes its private validation Main through reflection. No product-private API is used. The explicit startup object selects the generated TUnit entrypoint, so standalone validation Main cannot accidentally become the process entrypoint.

All 254 frozen canonical cases remain blocked by native initialization. This harness asserts retained source guidance and BCL counterchecks only. It makes no genuine runtime parity claim.

Use a frozen actor tree containing the actual final PresentationCore.dll/PDB and all actual runtime dependencies (including WindowsBase facade, RPF.WindowsBase, System.Xaml, RPF.Core). Keep actor, runner, launcher output and receipts separate. Runner copies must initially match the complete actor tree. Do not place test result files within runner: full recursive post-inventory rejects additions. CandidateDir is explicit; no product source files are compiled into Focused.

Exact root commands after setting the actor location (fresh paths required; the example actor is `/workspace/scratch/keytime-v152-actor`):

```bash
/workspace/toolchains/dotnet/dotnet build /workspace/ReactivePresentationFoundation/validation/KeyTimeParity/ActualV152/Focused/Focused.csproj -c Release -p:CandidateDir=/workspace/scratch/keytime-v152-actor -o /workspace/scratch/keytime-v152-runner
/workspace/toolchains/dotnet/dotnet build /workspace/ReactivePresentationFoundation/validation/KeyTimeParity/ActualV152/Launcher/Launcher.csproj -c Release -o /workspace/scratch/keytime-v152-launcher
/workspace/toolchains/dotnet/dotnet /workspace/scratch/keytime-v152-launcher/KeyTimeLauncherV152.dll /workspace/scratch/keytime-v152-actor /workspace/scratch/keytime-v152-runner /workspace/ReactivePresentationFoundation /workspace/scratch/keytime-v152-receipts/plain --results-directory /workspace/scratch/keytime-v152-results/plain
/workspace/toolchains/dotnet/dotnet /workspace/scratch/keytime-v152-launcher/KeyTimeLauncherV152.dll /workspace/scratch/keytime-v152-actor /workspace/scratch/keytime-v152-runner /workspace/ReactivePresentationFoundation /workspace/scratch/keytime-v152-receipts/coverage --results-directory /workspace/scratch/keytime-v152-results/coverage --coverage --coverage-output-format cobertura --coverage-output /workspace/scratch/keytime-v152-results/coverage/coverage.cobertura.xml
```

Launcher rejects filter/settings arguments. It checks full actor/runner byte equivalence, SHA256 and DLL MVID before collection, portable PresentationCore DLL/PDB pairing, full recursive actor/runner inventories before and after, unchanged manifest and complete source hashes, restored bindings, and a 180-second child-process watchdog. During collection the test checks only immutable source SHA and loaded runner path/MVID because the collector can rewrite runner bytes. The full preserved source-guided Program.cs checksum is in both manifest and restoration receipt. TUnit stdout/stderr are captured externally; source-guided assertion count is emitted by the unchanged validation program.

Coverage acceptance belongs to root: inspect the whole three product files and require the global 98% lines/branches gate across the full requested product scope. No coverage filtering is applied by this harness. Passing the single TUnit test is supplementary source-guided evidence, independent of canonical parity.
