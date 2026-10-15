# FrameworkContentElement context reference callers

This separate strict Microsoft WPF **10.0.13** caller preserves the original nine-entry ContentControlLogical DLL. Three methods on `ContentContextFixture.Entry` exercise the actual FCE DataContext property/DP metadata, canonical event add/remove/sender/property/old/new arguments, and real CC/UC logical adoption, local override, clear, detach and reparent.

Build from the repository root with the required SDK activated:

```sh
dotnet build validation/ContentContext/ReferenceFixture/ContentContext.ReferenceFixture.csproj -c Release --disable-build-servers -m:1 -p:UseSharedCompilation=false -p:WindowsDesktopAppRefPackageVersion=10.0.13 -warnaserror
```

The first build passed with zero warnings/errors using 206 Microsoft reference assemblies and no RPF assembly references. Its immutable DLL SHA256 is `b6010c6ce0c53c0d55c083766cda79048d7b525f31dcd886fbc077f7539ce6a5`. Recorded comparisons always replay this original binary.

On published 4bdd products the three methods failed with the actual missing DataContextProperty field or canonical delegate type. An intermediate coherent final-018 product passed property/subscription cases but missed the first inherited-context event: all lifecycle states were correct, eventCount was four instead of five. That negative is retained unchanged. Final-026 passes all three original methods with marker 31; the lifecycle method reports all five exact transitions. A separate unchanged genuine diagnostic records the first adoption event with old null/new first, exact sender/property and count one. No expectation or original actor was changed to obtain the positive.

Use the existing DecoratorRecovery.PortableHost and a NEW coherent runtime directory containing the original fixture. Each method runs in a fresh bounded process with a new output directory:

```sh
DOTNET_GCHeapHardLimit=0x10000000 timeout --signal=TERM --kill-after=2s 20s dotnet /absolute/runtime/DecoratorRecovery.PortableHost.dll /absolute/runtime/ContentContext.ReferenceFixture.dll ContentContextFixture.Entry ProbeLogicalAdoptionClearAndReparent /absolute/new-output
```

Require marker 31, no target/observer errors, the expected actual nondefault PresentationFramework path/hash, and source/actor/runtime inventories unchanged before and after. `artifacts/content-context-genuine` holds first-source/reference/actor/baseline proof; `artifacts/content-control-logical-final018` retains the negative; `artifacts/content-control-logical-final026` holds the final twelve-caller summary, diagnostic, metadata projection and guards. Final WB131 also passes unchanged on the new WB bytes.

Official public documentation establishes inherited context and explicitly does not guarantee relative binding/event order. Shared FE/FCE DP identity, null default and the exact synchronous sequence here are bounded RPF expectations, not native WPF observations. Native UI timing and full FCE parity are not claimed. The existing FE EventHandler-shaped event and FrameworkPropertyMetadata merge limitations remain separate work; this feature adds the canonical FCE event without changing the FE event ABI.
