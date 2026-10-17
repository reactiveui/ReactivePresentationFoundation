# Converter localization validation

`Program.cs` compares two resource keys against retained official WPF v10.0.0 source excerpts in `Provenance`, independently of product resources. That directory retains neutral and thirteen satellite excerpts, origin details, upstream license, and hashes. Its historical execution-status field describes the implementation handoff; the later verified execution is recorded separately.

The corrected .NET 10.0.13 run passes 132 cases, with parent/fallback and mixed-culture checks, wrong-language controls, and a missing-key control. Full exception matching includes the BCL parameter suffix through `new ArgumentException(expected, parameter).Message`. Resource additions have N/A executable-line coverage. Earlier invalid-prefix and relative-path attempts are retained as rejected evidence.

See the [retained evidence](../../docs/validation/request-cache-localization-2026-10-17/README.md). Native Windows bitmap captures cover French and Turkish only; this source-authority corpus does not extend that runtime claim.

The final v966 PresentationCore DLL/PDB is byte-identical to the v950 component used by the 132-case run. Fresh strict four-target managed builds and final actor/source identity evidence are retained in the capsule; source-input hashes bound the result to the tested inputs before the later build/SDK-only merge.
