# Named weak event Native AOT validation

This TUnit executable references the real WindowsBase implementation. It exercises
name-only lookup of direct and inherited public events, including delivery
and final removal. The source event is never subscribed directly by the fixture.
`DynamicallyAccessedMembers(PublicEvents)` on the manager's source type parameter
preserves the event metadata and add/remove accessors required by reflection.
This annotation is an additive RPF trimming contract.

Before the annotation, strict Windows Native AOT publishing failed with IL2090 at
`typeof(TEventSource).GetEvent(eventName)`. Publishing and running the resulting
native executable is the regression check; a managed test alone cannot detect
missing trimmed metadata.

Publish with isolated artifacts and generator roots, and run the native executable:

```powershell
dotnet publish validation/WeakEventManagerAot/WeakEventManagerAot.csproj -c Release -r win-x64 --artifacts-path C:/Temp/rpf-weak-event-artifacts -o C:/Temp/rpf-weak-event-publish -m:1 -p:MinVerVersionOverride=0.1.0 -p:RPFWpfGeneratorRoot=C:/Temp/rpf-weak-event-generators -p:RPFEnableRuntimeRegistrationGenerator=false
C:/Temp/rpf-weak-event-publish/WeakEventManagerAot.exe --progress off --zero-tests-policy strict
```

Use `linux-x64` and Linux artifact paths on Fedora. Publish jobs should run
sequentially; the fixture also limits native compilation to two workers.
Linker and native compiler warnings are errors. The fixture proves these named
event cases only; it does not establish complete WindowsBase, arbitrary custom
event delegate, XAML, application, or macOS Native AOT support.

Verified on 2026-11-11: strict native `net10.0` publish and 2/2 native tests on
Windows x64 (compiler runtime 10.0.15) and Fedora 45 x64 (compiler runtime
10.0.14, SDK 11.0.100-rc.3). Fedora's final verification explicitly used
`-p:PkgSystem_Windows_Extensions=/home/rpf/.nuget/packages/system.windows.extensions/10.0.13`
while the requested WPF 11.0.0 baseline migration was in progress. These results
validate the preserved-event behavior against that pinned input, and do not
establish WPF 11.0.0 baseline migration correctness. macOS was not verified.
