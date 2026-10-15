# Isolated preimplementation Style application baseline

This v2 observer changes only optional case selection and retains the v1 case bodies. The original v1 source, DLL and sequential results remain untouched. Each of the five v2 cases ran in its own fresh process, avoiding resource-refresh interactions between cases.

The tiny standalone build passed with zero warnings/errors in 3.87 seconds, a 256 MiB compiler heap cap, one MSBuild node and shared compilation disabled. Observer DLL SHA256: `fd71e4012c44e62aa84456e923741cadc92088883fa8de4a4e5f717a075ba713`. The source guard ledger SHA256 is `66793eb4208da2e361d6e7c6dcb600f1897c046c31c560e676c3a2634d8b00fe`.

All processes used the same frozen published-7967 runtime. The loaded PresentationFramework SHA256 was `30cfb25fe9a1ed29b2f2dbe838af4ff41f4d9058c560e4e41c66fc4ac8afb27a`. Before and after every process, all original runtime files, copied observer closure files and observer sources passed their SHA256 guards.

Actual results in `isolated-results.json`:

| Case | Baseline result |
| --- | --- |
| Explicit FE equal-but-distinct chain | `InvalidOperationException: Style inheritance contains a cycle.`; two user hash calls, one cross-reference equality call |
| Implicit FE equal-but-distinct chain | Same false cycle and counts |
| FCE Run equal-but-distinct chain | Same false cycle and counts |
| Explicit throwing-hash Style | `InvalidOperationException: User hashing is not style graph identity.` |
| Implicit throwing-hash Style | Same intended user hash exception |

The throwing-hash rows do not instrument hash-call counts; their zero counters are placeholders from the equal-style instrumentation, not evidence that hashing was absent. Their exception messages originate in the user hash override. V1's final implicit row had instead observed an earlier failed element's cycle during resource refresh; v2 establishes the isolated failure class without discarding that history.

This is a portable RPF behavioral observer, not a genuine Microsoft-reference WPF fixture or native WPF execution. It makes no timing or allocation claim. Reuse this exact v2 DLL against the candidate. The independent three-comparer product draft and seven planned regression cases remain source-only; no product compiler ran for this baseline.
