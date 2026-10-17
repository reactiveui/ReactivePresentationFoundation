# GeneralTransform3DGroup V821 validation handoff

This harness references the built candidate assemblies. It does not compile product source into a substitute assembly. FocusedTests uses the existing signed `RPF.Media.Tests` friend identity so a failure-producing `GeneralTransform3D` can be tested without adding a public constructor.

Authority: dotnet/wpf tag v10.0.0, `src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media3D/GeneralTransform3DGroup.cs` and `Generated/GeneralTransform3DGroup.cs`; verbatim copies retained under Guidance and licensed by the .NET Foundation under MIT. Genuine metadata: Microsoft.WindowsDesktop.App.Ref 10.0.13 `ref/net10.0/PresentationCore.dll`. No native Windows behavioral oracle was executed by the implementing agent.

Root-run recipe (replace candidate with an isolated directory containing built PresentationCore, WindowsBase, RPF.WindowsBase, RPF.Core and dependencies):

```sh
D=/workspace/ReactivePresentationFoundation/validation/GeneralTransform3DGroupParityV821
REF=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
CANDIDATE=/absolute/isolated/candidate
dotnet build "$D/GenuineCaller/GenuineCaller.csproj" -c Release -p:OfficialReferenceDirectory="$REF"
dotnet build "$D/Metadata/Metadata.csproj" -c Release
dotnet run --project "$D/Metadata/Metadata.csproj" -c Release --no-build -- "$REF/PresentationCore.dll" > genuine-metadata.json
dotnet run --project "$D/Metadata/Metadata.csproj" -c Release --no-build -- "$CANDIDATE/PresentationCore.dll" > product-metadata.json
dotnet run --project "$D/Metadata/Metadata.csproj" -c Release --no-build -- compare genuine-metadata.json product-metadata.json
dotnet build "$D/FocusedTests/FocusedTests.csproj" -c Release -p:CandidateDir="$CANDIDATE"
dotnet build "$D/CallerHost/CallerHost.csproj" -c Release
dotnet run --project "$D/CallerHost/CallerHost.csproj" -c Release --no-build -- "$CANDIDATE/PresentationCore.dll" "$D/GenuineCaller/bin/Release/net10.0/GeneralTransform3DGroupReferenceCaller.dll" Run product
```

Use the root's established TUnit isolated launcher and code-coverage instrumentation for execution. Measure the entire new group file for line and branch coverage; the implementing agent has not run builds or tests. Host prevents framework-assembly fallback and records actor/caller/dependency identities and SHA256. On a supported Windows runtime, use an isolated genuine implementation directory and origin `genuine` for an oracle attempt; reference assemblies are metadata/compile authorities only.

The group uses the internal WindowsBase Freezable default factory for owner-specific mutable collections, first-mutation promotion, and clone/freeze graph snapshots. Its only declared protected hook is CreateInstanceCore; metadata comparison retains all public/protected declarations without filtering. The inherited RPF GeneralTransform3D has no internal AffineTransform hook; this internal-only capability is not introduced here. A live cyclic transform graph can recurse during transformation just as the genuine group implementation does; no invented cycle rejection was added.

The root's retained [2026-10-17 validation record](../../docs/validation/general-transform3d-group-2026-10-17/README.md) now records five passing focused tests, whole-group-file line/branch coverage, four strict target-framework builds, and the full unfiltered metadata comparison. The earlier implementing-agent statement above describes the handoff, not the subsequent root validation. The capsule preserves the original nullable mismatch alongside the passing product metadata. For behavior and usage, see the [group guide](../../docs/general-transform3d-group.md).

The current accepted repeat uses .NET 10.0.13: all five tests pass with 38/38 group lines and 20/20 branches covered. ThreadAffinity now uses a dedicated thread with bounded join; the prior Task.Run test could reuse its owner's thread. The retained record includes that initial failure, the passing repeat, product execution of the genuine-reference caller, and whitespace-positive/three-negative metadata controls.
