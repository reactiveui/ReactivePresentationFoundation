# Measure performance

RPF must run fast and create little garbage. Garbage is memory that the program allocates and then stops using. The runtime must find and free it, and that work can make a frame late.

Measure every change to code that runs. Do not guess.

## Run a benchmark

A benchmark is a small program that runs one piece of code many times and reports how long it takes. RPF uses BenchmarkDotNet. Each benchmark project is a folder under `benchmarks/`.

Run a benchmark in Release. A filter chooses which benchmarks run:

```sh
dotnet run --project benchmarks/RPF.HotPaths.Benchmarks -c Release -f net11.0 -- --filter "*Freeze*"
```

Run the same benchmark on `net10.0` and on `net11.0`.

## Compare before and after

1. Run the benchmark on the code before your change. This result is the baseline.
2. Run the same benchmark on your change, on the same machine, in the same session.
3. Compare the two results with their error ranges.

If the two error ranges overlap, the result does not show a difference. Report it as inconclusive.

## Add a benchmark for a new feature

Add a benchmark for each feature you add, or extend an existing one. Call the real entry point that an application calls. Use input sizes that an application would use.

## Find where time goes

A profiler records which methods use the processor. Use it to find the slow method. Then turn the profiler off and run the benchmark again to decide whether a change helped. A profiler slows the program, so its timings are not a fair measure.

Use `dotnet-trace` with the `CpuSampling` profile, or JetBrains dotTrace.

## Find where memory is allocated

Use `dotnet-trace` with the `GcVerbose` profile to record which types the code allocates and where. Compare a trace from before your change with one from after.

Drawing a frame that has not changed must allocate nothing. Check this with a TUnit test that warms the code up first and then counts allocated bytes.

Use JetBrains dotMemory when you need to know which object keeps another object alive.

## Write code that allocates less

- Return early. Do not repeat work when nothing changed.
- Use arrays when you know the count. Give lists and dictionaries a starting size.
- Use `for` loops with an index over arrays, spans and lists.
- Do not use LINQ or regular expressions in RPF's own code.
- Read and write text through spans. Do not make a string you then throw away.
- Borrow large temporary buffers from `ArrayPool<T>` and return them in a `finally` block.
- Use `static` lambdas that capture nothing.

## Keep your files out of the repository

Keep traces, snapshots and one-off tools in a folder outside the repository. Do not commit them.

## See also

- [Run the tests](run-the-tests.md)
