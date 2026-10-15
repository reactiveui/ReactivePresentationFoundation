# Style application identity validation

The source section began on published `7967acdec75a3cea10a4c9688d50054f2a4f1b07`. Final gates used published Geometry parent `d08565f383ed72e83a4370e92cfaa8ca6d7dc4d3` plus the frozen Binding product manifest `b99c79340e099f4068bfa34bd19906bc435362bb32c4f688a4aa7a78f1d33905` and test/source manifest `cc1030c0b9bbe9ce9f03f691c997956c88cbbe630167cd1a5af5f5420f165c6c`. All 1,138 recorded common control inputs matched before the Style edits. Only the two FE/FCE product-file hashes differ afterward: three comparer expressions. The new seven-case test file is separate.

The final publication parent is `12d19b8d27e8369628c167b81d9924916f077c59`, after Binding `69acf81650e957475dd13bda113b7f7b9f44dd3b` and the Menu lab feature. All 1,138 control inputs match the actual parent, and all candidate common/feature inputs match the passing build after the three semantic hunks. Binding/Menu README content is preserved. No further compilation or runtime gate was added for this documentation/parent update. Downstream logical ownership must compose the three expressions into its newer FE/FCE files rather than overlay these older whole files.

## Actual gates

Linux x64, .NET 10.0.12, SDK 11.0.100-rc.2.26504.105:

- Strict `net10.0` product and test builds: zero warnings/errors, one MSBuild node, shared compilation disabled and a 512 MiB compiler heap cap. Runtime-target asset copying was disabled; no foreign RID payload was introduced.
- Seven new application cases pass; the full Presentation suite passes 1,250/1,250 with zero skips. Runtime and source SHA guards pass afterward.
- The unchanged portable v2 observer runs five cases in fresh processes. On final Binding control PF SHA `e10557935c91ee779ec24784c65dac503dfb73f13c8e93c39d50160b3071f5b4`, explicit FE, implicit FE and FCE equal-but-distinct chains fail with false cycle exceptions, each invoking two user hashes and one cross-reference equality. Explicit and implicit hash-throwing styles fail in the user's override. Candidate PF SHA `f9d4b95de4ce5a97ac2c45feee597476461dc67d4aa005e9c8dac7258c25b01b` passes all five with actual base/derived values. The observer DLL is identical: `fd71e4012c44e62aa84456e923741cadc92088883fa8de4a4e5f717a075ba713`.
- Nine selected Style-family public declaration reports match the final Binding control byte for byte. This is selected metadata equality, not a whole-WPF API claim.
- The original Microsoft-reference fixture SHA `26799267352ef30db5f527b69e27313e5619afe0a1af9df52ca6827189dcd396` remains unchanged and returns marker 43 on both control and candidate. The previously compiled real SDK Page observes ordinary 42, triggered 84, restored 42 and a sealed graph on both. The current Binding facade/compatibility binaries accompany fresh coherent candidate products. No SDK source was newly compiled in this section, and no native Windows execution is claimed.

The tests cover explicit preflight, implicit selection/resource refresh/removal, Button default/theme and inherited/derived property-trigger refresh, local masking/clear, observation retirement, Run formatting composition/clear, true cycle rejection preserving the prior style, and explicit/implicit throwing-hash styles. They permit legitimate DP self-equality and assert actual public values, without inspecting private sets.

The independent [root replay](root-verification/README.md) repeats all five fd71 observer cases, genuine fixture marker 43 and the previously compiled SDK Page 42/84/42 sealed result. Seven selected tests pass twice. The first test replay lacks a separate test-runtime guard and remains explicitly historical; the second guards 123 test-runtime files before/after along with 1,138 common inputs and three feature inputs. Observer/fixture replays guard 12 and 40 files respectively. Worker full-suite, allocation and independent source/metadata review receipts remain separate.

## Bounded allocations

The existing compiled `StyleSetterEvidence` observer was reused unchanged, SHA `c800b19b22f22bc7b9bbdc4de367cb09d9ea834beb1abf95d9cef885c62ed7ae`. Two alternating fresh-process control/candidate pairs used a 256 MiB runtime heap cap and before/after closure guards. The ordinary successful styles are valid in both versions; broken derived-style failures are not benchmark inputs.

| Operation | Operations per process | Control bytes/operation | Candidate bytes/operation |
| --- | ---: | ---: | ---: |
| Style construction | 1,000 | 64 | 64 |
| Setter construction | 1,000 | 72 | 72 |
| Style plus one setter | 1,000 | 264 | 264 |
| New Border and first application | 1,000 | 4,416.408 | 4,416.408 |
| Explicit first seal | 1,000 | 328 | 328 |
| Repeated seal | 100,000 | 0 | 0 |
| Warm effective width read | 100,000 | 0 | 0 |

Both pairs match all allocation numerators exactly, and retained styles release otherwise unreachable elements. These are warmed current-thread managed-allocation observations including owned infrastructure, not object sizes. The original observer rounds its displayed bytes/operation to integers; the comparison derives 4,416.408 from 4,416,408 allocated bytes divided by 1,000. Warm reads include the ordinary unchanged-generation resource check; forced resource-refresh allocation, CPU timing, native allocation and broad speed were not measured.

## Evidence and retained failures

Raw build logs, TRX files, actual JSON, source/closure guards and the control/candidate input delta are preserved with this record. Receipt suffixes outside the publication helper's text allowlist have a final `.txt`; [publication-path-map.json](publication-path-map.json) maps original names and unchanged receipt hashes. Three large full-run reports are losslessly archived as gzip/base64 text with [archives.json](archives.json); the existing C# restore helper reproduced all original SHA256/byte counts. Raw runtime DLLs/PDBs are excluded; [root-replay-original-files.json](root-replay-original-files.json) records retained and excluded root artifacts. The initial standalone source guard ran from the wrong directory before any build and was corrected. The first product invocation inherited the repository's multi-target default and was stopped during `net8.0`; it is not a gate. The first test build rejected two repeated `new object()` types; only target-typed `new()` syntax was changed before the strict passing rebuild. Earlier v1 sequential observer rows remain historical: its last implicit case observed another earlier failed element during resource refresh. V2 isolates every case in a fresh process and supplies the definitive before/after result.

`observer-inputs` preserves the actual v2 C# source/project. It is a portable RPF behavioral observer, not a genuine Microsoft-reference fixture. To rebuild that standalone observer with a chosen already-built runtime, pass `-p:RpfRuntimeRoot=/absolute/runtime` and disable repository Directory.Build imports; the project default records the original frozen baseline path. The recorded gates reuse the exact compiled observer and do not depend on rebuilding it.

Only public Microsoft metadata/documentation and independently authored code were used. Source/API scope, native-WPF callback timing, complete precedence/Style parity, existing nested Binding-description mutability and the other documented Style gaps remain unchanged.
