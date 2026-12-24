# RPF.Designer.Benchmarks

This measures one designer preview request from start to end through `DesignerSession.Handle`: project discovery, XAML compilation and rendering. The pages have one or sixteen elements.

## Run it

```sh
dotnet run --project benchmarks/RPF.Designer.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`.

## What to look for

A regression is more time per preview request, because an editor waits for it.

See [measure performance](../../docs/contribute/measure-performance.md).
