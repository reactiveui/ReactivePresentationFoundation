# Runtime registration generator regressions

This TUnit project runs the production generator through Roslyn's generator driver against minimal runtime contracts, then compiles the generated output. It verifies that nested open generic and array owner arguments require explicit registration without producing invalid references, closed nested arguments remain registered, plain public static `Parse` types receive conversion registrations, and ref-like parsing types produce an informational diagnostic without invalid generic registrations. Static dependency-property, property-key and routed-event identifier fields register their owners without being mistaken for application conversion targets; instance members of those types remain eligible for conversion registration.

```powershell
dotnet run --project validation/RuntimeRegistrationGeneratorTests -c Release -- --report-trx --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml
```

These tests verify emitted source and compilation, not packaged analyzer delivery or Native AOT execution. An instance member whose type is `DependencyProperty` can still require broader preservation work for Native AOT conversion; skipping the static identifier fields does not resolve that case.
