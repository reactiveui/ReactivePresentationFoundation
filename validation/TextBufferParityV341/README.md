# Text buffer parity V341 — preparation only

Four absent PresentationCore types, 32 frozen reference rows: CharacterBufferReference (8), CharacterBufferRange (14), CultureSpecificCharacterBufferRange (5), TextSpan<T> (5). This directory contains independent public C# caller/host source, pinned official MIT guidance, reference/worklist snapshots, and root capture instructions. No preparer build, execution, test, product edit, or genuine result is claimed.

`GenuineCaller` references only the canonical Desktop **10.0.13** PresentationCore reference and BCL. It does not reference RPF or compile guidance. The actor host rejects reference assemblies, checks PresentationCore ownership, forbids fallback for missing WPF/RPF dependencies, and records SHA256, MVID, assembly references, reference-assembly flag, full nested exceptions, and actual assembly bindings. The located actor comes from genuine Desktop runtime **10.0.12 win-x64**. PresentationCore module initialization may block Linux even for these small types. See Guidance/PROVENANCE.md for exact source URLs, hashes, version distinctions, and limitations.

Root should run availability first, from the repository directory:

```sh
bash validation/TextBufferParityV341/capture-genuine.sh /workspace/ReactivePresentationFoundation/artifacts/text-buffer-v341-availability-001 Availability
```

The script checks manifests and official package/reference identity, copies source/doc/reference closure, builds the independent caller and host, retains original build stdout/stderr and project.assets.json, freezes caller/host DLL/PDB/runtimeconfig/deps, then reads both portable PDBs to capture **every document** with its original path, compiler checksum, checksum-algorithm GUID, retained bytes, and SHA256. Any missing document or checksum mismatch fails the capture. It records all actor DLL SHA256 identities, full PE metadata identities, and before/after source, reference, runtime and caller/host checks. It invokes only Availability by default and retains raw stdout/stderr/exit even when availability fails. Build failure retains its diagnostic files and stops.

Root must inspect the eight availability rows, nested initialization/resource/native/dependency failures, bindings, and `availabilityEstablished`. A successful file lookup/build, zero host exit, or expected-looking exception is insufficient. No error row from a blocked actor is a golden. If availability is blocked, preserve the original diagnostic and report genuine parity unverified.

To capture the full matrix after review, use the **same frozen bytes**:

```sh
bash validation/TextBufferParityV341/capture-full.sh /workspace/ReactivePresentationFoundation/artifacts/text-buffer-v341-availability-001
```

`capture-full.sh` records the full attempt even if availability is blocked; root must never accept those blocked observations as behavioral expectations. Alternatively, a fresh root capture with phase `Full` performs availability first and retains the full attempt. Every row has a unique ordered ID; duplicate IDs throw before serialization. No row-count or success count is claimed before genuine execution.

The matrix covers three current/UI cultures (invariant, fr-FR, tr-TR), managed string/array buffers (null, empty, one character, five UTF-16 code units including NUL/surrogates/non-ASCII), extreme/negative/zero/end/one-past-end offsets and lengths, validation precedence, default/Empty, full reference/range properties, typed/boxed/IEquatable equality and operators over ordered sample pairs, copy versus reconstructed buffers, same backing storage versus cloned equal content, and post-construction array mutation. It observes hash repeatability/copy consistency/equal-implies-equal-hash; raw identity hashes are deliberately omitted because object-identity hashes vary across runs. Range hash XOR reference hash is observed directly.

Pointer cases remain inside fixed scopes for the entire construction, equality, hashing and serialization-value preparation. Nonnull pointer lengths never exceed live allocation bounds, and shifted pointers use only the remaining live allocation. Null pointer tests use only address zero; no invalid nonzero addresses or reads beyond memory are attempted. No public content reader exists in this cohort. Pointer length zero/negative tests are constructor validation probes, not dereferences.

Culture-specific cases include null, invariant, neutral, specific, cached and mutable CultureInfo values; exact reference retention, nested range observations and culture mutation visibility are observed. TextSpan<int>, TextSpan<string>, and TextSpan<object> cover negative/min/max/zero lengths, null/content/object identities, mutable values, and class identity semantics. Results and exceptions are produced only by the actor. Exceptions retain type, message, HResult, parameter, stack, complete inner tree, loader children and aggregate children; stack/path diagnostics are evidence and require explicit normalization for later comparisons.

For later actual-product replay, substitute only the actor path and origin in the unchanged frozen-host/frozen-caller invocation. Do not rebuild against product source. Product implementation/integration, strict 32-row metadata, source-guided tests, portability and genuine behavioral parity are separate claims. This preparation accepts none of them.
