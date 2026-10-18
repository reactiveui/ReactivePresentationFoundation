# IEasingFunction declaration contract v1912

Direct PresentationCore 10.0.0.0, token31bf3856ad364e35 interface: one abstract
`double Ease(double normalizedTime)` declaration and zero executable bodies.
Line/branch coverage N/A. No animation engine behavior is supplied or claimed.
Canonical v10.0.0 source/MIT license and frozen1711 worklist row are retained in source/.

Root verification completed against the frozen v1928 candidate and its retained source closure. Strict v1921 build and v1931 genuine SDK caller/host builds have zero warnings/errors. Exact v1935 raw metadata equality rejects 32 leaf and 22 cardinality mutations; official/candidate PE checks confirm one abstract method with RVA zero and no executable production body. Fourteen named metadata negatives plus whitespace positive pass. The bounded genuine SDK caller passes finite/out-of-range, signed-zero, NaN and infinity bit-identity checks in its consumer-owned identity implementation. All fifteen v1941 isolated closure negatives and the positive pass; OMIT_EASE fails CS0535. The steps below describe reproduction, not pending work.

1. Integrate production and fixture into a private checkout; build actual projects.
   SourceFixture optionally compiles the exact linked production source with real
   WPF identity props. Seal the eight-file guarded manifest (the frozen actor also retains ten root DLLs, twenty-six satellites and six matched DLL/PDB pairs) as CANDIDATE-SHA256SUMS.
2. Build Metadata/Metadata.csproj (existing runtime11 tool). Set OFFICIAL_DESKTOP_REF
   and OFFICIAL_CORE_REF to genuine10.0.13 reference directories. Extract with
   `Metadata.dll extract <PresentationCore.dll> System.Windows.Media.Animation.IEasingFunction`
   for official and candidate, preserve both JSONs, then `compare <official.json> <candidate.json>`.
   Full raw equality includes every declared public/protected member and attribute,
   nullability, parameters, return, flags and ownership; no normalization.
3. `Metadata.dll pe <PresentationCore.dll>` for both. Exact direct interface,
   canonical identity, flags, one abstract RVA-zero method, one parameter row,
   double return/input signature and absence of extra tables/forwarders must pass.
4. Run `bash run-metadata-controls.sh <dotnet> <Metadata.dll> <official.json> <output>`.
   Fourteen named negative controls and whitespace positive control, plus built-in
   all-leaf and array-cardinality mutations, must be retained.
5. Build GenuineCaller with OfficialReferenceDirectory pointing to genuine10.0.13
   desktop refs. All four SDK WPF hashes and resolved paths are checked. Compile
   once and reuse unchanged beside candidate. A separate private build setting
   DefineConstants=OMIT_EASE must fail CS0535.
6. Build CallerHost with explicit CandidateDir. Run --guard-only then normal.
   Guard requires all eight sealed physical files and exact loaded paths/hashes,
   canonical WPF identities, and no official fallback. Consumer-owned implementation
   receives finite/out-of-range, signed zero, NaN and infinities; returns same bits.
   This demonstrates interface dispatch only; identity easing belongs to fixture.
7. Run `bash run-closure-controls.sh <dotnet> <host-output> <output>` and retain
   all negative logs. Runtime10.0.13 is default; root may select installed runtime11
   for host without changing the genuine net10 caller DLL.

No baseline/candidate DLLs are included. Root is sole verifier and integrator.

## Consumer guide and verification scope

The [IEasingFunction contract guide](../../docs/easing-function-contract.md) describes
`double Ease(double normalizedTime)` and a consumer-owned implementation. The
interface supplies no clamping, easing implementation or animation engine
integration. Special-value forwarding in the proposed caller fixture describes
that fixture's identity implementation only.

The [evidence dossier](../../docs/validation/easing-function-2026-10-18/README.md)
retains actual build, exact metadata, PE and consumer/control receipts. The frozen
v1928 candidate binds all 1,135 product PDB documents to its retained sources;
the live IEasingFunction declaration matches those scoped bytes. This is a
source-bound snapshot, not an exact-current-main build claim. Zero executable
product IL and line/branch coverage N/A are confirmed by exact PE verification. No genuine Windows WPF
runtime execution or broader animation parity is claimed.
