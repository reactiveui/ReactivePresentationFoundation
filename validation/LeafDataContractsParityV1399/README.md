# Focused collection data and callback contracts

This harness links the actual four root test fixtures and references a physical candidate closure through `CandidateDir`. It runs 11 cases: the prior five collection-registration, two exception-filter and three group-selector cases, plus one new `FilterEventHandlerTests` case. The added delegate declaration has no executable source coverage denominator (N/A); this case does not establish a filtering engine. It contains no product implementation replicas.

The [dated evidence](../../docs/validation/data-contracts-2026-10-17/README.md) records the verified .NET 10.0.13 run and whole-class coverage. Adding-item and `FilterEventArgs` tests use their separate validation projects. The dated evidence preserves its original ten-case aggregate run; the additional linked `FilterEventHandlerTests` fixture does not revise that historical result. Delegate declarations have no ordinary executable source denominator; their metadata and typed invocation checks remain separate.

Build in Release with `-p:CandidateDir=<physical six-module closure>`, then execute the resulting DLL using the .NET 10.0.13 host with coverage enabled. Preserve the candidate DLL/PDB identities and original product sources when measuring coverage.
