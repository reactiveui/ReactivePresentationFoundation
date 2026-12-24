# NameScopes

These programs check and measure `NameScope`, which maps names to elements. They run code compiled against Microsoft's WPF reference assemblies on the RPF runtime.

## Run it

Build the helper library and a runner. The runners target `net10.0`.

```sh
dotnet build benchmarks/NameScopes/Genuine/NameScopes.ReferenceFixture.csproj -c Release
dotnet run --project benchmarks/NameScopes/Observer -c Release -- /absolute/runtime-directory /absolute/NameScopes.ReferenceFixture.dll CreateScope
```

The `Observer` cases are `Dictionary`, `Attached`, `CreateElement` and `CreateScope`. The `Operations` runner takes the same two paths and measures reads, registration and removal. Run each case in its own process.

## What to look for

A regression is more bytes or ticks per construction, read or registration. A wrong result or an exception is a bug.

See [measure performance](../../docs/contribute/measure-performance.md).
