# Actual comparison failure validation

The independent C# proof passed strict .NET 10 compilation with zero warnings/errors and completed with exit zero and empty stderr. All 16 targeted requests across ten scenario groups rejected the expected failure and produced no accepted comparison output. The [raw proof](negative-proof.json), [proof stdout](proof-stdout.txt), [strict footer](build-footer.txt) and parent receipt preserve exact source/binary/log guards. Malformed fixtures supply negative validation only; they are not rendering or performance evidence.

| Group | Requests |
| --- | --- |
| Invalid flags/bounds | Zero frames, duplicate alias, missing required flag, NaN timeout, excessive timeout |
| Existing output | Preserve occupied output bytes |
| Missing inputs | Probe DLL and executable |
| Nonzero child | Exit 23 with actual bounded diagnostics |
| Running-child timeout | Actual still-running child rejected within bounded cleanup |
| Inherited pipe | Actual child exited while a live descendant held both pipes |
| Malformed JSON | Invalid JSON rejected |
| Multiple/oversized JSON | Multiple records and over-bound output rejected |
| Duplicate JSON keys | Duplicate schema rejected |
| Bundle drift | Native fixture bytes changed after admission rejected |

The inherited-pipe case returned failure after 3.1127795 seconds with a configured three-second process/pipe deadline. Its [case receipt](inherited-pipe-case.json) and [actual parent result](inherited-pipe-parent-result.json) record 100 positive live-holder/exited-child observations spanning 2.7882138 seconds and a holder still alive when the parent returned. This establishes an inherited-pipe deadline rather than a merely slow executing child. The proof subsequently performed bounded owned fixture cleanup; the product runner is not claimed to kill descendants after their parent has already exited.

Earlier [round-one stderr](harness-round1-stderr.txt) records missing proof of the holder's process identity. [Round-two stderr](harness-round2-stderr.txt) records the proof waiting for an inactive Linux zombie as if it were still executing. Both were harness issues repaired in the independent proof. The unchanged comparison host already enforced the three-second deadline; no product repair followed these failures. Final cleanup establishes fixture processes inactive, with an unreaped Linux zombie permitted after the genuine pipe observation; reaping by an external owner is not claimed.

The proof guarded original production inputs, worked on private malformed-fixture copies and left the original bundle bytes unchanged. The comparison host remains SHA256 db123325f12dda5cfd76896314da7263ea536450091951c542babdbf2a2e6be4 through both positive controls and negative validation. The measured child probe remains the distinct fab579d5f62b12c30029e7428d9ef1121775e59eded8244064328141dae972b5 binary. The receipt hashes all eight proof source/project files and every actual case receipt/parent result; no fake DLL or malformed fixture payload is published here.
