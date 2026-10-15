# Reentrant binding source fixture

`Genuine/Caller.cs` is the same physical source in the genuine Microsoft WPF-reference project and the portable RPF SDK project. Keep it unchanged between before/after comparisons. It uses ordinary `Binding`, `IValueConverter` and property notifications: conversion publishes a newer source value before returning its captured older value.

Build both with nullable analysis and warnings-as-errors:

```sh
dotnet build validation/BindingTransferReentry/Genuine/BindingTransfer.ReferenceFixture.csproj -c Release -warnaserror
dotnet build validation/BindingTransferReentry/SourceSdk/BindingTransfer.SourceSdk.csproj -c Release -warnaserror
```

The portable project uses the source-tree SDK and compiler. Build its project dependencies first; the orchestrator's recorded runs freeze those products and use `-p:BuildProjectReferences=false` to avoid replacing them during validation.

The public `BindingTransferCaller.LatestSource()` entry returns 31 when the target retains the latest source value, 41. A genuine-reference binary returning 23 exposes stale publication. Execute it through RPF's compatibility host with a coherent private runtime; compilation alone is not operational proof. [Validation receipts](../../docs/validation/binding-transfer-reentry/README.md) record exact source, actor and runtime identities and process exits. Native Windows/macOS behavior remains a separate check.
