# RPF.Reactive.Benchmarks

This measures the generated observables in `RPF.Reactive`: subscribing, disposing and receiving property and event notifications. It also measures the source generator that creates them.

## Run it

```sh
dotnet run --project benchmarks/RPF.Reactive.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. Pass `--trace <notifications>` to run a warmed loop that prints the bytes it allocated.

## What to look for

A regression is more time per notification than the matching plain handler, or new allocations in the observable code.

See [measure performance](../../docs/contribute/measure-performance.md).
