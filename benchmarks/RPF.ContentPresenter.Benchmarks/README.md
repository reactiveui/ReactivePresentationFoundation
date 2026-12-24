# RPF.ContentPresenter.Benchmarks

This measures a `ContentControl` whose template holds a `ContentPresenter`, with text, element and data content. The cases lay out again, swap the content and apply the template for the first time.

## Run it

```sh
dotnet run --project benchmarks/RPF.ContentPresenter.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. For a profiler loop, pass `--trace <Text|Element|Data>`. Add `swap` to run only the content swaps.

## What to look for

A regression is more time or allocated bytes per relayout or content swap.

See [measure performance](../../docs/contribute/measure-performance.md).
