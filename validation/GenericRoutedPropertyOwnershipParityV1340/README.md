# Generic routed property ownership validation preparation

This harness is prepared for root execution; no acceptance or execution result is claimed here.

Build `OldCaller/OldCaller.csproj` with explicit `-p:OldCandidateDir=<preserved actor1314 directory>` before substitution. Its references deliberately contain no PresentationFramework, and its source is the existing comprehensive typed-dispatch caller. Preserve its DLL and hash; do not rebuild it against the new actor. Build `GenuineCaller/GenuineCaller.csproj` with `-p:OfficialReferenceDirectory=<genuine WindowsDesktop 10.0.13 ref/net10.0>`.

Build `CallerHost/CallerHost.csproj` with explicit `-p:CandidateDir=<new actor directory>`. Run it separately with each caller DLL path. The host prints caller hashes, checks physical PF ownership and PC forwarding, and executes the unchanged callers' constructors, closed generic delegates, derived protected dispatch, multicast/errors, reference values, and actual routed dispatch. Use the physical actor closure for each target framework, with runtime selection independently recorded by the executor.

Build `Metadata/Metadata.csproj`. Run `ownership <assembly>` for both PC and PF implementation and reference outputs on all four TFMs. Run `extract <assembly> <full-type-name>` for **both** `System.Windows.RoutedPropertyChangedEventArgs`1` and `System.Windows.RoutedPropertyChangedEventHandler`1` against genuine and candidate PF; set `OFFICIAL_DESKTOP_REF` and `OFFICIAL_CORE_REF` to genuine ref directories. `compare <genuine.json> <candidate.json>` requires raw contract equality, including nullable encoding, and mutation-checks every metadata leaf. The shared extractor covers declared public/protected metadata; the root's independent raw metadata tool must additionally cover private fields and complete assembly-reference/export rows before acceptance.

## Migration constraint

PresentationFramework now physically owns both generic types, matching WPF. PresentationCore carries binary forwarders compiled against pinned genuine PF8 on net8, PF9 on net9, and PF10 on net10/net11. Lower-target forwarder destinations retain their genuine version identities and rely on runtime binding to the deployed PF10 implementation; this is not an exact-PF10 AssemblyRef claim for net8/net9.

Former PC-only source consumers must add a PresentationFramework reference. Former PC-only binary deployments must supply PresentationFramework and its closure to resolve the moved types. The standalone PC package cannot depend on PF because PF already depends on PC. WPF-compatible applications and the RPF SDK already include PF. PackageDownload supplies compiler inputs only and introduces no runtime package dependency or MSBuild project cycle.
