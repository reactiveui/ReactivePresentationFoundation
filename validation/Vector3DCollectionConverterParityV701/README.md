# Vector3DCollectionConverter V701 — verified product evidence

The converter and the collection's TypeConverter discovery attribute are implemented. See the [user guide](../../docs/vector3d-collection-conversion.md) and retained evidence index.

Root verified all four product target frameworks with strict zero-warning/zero-error builds. Complete public declared metadata against Microsoft.WindowsDesktop.App.Ref 10.0.13 PresentationCore matches: the constructor and four override rows, type/member flags, attributes, return metadata and parameter names/flags/nullability. The shared helper is under `validation/PointCollectionConverterParityV694/Metadata`; it compares parsed JSON with DeepEquals, accepts a whitespace-only formatting change and rejects independent name, flags and parameter mutations. Type references use full names rather than raw assembly identities; this is a declaration check, not an assembly identity equivalence claim.

Actual TUnit execution passed all three tests against `/tmp/converters-v713-actor`, built from `/tmp/rpf-converters-v704`. The whole converter coverage gate passed at 10/10 executable lines and 12/12 branches, both 100%. Retained raw Cobertura data and source hashes identify the scope. Actor SHA checks before and after execution passed. The initial v714 focused build failed NU1008; corrected central package versions passed at v715. Shared build logs contain all three converter projects.

GenuineCaller compiled strictly against genuine reference DLLs, and CallerHost compiled strictly. The unchanged frozen caller returned exit 0 for product Availability and Run. Genuine Availability and Run returned exit 1: DirectWriteForwarder initialization failed because api-ms-win-crt-heap-l1-1-0.dll was missing. A Run envelope without availabilityEstablished=true is not a genuine oracle. Native semantic parity remains unestablished.

Focused tests cover declared surface/discovery, base fallbacks, wrong/null inputs, descriptors, empty/multiple collections, mutable/frozen and culture formatting, malformed inputs and overflow-to-infinity delegation. Comparisons with collection Parse/ToString prove delegation only. Existing split-based collection grammar is unchanged and not certified as WPF-compatible.

The compact evidence preserves selected sources, caller DLL/PDB and actor PresentationCore DLL/PDB, metadata/controls, raw coverage, logs, replay envelopes and hashes. It omits runtime/native dependencies and is not a complete offline execution environment. This documentation pass ran no builds, tests, caller execution, Git or Python.
