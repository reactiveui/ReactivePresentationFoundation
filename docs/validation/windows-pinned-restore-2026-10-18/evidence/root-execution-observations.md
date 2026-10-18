# Root execution observations — 2026-10-18

This is a transcription of the executing root agent's observations, not additional execution by the documentation agent. The adjacent logs are copied unchanged from the actual runs.

- Default-host v2121: cache absent/empty before actual Restore; graph, restore and C# hash validation passed. Four original input checks used an explicit NuGetPackageRoot override. Root then repeated all four checks with exported NUGET_PACKAGES pointing at the same restored cache and CLI RestorePackagesPath, without a NuGetPackageRoot override. Root confirmed session 63149 exited zero after all four normal-environment checks. Their logs are `default-host/verify-normal-env-*.log`.
- Windows-targeting v2125: a separate new empty cache, no package copying or fallback substitution, with TMPDIR/NUGET_SCRATCH redirected to shared memory. Root confirmed full run session 87768 exited zero after graph, actual restore, C# hash verification and all four unchanged production checks. Its checks used NUGET_PACKAGES and RestorePackagesPath without a NuGetPackageRoot override.
- Both successful loops used `set -e`. Count the four normal default-host checks and four Windows-targeting checks as eight production checks across two scenarios. The original default-host override checks are retained historical diagnostics, not extra independent scenarios.
- Earlier v2123 Windows-targeting restore failed from temporary-filesystem space exhaustion. The retained failure log is not a passing restore or evidence of a product regression.

The successful runs used the recorded source base and public input hashes. Root did not perform a full product build, pack, dashboard or Windows runtime acceptance in these checks.
