# Focused collection data and callback contracts

This harness links the actual three root test sources and references a physical candidate closure through `CandidateDir`. It runs five collection-registration cases, two exception-filter cases and three group-selector cases. It contains no product implementation replicas.

The [dated evidence](../../docs/validation/data-contracts-2026-10-17/README.md) records the verified .NET 10.0.13 run and whole-class coverage. Adding-item and filter tests use their separate validation projects. Delegate declarations have no ordinary executable source denominator; their metadata and typed invocation checks remain separate.

Build in Release with `-p:CandidateDir=<physical six-module closure>`, then execute the resulting DLL using the .NET 10.0.13 host with coverage enabled. Preserve the candidate DLL/PDB identities and original product sources when measuring coverage.
