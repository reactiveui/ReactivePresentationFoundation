# AclGuardianProbeTests

Checks that a helper process restores a file permission change if its parent process stops.
The **ACL** (access control list) is the Windows list of who may use a file. It does not use RPF.

## Run it

Run from the repository root on Windows.

```sh
dotnet build validation/AclGuardianProbeTests/Parent/ProbeParent.csproj
dotnet run --project validation/AclGuardianProbeTests/AclGuardianProbeTests.csproj
```

A failure means the permission was not restored, so the guard pattern is not safe to reuse.

You need a Windows host. The local build files put output under `C:/Temp`.
