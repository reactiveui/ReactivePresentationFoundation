# RPF.AutomationIdentifier.Benchmarks

This measures looking up UI Automation identifiers by number. UI Automation is how screen readers and test tools see an application. It exercises the identifier registry in `RPF.UIAutomationTypes`.

## Run it

```sh
dotnet run --project benchmarks/RPF.AutomationIdentifier.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. Pass `--trace` instead of the filter to run a long loop for a profiler.

## What to look for

A regression is more time per lookup, or any allocated bytes in a repeated lookup.

See [measure performance](../../docs/contribute/measure-performance.md).
