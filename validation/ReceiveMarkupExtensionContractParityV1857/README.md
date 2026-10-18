# IReceiveMarkupExtension declaration contract v1857

The proposed production file directly declares the canonical obsolete interface
in RPF.WindowsBase.Facade (assembly WindowsBase 10.0.0.0, Microsoft WPF token).
The frozen1711 rank173 type is absent from actual source, generated output and
schema. This adds its one declaration row without a forwarder or owner debt.
MarkupExtension already belongs to the existing System.Xaml project. No new
prerequisite, parser, receiver engine or markup execution behavior is introduced.

The one abstract method has exactly the canonical three oblivious parameters,
names, flags and ObsoleteAttribute message. The proposed source keeps the three
repository copyright lines and upstream .NET Foundation MIT notice. Source,
license, exact genuine Microsoft10.0.13 metadata and hashes are retained under
source/. No production executable IL exists; line and branch coverage are N/A.

Root verification passed for the frozen v1881 candidate: strict product build (zero warnings/errors), exact raw metadata equality (56 leaf and 34 cardinality mutation rejections), official/candidate PE checks, fifteen named metadata negatives and whitespace positive, genuine-reference caller execution, CS0535 for an incomplete implementation, and fifteen damaged-closure negatives with a pristine positive and unchanged DLL/PDB hashes. [Retained evidence](../../docs/validation/receive-markup-extension-2026-10-18/README.md) records the source-bound scope; genuine Windows execution and parser integration are outside these checks. The procedure below supports replay; the preparing worker did not run builds or tests.

1. Build the normal actual projects privately with this source integrated.
   SourceFixture additionally links the exact production source and references
   the real existing RPF.System.Xaml project; it never invents MarkupExtension.
   Preserve the actual eight physical runtime assemblies and independently seal
   them as CANDIDATE-SHA256SUMS with eight basename entries. Build the metadata
   tool with SDK11 RC2; its target is net11.0 and installed runtime11 RC2.
2. Set OFFICIAL_DESKTOP_REF to the genuine WindowsDesktop10.0.13 ref/net10.0
   directory, OFFICIAL_CORE_REF to the genuine core10.0.13 ref/net10.0 directory.
   Run Metadata.dll extract <official WindowsBase.dll> System.Windows.Markup.IReceiveMarkupExtension,
   then the same extraction against the actual candidate WindowsBase.dll.
   Keep both complete JSONs. Run compare <official.json> <candidate.json>.
   The unfiltered contract includes every declared public/protected member,
   attribute, signature, parameter, return, effective nullability and flag; no
   owner, sourceModule, attribute or nullable normalization exists. Provenance
   source/hash/MVID remain separate and are intentionally not equality fields.
3. Run pe <official WindowsBase.dll> and pe <candidate WindowsBase.dll>. The PE
   gate enforces one direct canonical-owner type, exact type and method flags,
   exact table cardinalities, no inherited interfaces, no forwarder, three exact
   parameter rows, actual System.Xaml/System.ComponentModel prerequisite owners and
   method RVA=0. Full metadata separately checks the complete attribute payload.
4. Run bash run-metadata-controls.sh <dotnet> <Metadata.dll> <official.json> <new-private-output>.
   Fifteen named metadata mutations must fail and whitespace must pass. Every
   comparison independently mutates all leaves and every array cardinality.
5. Build GenuineCaller/GenuineCaller.csproj with OfficialReferenceDirectory set
   explicitly to the genuine10.0.13 reference directory. Its four real SDK WPF
   references are SHA256 pinned and resolved paths retained and checked. A
   separate private build with DefineConstants=OMIT_RECEIVE_MARKUP_EXTENSION
   must fail CS0535. Compile the caller once against genuine SDK, then reuse the
   unchanged caller DLL for candidate execution; no candidate compilation of it.
6. Build CallerHost with CandidateDir pointing to the isolated actual closure.
   The host defaults net10/runtime10.0.13; root may explicitly select available
   runtime11 without changing GenuineCaller. Before dispatch, the guard requires
   all eight physical files, their sealed hashes, WPF identities and exact loaded
   paths/hashes. Run --guard-only, then normal host execution. The genuine caller
   implements the exact obsolete interface, checks three-argument dispatch and
   null forwarding, and proves no extension/service-provider method was invoked.
   This is a consumer fixture, not a XAML engine claim.
7. Run bash run-closure-controls.sh <dotnet> <host-output> <new-private-output>.
   Fifteen isolated negative cases remove each physical assembly, add duplicate,
   unknown ninth, missing, malformed, wrong-hash or path entries, and truncate a
   physical assembly. Each must fail before consumer dispatch. Positive guard
   execution must pass first. Retain each log and the exact candidate manifest.

No candidate closure or immutable baseline binaries were fabricated or copied
into this proposal; root produces and seals the real candidate after integration.
