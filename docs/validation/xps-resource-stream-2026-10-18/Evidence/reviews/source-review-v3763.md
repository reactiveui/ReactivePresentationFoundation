# XpsResourceStream independent review v3763

## Decision

**Accept the v3757 source/test proposal unchanged for root verification.** No corrected overlay is required. The product declaration is the portable passive carrier in the pinned WPF source, the focused fixture resolves the intended project in both its proposal and final repository locations, and every executable product statement is reachable. This is source acceptance, not a claim that the unexecuted root gates passed.

The reviewed packet is `/workspace/scratch/reach-passive-struct-audit-v3757`. Its seven entries pass `sha256sum -c PACKET.sha256`. No live repository file was changed. This review did not run a build, test, analyzer, managed program, metadata extractor, authored script, Git operation or network request.

## Authority and provenance

The retained authority is coherent and independently rechecked:

- dotnet/wpf source archive for commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`: 20,720,666 bytes, SHA-256 `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`;
- complete upstream `XpsPackagingPolicy.cs`: SHA-256 `2babd8ec9222be228049f6edaef464ecfcffc8c63113ae9a4f76e1cfbcd67bb2`; the retained 95-line excerpt is the exact beginning of that file after omission of its UTF-8 BOM and contains the complete `XpsResourceStream` declaration;
- upstream WPF `LICENSE.TXT` and live `src/RPF.ReachFramework/DOTNET-WPF-LICENSE.txt`: byte-identical, 1,115 bytes, SHA-256 `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b`;
- Microsoft.WindowsDesktop.App.Ref 10.0.13 package: SHA-256 `0a3a1df1fdcc315d3eb636ccded23ba1ba43bb32557dcf75c0d9adf2c6560480`; its `ReachFramework.dll` entry is 49,960 bytes and SHA-256 `e0778034b9a4f63dd36c01c0be81bd30eed44587094a63798d0283242e46e482`, its XML is `30c6d3b2e62983a90f5d7a93b760c1721053d2690e482efd13649fd368ef444c`, and its nuspec is `bd2cf2e640e348958c168bada063cce2e0ac09e6d1282186d60e4f94c948ff46`;
- Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 package: 39,195,063 bytes, SHA-256 `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2`; its `runtimes/win-x64/lib/net10.0/ReachFramework.dll` entry is 1,578,832 bytes and SHA-256 `cf1d5720787ef5b35271db8a2b4a22cdbe7a6f7dba28ca69e293c8e1fe89d921`;
- both desktop packages retain the same 1,137-byte CRLF license, SHA-256 `a89886665765362eb77e0f8e26602c924520041d1711b2eedc136434fe4d01ab`; the runtime nuspec is `a0ffed4f68e380b58660955bf8812e67c470f6cb42e4d610d11cc08402b5e413`.

The retained reference manifest identifies MVID `571c56cf-cca1-4431-b77f-f4a9e8a7803e`; the retained runtime manifest identifies MVID `b981520b-8217-4197-88b4-302cefe0a0b0`. The runtime bytes contain product string `10.0.13-servicing.26504.104+4099f83977f4d29604a9aeb971fb0a7bc1d5f699`. The SHA-matched reference and runtime inventories independently record `System.Windows.Xps.Serialization.XpsResourceStream` in physical owner `ReachFramework` as `Public, BeforeFieldInit`, direct `System.Object`, with no interfaces or type custom attributes. The generated reference declaration supplies the exact six-row public surface.

## Contract and storage findings

The proposal preserves the exact portable contract:

- public, concrete, unsealed, non-generic class `System.Windows.Xps.Serialization.XpsResourceStream` in assembly `ReachFramework`;
- one public constructor `(Stream stream, Uri uri)`, with canonical parameter names, ordinary by-value flags and oblivious reference nullability;
- public getter-only, oblivious `Stream Stream` and `Uri Uri` properties;
- public parameterless `void Initialize()`;
- private mutable fields `_stream : Stream` and `_uri : Uri`, each with exactly `Private` field flags rather than `initonly`;
- no implemented interface, finalizer, equality/hash override, event, setter, validation, cloning, package operation or I/O.

The constructor stores both arguments by reference, including null. Both getters return the stored references. `Initialize()` assigns null to `_uri` and then `_stream`; repeated calls remain harmless. The class does not implement `IDisposable`, does not dispose or mutate the supplied stream, and does not transfer ownership. This matches the complete licensed body. The class-level CA1001 suppression accurately documents caller ownership and remains source-only when `CODE_ANALYSIS` is undefined.

`#nullable disable annotations` is required because the repository globally enables nullable annotations while genuine WPF exposes oblivious parameters and returns. Explicit getters avoid `CompilerGeneratedAttribute`. The CA1001, SST2241 and SST1420 suppressions follow existing product conventions. `SuppressMessageAttribute` is conditional, the repository does not define `CODE_ANALYSIS` for this owner, and the fixture rejects emitted custom attributes.

The source-backed private field result is verified against the complete upstream source. A fresh private-member extraction from the runtime DLL was prohibited for this delegated review; if root treats private runtime layout as an acceptance contract, the root metadata gate must compare those two fields before acceptance.

## Fixture and coverage review

`proposed/validation/ReachXpsResourceStreamParityV3757/ReachXpsResourceStreamParityV3757.csproj` is integration-correct. Its `../../src/RPF.ReachFramework/RPF.ReachFramework.csproj` reference resolves to the proposal source from the private packet and to the live product source after the documented directory mapping. TUnit and Microsoft Testing code coverage use the repository's central versions and match current validation conventions. SDK default compile inclusion means no product project-file edit is needed for the new source file.

The three unexecuted tests cover constructor identity/null acceptance, both getters, both `Initialize()` assignments, repeated reset, stream usability and position/length preservation, public ownership/type/member flags, parameter names/flags, oblivious nullability, absence of emitted attributes, and the two exact private mutable fields. Interface count zero also proves the type does not acquire `IDisposable`.

All executable statements in the complete product file are reached: two constructor assignments, two getters and two reset assignments. The implementation contains no conditional branch. Expected coverage is therefore 100% executable lines and a zero branch denominator; root must use the measured PE/PDB result and require at least 98% lines, treating branches as N/A only if the measured denominator is zero.

## Exact integration paths and root gates

Copy without content changes:

- `/workspace/scratch/reach-passive-struct-audit-v3757/proposed/src/RPF.ReachFramework/XpsResourceStream.cs` -> `/workspace/ReactivePresentationFoundation/src/RPF.ReachFramework/XpsResourceStream.cs`
- `/workspace/scratch/reach-passive-struct-audit-v3757/proposed/validation/ReachXpsResourceStreamParityV3757/Contracts.cs` -> `/workspace/ReactivePresentationFoundation/validation/ReachXpsResourceStreamParityV3757/Contracts.cs`
- `/workspace/scratch/reach-passive-struct-audit-v3757/proposed/validation/ReachXpsResourceStreamParityV3757/ReachXpsResourceStreamParityV3757.csproj` -> `/workspace/ReactivePresentationFoundation/validation/ReachXpsResourceStreamParityV3757/ReachXpsResourceStreamParityV3757.csproj`

Root still must build `RPF.ReachFramework` for `net8.0`, `net9.0`, `net10.0` and `net11.0` under strict analyzers; run the focused fixture; measure complete-file line/branch coverage; and run exact fresh public/protected REF/runtime/candidate metadata comparison, including type/member flags, parameter names and flags, properties/accessors, custom attributes and nullability. Compare private field metadata too if private runtime parity is part of the accepted scope. No XPS packaging, resource acquisition/release, serializer, signing, Windows execution or native behavior should be credited to this carrier.

Package description, owner README and user documentation are intentionally outside this source/test review and require the repository's separate documentation follow-up before package-level acceptance.
