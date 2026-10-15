# ContentControl logical-ownership reference callers

Nine ordinary public callers compile strictly against Microsoft.WindowsDesktop.App.Ref **10.0.13**, then run unchanged on RPF. They cover direct visual materialization, FE/FCE logical adoption and replacement, inherited context, ordinary ContentControl/UserControl protected OnContentChanged overrides, inherited LogicalChildren enumeration, reentry before base, skipped-base behavior, and a standalone ContentPresenter copying and clearing an already CC-owned FCE without taking its logical ownership.

Build from the repository root after activating the required SDK:

```sh
dotnet build validation/ContentControlLogical/ReferenceFixture/ContentControlLogical.ReferenceFixture.csproj -c Release --disable-build-servers -m:1 -p:UseSharedCompilation=false -p:WindowsDesktopAppRefPackageVersion=10.0.13 -warnaserror
```

The local empty Directory.Build files isolate the genuine caller from product build settings. The first build passed with zero warnings/errors; its resolved set contains 206 Microsoft reference assemblies and no RPF assembly references. Its immutable DLL SHA256 is `f0adb545e9a7ac60bc1b3f20a0aba2bb77a0cf36e3ef80a245edc2f021179fd9`. Rebuilding later produces a new actor; recorded comparisons use this original DLL.

The published 4bdd control produced one passing visual control, seven returned failure markers, and one actual missing FCE DataContext getter. All nine original callers pass with marker 31 on coherent final-026 products. The separate ContentContext fixture adds three canonical property/event callers. Its missing-first-event intermediate failure and final five-event success remain separate receipts.

To reproduce a caller, place the original fixture and the real DecoratorRecovery.PortableHost with a coherent product closure in a NEW runtime directory. Run each method in a fresh process with the recorded heap bound; the output directory must be new:

```sh
DOTNET_GCHeapHardLimit=0x10000000 timeout --signal=TERM --kill-after=2s 20s dotnet /absolute/runtime/DecoratorRecovery.PortableHost.dll /absolute/runtime/ContentControlLogical.ReferenceFixture.dll ContentControlLogicalFixture.Entry ProbeContentControlOverride /absolute/new-output
```

The host calls the real WpfCompatibilityHost and records assembly loads during invocation, including the actual nondefault PresentationFramework path/hash. Check marker 31, no target/observer errors, actualPrivateFramework true, and complete source/actor/runtime SHA256 inventories before and after. A process exit alone is insufficient.

Original source/reference/build/baseline guards are under `artifacts/content-control-logical-genuine`; final observations, selected metadata comparison and guards are under `artifacts/content-control-logical-final026`. These local artifacts retain the first DLL, sources and exact reference paths. The parent guide packages selected text evidence rather than distributing Microsoft binaries.

These are bounded RPF behavioral expectations. Genuine reference compilation proves ordinary caller compatibility; RPF execution does not establish native WPF callback, exception, null or reentry timing. Plain data enumeration does not give data objects a Parent property. The visual control verifies materialization/layout, not pixels. Genuine template-tree construction is outside this caller because existing RPF factory extensions differ from WPF; real template composition is tested separately. The known FrameworkPropertyMetadata merge gap is separately recorded and is not repaired by this caller.
