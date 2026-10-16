# VisibilityEnumParity

This fixture validates the `System.Windows.Visibility : byte` declaration against Microsoft.WindowsDesktop.App.Ref 10.0.13 and records execution of a canonical-reference-compiled caller against RPF. The [contract and ABI notes](../../docs/visibility-enum.md) explain the change from RPF's former implicit `Int32` storage.

`Metadata/Program.cs` reads PE metadata without loading the target runtime. It records type flags/base/interfaces/custom attributes; every public field including `value__`, its flags/signature/custom attributes/constants; and public declared method, property and event counts. The byte literals are `Visible = 0`, `Hidden = 1`, and `Collapsed = 2`.

`Genuine/Calls.cs` compiles against the canonical reference assemblies without product project references. Its unchanged assembly is loaded by `Runner/Program.cs` against the candidate assemblies. For all 256 byte values, the runner checks 16 observations: underlying type, generic size, boxed/nullable/array round trips, `G/F/D/X` formatting, defined-value detection, parsing, `Enum.ToObject`, hash code, convertible type code, comparison, and boxed type identity. It additionally checks rejection of all 253 unnamed values by actual `UIElement.Visibility` assignments, sequential `byte / Visibility / byte` size 3 and offsets 1/2, and actual focus eligibility and focus clearing through Hidden/Visible/Collapsed transitions.

The matching official WPF runtime cannot execute the enum probe on Linux because its native module initializer fails. Expected results are therefore metadata-derived; the caller's canonical compilation and candidate execution do not establish genuine official-runtime behavioral parity.

Retained evidence:

| Record | Meaning |
| --- | --- |
| [canonical-reference.json](records/canonical-reference.json), [canonical-runtime.json](records/canonical-runtime.json), [reference-runtime-metadata-parity.json](records/reference-runtime-metadata-parity.json) | Official reference and runtime declarations agree exactly. |
| [before-candidate.json](records/before-candidate.json), [before-metadata-parity.json](records/before-metadata-parity.json), [before-caller.stderr.txt](records/before-caller.stderr.txt) | Earlier candidate exposes `Int32`, size 4 and eight-digit hex formatting; canonical caller fails. |
| [after-candidate.json](records/after-candidate.json), [after-metadata-parity.json](records/after-metadata-parity.json), [candidate-observations.json](records/candidate-observations.json) | Initial byte candidate metadata and caller results. |
| [root/candidate-metadata.json](records/root/candidate-metadata.json), [root/comparison.json](records/root/comparison.json) | Independent root metadata extraction and exact comparison pass. |
| [root/candidate-observations.json](records/root/candidate-observations.json) | Independent root execution passes all 256 × 16 checks, 253 invalid assignments, struct ABI and actual focus smoke. |
| [root/inputs-before.sha256](records/root/inputs-before.sha256), [root/inputs-after-check.txt](records/root/inputs-after-check.txt) | Exact composed inputs and canonical caller remain unchanged across root verification. |
| [root/pdb-proof.json](records/root/pdb-proof.json) | Exact candidate assembly/PDB hashes, matching CodeView/PDB GUIDs, source checksum, zero declared methods and zero executable points. Coverage is N/A. |
| [abi-impact.json](records/abi-impact.json) | Source audit, external ABI consequences and existing test constant adaptation. |
| [product-build/build.log.gz](records/product-build/build.log.gz), [product-build/sources-before.sha256](records/product-build/sources-before.sha256), [product-build/sources-after-check.txt](records/product-build/sources-after-check.txt) | Strict PresentationCore build succeeds in 36.06 seconds, zero warnings/errors, with source hashes unchanged. |

The independent root execution targets `artifacts/visibility-enum-composed-v5/actor/PresentationCore.dll`, SHA-256 `3BA76213654C0D961EB6CC54B8C616A9B26D219B01E32CD1E930DB1C4C0403DA`. Its evidence is specific to those recorded bytes.

The audit found no product struct fields or P/Invoke signatures containing `Visibility` and no product negative or over-255 constant casts. External consumers with enum-containing structs must account for byte storage and rebuild against the corrected declaration. `tests/RPF.Presentation.Tests/VisibilityTests.cs` uses `(Visibility)byte.MaxValue` in place of `(Visibility)int.MaxValue`; this preserves a compilable invalid-value assertion. Existing suite and hourly regression execution are not claimed by this validation.
