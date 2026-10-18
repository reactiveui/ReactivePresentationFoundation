# Ribbon KeyTip carrier review v3755

## Decision

**Reject the v3743 proposal as written.** The public signatures and behavior are substantially correct, but its storage rewrite contradicts the pinned WPF implementation and runtime. The corrected overlay in this directory is suitable for root review and execution; it has not been built or run.

## Blocking findings

1. `proposed/src/RPF.Ribbon/KeyTipAccessedEventArgs.cs` in v3743 replaces the genuine auto-property with `_targetKeyTipScope` and explicit accessors. Pinned source commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d` declares `public DependencyObject TargetKeyTipScope { get; set; }`. The pinned 10.0.13 runtime contains the private name `<TargetKeyTipScope>k__BackingField`. The proposal instead emits `_targetKeyTipScope`, omits the field's `CompilerGeneratedAttribute`, and omits the compiler-generated accessor attributes. This is a real private/runtime metadata mismatch.
2. The v3743 test asserts that both accessors lack `CompilerGeneratedAttribute`, so it locks in the mismatch rather than detecting it. It also does not inspect the private field.
3. The delegate metadata test covers only `Invoke`. The pinned public/protected inventory has four delegate rows: `.ctor(object object, IntPtr method)`, `Invoke(object sender, KeyTipAccessedEventArgs e)`, `BeginInvoke(object sender, KeyTipAccessedEventArgs e, AsyncCallback callback, object object)`, and `EndInvoke(IAsyncResult result)`. Flags, implementation flags, return metadata and the other parameter names were untested.
4. The v3743 test only partially checks custom attributes and nullable-oblivious metadata. It does not inspect the constructor, property, dispatch hook, method returns, delegate-generated methods, the setter parameter, or the backing field. The source directive itself is correct: `#nullable disable annotations` preserves the annotation-oblivious WPF signatures.

## Corrected overlay

- `proposed/src/RPF.Ribbon/KeyTipAccessedEventArgs.cs` restores the genuine auto-property and exact dispatch body. Copy it to `src/RPF.Ribbon/KeyTipAccessedEventArgs.cs`.
- `proposed/validation/RibbonKeyTipAccessedCarrierParityV3755/Contracts.cs` covers construction, independent mutation, null storage, typed dispatch, null sender, multicast order, handler exception identity, wrong-handler rejection, null-handler failure, class flags/inheritance, the runtime backing field, compiler-generated attributes, nullable-oblivious signatures, and the complete delegate surface.
- `proposed/validation/RibbonKeyTipAccessedCarrierParityV3755/RibbonKeyTipAccessedCarrierParityV3755.csproj` pins runtime 10.0.13 and references the actual `RPF.Ribbon` project. Copy the directory to `validation/RibbonKeyTipAccessedCarrierParityV3755/` and invoke that project explicitly.

The product project needs no edit. `RPF.Ribbon.csproj` uses SDK default compile inclusion, and `RPF.slnx` already includes `src/RPF.Ribbon/RPF.Ribbon.csproj`. Repository validation projects are intentionally standalone and are not listed in `RPF.slnx`; the focused project therefore needs explicit root invocation rather than a solution entry.

## Authority checked

- WPF source archive SHA-256: `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`.
- Pinned source member SHA-256: `072d2ce72cb8bd9249971708d15663237a2a584448e183c9917ca7e105eda3fc`.
- Microsoft.WindowsDesktop.App.Ref 10.0.13 Ribbon DLL SHA-256: `42a2ea8057eb03957bdc53fb12f9824a2570c55dbcf6111f37fb7dc4bbfab448`.
- Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 package SHA-256: `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2`.
- Retained runtime Ribbon DLL SHA-256: `985fe06a61b1736170d66f8ac1fea06733bd621ec9631194268ead660a23a611`.

The official reference inventory confirms a public nonsealed `BeforeFieldInit` class directly deriving from `RoutedEventArgs`, one public parameterless constructor, public get/set `DependencyObject TargetKeyTipScope`, protected virtual `InvokeEventHandler(Delegate genericHandler, object genericTarget)`, and a public sealed delegate. The reference assembly omits private implementation storage; the pinned runtime/source are the authority for the backing field and compiler-generated runtime metadata.

## Expected root verification

The corrected tests call every product body: constructor, auto getter, auto setter, the typed cast and handler invocation. The delegate has no ordinary source body. Expected focused product coverage is 100% line coverage with a zero branch denominator (N/A), exceeding the 98% threshold. This is reachability analysis only; root must measure the actual result from the Release actor DLL/PDB.

Root should separately compare raw metadata for the candidate reference assembly against the pinned 10.0.13 reference DLL and the candidate implementation assembly against the pinned runtime DLL. That comparison must retain private fields and all type/member/return/parameter custom attributes rather than normalize away `CompilerGeneratedAttribute` or nullable metadata.

No managed program, build, test, syntax check, Git operation or network operation was run during this review.
