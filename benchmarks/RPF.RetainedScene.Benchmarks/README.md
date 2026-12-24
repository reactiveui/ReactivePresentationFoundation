# RPF.RetainedScene.Benchmarks

This measures shared graphics objects that are kept between frames: frozen brushes, 3D meshes and materials, cloning and freezing, and an animation that changes a brush.

## Run it

This is a plain console program that targets `net10.0`. It takes no arguments, checks each result and prints CSV.

```sh
dotnet run --project benchmarks/RPF.RetainedScene.Benchmarks -c Release -f net10.0
```

## What to look for

A regression is more bytes per operation. Reading a frozen brush or cached bounds should allocate nothing.

See [measure performance](../../docs/contribute/measure-performance.md).
