# Read-only guardian process probes

Standalone Windows TUnit executable using the repository's centrally pinned TUnit
and Microsoft.Testing.Extensions.CodeCoverage packages. It does not reference RPF.
The local build props/targets isolate this external-process probe from RPF runtime
generators and place build/test artifacts in `C:/Temp`.

Build the bounded sacrificial parent first:

```powershell
dotnet build validation/AclGuardianProbeTests/Parent/ProbeParent.csproj
dotnet run --project validation/AclGuardianProbeTests/AclGuardianProbeTests.csproj -- --coverage --coverage-output-format cobertura --results-directory C:/Temp/rpf-acl-guardian-probe-tests-20261129/results
```

The guardian executable must already exist at
`C:/Temp/rpf-acl-guardian-prototype-20261129/bin/Debug/net10.0-windows/Guardian.dll`.
The probe uses the parent's exact process creation FILETIME and requires that
parent to connect directly to the guardian pipe. After readiness, the parent
voluntarily exits when instructed over redirected stdin. Two negative tests
reject a mismatched creation time and a different pipe client process ID.
Each test compares its temporary directory's DACL SDDL before and after.

No probe changes ACLs, kills processes, opens native UI, or deletes recursively.
All targets are newly created empty temporary directories, removed individually.
The parent self-expires after 35 seconds and the guardian receives a 5- or
20-second deadline. Process waits have explicit deadlines. Cleanup only releases
our owned parent's stdin and waits for our owned processes to exit.

Windows verification on 2026-11-29: **3 passed, 0 failed, 0 skipped** in 658 ms.
Mtpunittestmcp inspected Guardian Cobertura coverage: 55/98 lines (56.12%),
32/94 branches (34.04%). Restoration implementation is deliberately untested:
these tests only exercise the guardian's read-only process entry point.
Linux and macOS were not run; the guardian is Windows-specific.
