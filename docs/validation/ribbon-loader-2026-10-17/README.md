# Ribbon loader validation evidence — 2026-10-17

This archive records the final v333 actual-public-loader run. Its result is one unfiltered TUnit test passed out of one, with 38 public loader observations. The changed `CompatibilityLoadContext.IsPortableRuntime` expression (source lines 55–57) reports 3/3 executable lines and 14/14 branches, passing the 98% threshold at 100% for both measures.

The run used Debian GNU/Linux 13 and .NET 10.0.12. It demonstrates portable actual-product loader behavior only. It does not establish genuine Windows execution, a genuine Windows Ribbon runtime oracle, or the complete 8,682-case Ribbon public API golden set.

## Files

`evidence/runtime/` contains the captured stdout, unfiltered TUnit JSON, the 38 case observations and audit, collection manifest, restoration receipt, changed-expression coverage receipt, PE/PDB/source sequence-point pin, selected changed-span manifest, and compressed raw Cobertura XML. The coverage receipt is tied to source SHA-256 `FA70A70BB59D8F2AA892154233E0554F1D6C181E8836C24E35919C6BC096D2C4` and reports 3/3 lines and 14/14 branches.

`evidence/build-logs/` contains the product, framework, caller, launcher, and pack producer logs; the final v333 focused build, pack, collection, and gate logs; and the historical v330 focused build, repaired build, pack, and collection logs. The first v330 compilation failed with TUnit0018 test-field assignments. The repaired source then compiled. A v330 launcher run rejected a stale harness source before test execution. The final passing result is v333.

The actual actor is identified by PE SHA-256 `4C175C2D793147EECA4BE1BD0DDCFDE5DE76A7D668FFE913266EFE220D063DB7`, MVID `629e969f-9e5b-493e-8b86-d1f14777c533`, and PDB SHA-256 `A485E7AD73F2D1E32ADFC587420EF570043B6FF8F0F6597348262FF16574945C`. The source method's selected PDB sequence point spans lines 55–57.

One unfiltered TUnit test invokes public `WpfCompatibilityHost.Run` for the loader cases. The observations exercise the new Ribbon owner and canonical identity, local application-context selection and Default isolation, the existing names and extensions, framework fallback, unknown names, missing-known-owner failures, and same-length near misses. They are evidence for the scoped predicate behavior only.

The root validation entry point is [`validation/RibbonLoaderActualV320/README.md`](../../../validation/RibbonLoaderActualV320/README.md). SHA-256 checksums for each file in this archive, including this README, are listed in `SHA256SUMS` relative to this directory.
