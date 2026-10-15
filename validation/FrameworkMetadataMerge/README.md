# FrameworkPropertyMetadata reference validation

The two strict ordinary WPF projects compile against Microsoft.WindowsDesktop.App.Ref **10.0.13**, then execute their unchanged first binaries on RPF through the existing real DecoratorRecovery.PortableHost. They do not reference RPF at compile time. Each actual resolved set contains 206 Microsoft reference assemblies; source, references, first DLL and execution closure are guarded.

```sh
dotnet build validation/FrameworkMetadataMerge/ReferenceFixture/FrameworkMetadataMerge.ReferenceFixture.csproj -c Release --disable-build-servers -m:1 -p:UseSharedCompilation=false -p:WindowsDesktopAppRefPackageVersion=10.0.13 -warnaserror
dotnet build validation/FrameworkMetadataMerge/BindingReferenceFixture/FrameworkMetadataBinding.ReferenceFixture.csproj -c Release --disable-build-servers -m:1 -p:UseSharedCompilation=false -p:WindowsDesktopAppRefPackageVersion=10.0.13 -warnaserror
```

The first metadata DLL SHA256 is `7d10d8a0d90e478dd4d915c9867cfd93e9acd887a23ad6bcb136c79ead7e5a20`; the separate binding DLL is `3b039e8110d176796ebb675650b4b5239b9b19d3e6d205532f12d44254590e5a`. Recorded before/after comparisons use those same binaries, not recompilations. Local empty Directory.Build files isolate ordinary caller policy; initial analyzer diagnostics and corrections remain in the original artifact history.

The metadata project has eleven entries: nine assertion-bearing probes cover all eleven canonical constructors, flags/sealing, documented monotonic flags and four explicit-false exceptions, actual FCE context inheritance versus explicit false, a custom FrameworkPropertyMetadata subclass overriding Merge/OnApply and exposing protected IsSealed, and documented Default trigger rejection. Two additional entries are **report-only**: ObserveOmissionVariants records constructor/assignment/trigger distinctions; ObserveReadOnlyOnApply records public values after base.OnApply and after read-only registration. Marker31 for either observation means report completion, not proof of native policies.

On the published-610d control the eleven metadata entries produced three markers31 (existing surface, explicit-false FCE and omission report) and eight actual failures from missing methods, sealed-base TypeLoadException, lost implicit inheritance and missing trigger rejection. The separate existing-API binding project uses numeric bit128 with the already available metadata constructor and FE.SetBinding; it therefore detects an operational failure independently of the new missing getter. Its old blocked case applied value7, read the source twice and subscribed once; the matched allowed control updated7→9.

Final-005 passes all **13 entries**: eleven metadata plus two binding, including the two report-only entries. Blocked binding now records ArgumentException with zero source reads/subscriptions/removals and value0; the allowed control still updates7→9. Read-only observation records ReadOnly true and binding eligibility false during the override after base.OnApply and after registration. Neither exception type nor hook ordering is claimed as native WPF behavior.

Use a NEW coherent runtime containing the original fixture, unchanged DecoratorRecovery.PortableHost and all required product families, then execute one method in a fresh bounded process with a new output directory:

```sh
DOTNET_GCHeapHardLimit=0x10000000 timeout --signal=TERM --kill-after=2s 20s dotnet /absolute/runtime/DecoratorRecovery.PortableHost.dll /absolute/runtime/FrameworkMetadataMerge.ReferenceFixture.dll FrameworkMetadataMergeFixture.Entry ProbeImplicitFceInheritance /absolute/new-output
```

For the supplemental project use FrameworkMetadataBinding.ReferenceFixture.dll and FrameworkMetadataBindingFixture.Entry. Require marker31 where appropriate, no observer/target errors, actualPrivateFramework true and exact source/actor/runtime digests before and after. Do not rerun the preserved BEFORE driver over existing outputs.

The reusable BCL-only public declaration reader is in Audit. Build its project and invoke the resulting FrameworkMetadataAudit.dll with reference and candidate PF/PC/WB DLL paths to emit declaration JSON; it reads no method bodies and never loads target assemblies. The tracked source/project/local policy files are byte-identical to the reader used for final proof. The selected FPM+Options+UpdateSourceTrigger projection matches reference13 exactly, including all public/protected signatures, constants and effective oblivious nullability; this is not a full behavior claim.

Compact selected evidence lives in docs/validation/framework-property-metadata/genuine. Original working histories remain under artifacts/framework-metadata-{610d-audit,merge-genuine,binding-genuine,merge-final005}. The original two coercion failures and four-case inheritance diagnostic remain unchanged. Detailed flagsNone/omission/default-trigger merge semantics are bounded RPF choices not exhaustively specified by public docs or observed on native WPF. Journal/navigation and cross-content-boundary inheritance behavior are not established by flag exposure; the legacy FE event ABI remains outside this feature.
