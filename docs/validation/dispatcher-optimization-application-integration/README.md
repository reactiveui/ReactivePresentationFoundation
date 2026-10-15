# Dispatcher optimization after Application integration

This separate supplement validates the final003 managed product closure after
Application lifetime cleanup at parent
`849136e1f68f0d449ba5ef2bf0a0d914881d6fa2`. The earlier
[c2/B002 independent bundle](../dispatcher-optimization-root-independent/README.md)
remains unchanged; its complete payload manifest was checked again and its
README/manifest boundary hashes are recorded here.

The current PresentationFramework DLL is
`f3aebe8773cb8be6430698d507e612a1ae844864a6d71776300f180bedad8b7a`.
WindowsBase implementation
`9279d7fca2cb6013604deb4bfc7d3bd0d5cd76ebd9887f142c2954c613473e63`
and facade
`44cb4809867e6558f623040a9b4a304b1ecd08ac025c6f966f76dde6e1d025eb`
are byte-identical to B002. The fresh runtime is a separate copy, overlaid with
all 18 final003 DLL/PDB/XML products and guarded before/after execution.

| Unchanged actor | Final003 result |
| --- | --- |
| Genuine WPF-reference generic caller `0947b20e…` | 31, exit 0 |
| Genuine nullable caller `92b57715…` | 31, exit 0 |
| Retained actual RPF SDK caller `e47b6ee1…` | 31, exit 0 |
| Independent private genuine observer | 31, exit 0 |
| Original CTS lifetime observer `48b956c5…` | both observed sources False, exit 0 |

The SDK binary is retained from the strict successful API A SDK build, with its
unchanged physical source and producer hashes guarded; it was not recompiled
for this supplement. The same frozen genuine caller bytes are used throughout.
Nullable and SDK hosts record actual private WindowsBase owner paths/hashes.
The supplemental genuine observer records the private facade, implementation
and fixture owners, verifies canonical enum literals/protected dispatch slots,
and checks all 18 products around execution.

The original CTS executable runs in the guarded application context and retains
the completed generic operation and dispatcher while collecting unused sources.
Its output is [raw text](results/registration.txt), with a separate numeric exit,
not JSON. Other caller receipts retain their original JSON formats. These checks
exercise dispatcher compatibility and retention after composition; the caller
code does not directly exercise Application shutdown/lifetime behavior. Actual
Application regressions and full-suite outcomes belong to the orchestrator's
[current root records](../dispatcher-optimization-root/README.md).

[Summary](summary.json) and [guards](guards/) record the full 18 products, 522
producer inputs, all 33 managed runtime files, three caller files and 18 frozen
actor/SDK/source inputs. All hashes pass before/after execution. Independent
copies have distinct inodes, and the two coauthor Build/SDK-test files outside
the producer set are separately checked.

The implementation is unchanged, so its validated allocation savings and public
metadata comparisons remain the exact B002 implementation evidence. No benchmark
or metadata reader was rerun or relabeled here. No product build, native test,
Windows/macOS comparison, new browser/Rust work or additional API completion
claim is made by this supplement. No binary runtime is redistributed.

The script documents the actual local frozen-input invocation. `files.sha256`
covers every payload relative to this directory, excluding the manifest itself.
