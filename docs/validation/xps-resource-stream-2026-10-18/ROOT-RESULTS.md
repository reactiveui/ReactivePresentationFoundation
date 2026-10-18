# Root XpsResourceStream results

All results below bind to the final integrated files and the retained bounded-process receipts in `Evidence/root-v3781`.

| Item | Final result |
| --- | --- |
| Product source | `src/RPF.ReachFramework/XpsResourceStream.cs`; SHA-256 `416a5b4034e916e5f0083f65101e0b308b98c3b0668998729cf0e513034ac1ec` |
| Focused tests | `validation/ReachXpsResourceStreamParityV3757/Contracts.cs`; SHA-256 `ce42259b847aba55a36192f0d6d19ccdc9414fc07c8acdaf3f452400b98b44bf` |
| Focused project | SHA-256 `3567963ddefea4872b3a5430e391be141c7b9f2d28d3813df117de4386bec6fc` |
| Strict builds | `net8.0`, `net9.0`, `net10.0`, `net11.0`: all exit 0 with 0 warnings and 0 errors |
| Focused execution | 3 discovered, 3 passed, 0 failed, 0 skipped; exit 0 |
| Coverage | 9/9 executable lines, 0/0 branches; 100% lines and branch denominator N/A; 98% gate passed |
| Reference comparison | Raw exact; exit 0; 135 leaf and 73 cardinality mutations rejected |
| Runtime comparison | Raw exact; exit 0; 135 leaf and 73 cardinality mutations rejected |
| Reference actor | WPF 10.0.13 `ReachFramework.dll`; SHA-256 `e0778034b9a4f63dd36c01c0be81bd30eed44587094a63798d0283242e46e482` |
| Runtime actor | WPF 10.0.13 `ReachFramework.dll`; SHA-256 `cf1d5720787ef5b35271db8a2b4a22cdbe7a6f7dba28ca69e293c8e1fe89d921` |
| Candidate actor, `net10.0` | SHA-256 `1f55da77b4667d2cc95e2a4939d039efc2e8daae249903cc3271096340a96e87` |
| Candidate actor, `net8.0` | SHA-256 `4301ce1537df4968972db3f8781b3fc397cd50b93e3c047aac58e0fa6eba56dc` |
| Candidate actor, `net9.0` | SHA-256 `81e3fafc935b3c0e7cb384960f10cd8370f175c28867539aff49b3eeba270f63` |
| Candidate actor, `net11.0` | SHA-256 `47ee204a831a006d8dd3e85de7b704c876c0f970e66d6b96e4c54d4621ea7125` |
| Coverage integrity | Pre/post candidate DLL and PDB hashes are identical |
| Correction review | Accepted; `REVIEW.md` SHA-256 `dbfac52d57a199cf97b197fa1f35aca7beac62f0534d8a7699d4139320bda8b5` |
| Admission | Accepted for the bounded portable carrier contract stated in the dossier |
