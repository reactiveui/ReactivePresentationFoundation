# Nonvisual name dependency-property compatibility

The C# caller in `ReferenceFixture` compiles against public Microsoft WPF
10.0.12 reference declarations. It never reads or executes Microsoft
implementation assemblies. Build from the repository root:

```sh
dotnet build validation/FrameworkContentElementName/ReferenceFixture/ReferenceFixture.csproj -c Release -m:1
```

Freeze the resulting caller DLL and record its SHA-256 before runtime checks.
The first successful Release build produced
`64a2648df82f0bd028c49d5f3272b513b2a856d4cdc1fd461119b472c7d35355`
with zero warnings and errors.
`FrameworkContentElementName.Calls.NamePropertyContract` returns 31 only when
shared property identity, empty default, CLR/DP coherence, local clear restoring
a style, explicit namescope alias preservation, and invalid-name rejection pass.

Use the existing `validation/ParityContinuation/PortableHost` and its documented
coherent runtime staging procedure. Place the unchanged caller beside the host
and RPF assemblies, then invoke the entry in a fresh process with
`PresentationFramework` as the required private owner. Preserve the host's
`observation.json`, caller hashes, and runtime assembly manifest. A successful
result establishes this selected source and binary contract; it does not certify
full framework-content-element or WPF parity.

The unchanged caller was first run on the preceding coherent RPF snapshot. It
failed with `MissingFieldException` for
`System.Windows.FrameworkContentElement.NameProperty`; the caller's before and
after hashes matched. The local baseline receipt is
`artifacts/framework-content-element-name-2026-10-16/baseline/observation/observation.json`.

On the updated Release .NET 10 products, the same frozen DLL passed with marker
31 and the expected private `PresentationFramework` actor. Its before/after
hashes matched, and every staged runtime DLL passed the post-run manifest hash
check. The local result is
`artifacts/framework-content-element-name-2026-10-16/final-current/observation/observation.json`;
the adjacent runtime manifests and verification receipt preserve the snapshot.

Release .NET 10 validation on 16 October 2026 passed all six focused name tests
and all 1,887 Presentation tests, with no skipped or failed tests. The final
PresentationCore, PresentationFramework, and Presentation test builds completed
with zero warnings and errors. Raw build logs, TRX files, and the final test
runtime manifest are under
`artifacts/framework-content-element-name-2026-10-16/reports`; the final suite
receipt is `full-current.log` and its `full-current` report directory.
