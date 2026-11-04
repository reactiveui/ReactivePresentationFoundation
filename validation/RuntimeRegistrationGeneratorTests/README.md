# Runtime registration generator regressions

This TUnit project runs the production generator through Roslyn's generator driver against minimal runtime contracts, then compiles the generated output. It verifies that nested open generic and array owner arguments require explicit registration without producing invalid references, closed nested arguments remain registered, plain public static `Parse` types receive conversion registrations, and ref-like parsing types produce an informational diagnostic without invalid generic registrations.

```powershell
dotnet run --project validation/RuntimeRegistrationGeneratorTests -c Release -- --report-trx --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml
```

Windows verification: six tests passed, zero skipped. Mtpunittestmcp reports generator coverage of 101/106 lines (95.28%) and 93/110 branches (84.55%). These tests verify emitted source and compilation, not packaged analyzer delivery or Native AOT execution. Linux and macOS were not run for this packet.
