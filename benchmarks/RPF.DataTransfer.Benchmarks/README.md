# RPF.DataTransfer.Benchmarks

Measures the serialization of data objects for the clipboard and drag and drop:

- `SetTypedData` and `SetJsonData` put an array of integers, or a JSON record that holds it, in a `DataObject` and render it
  as another process receives it (`DataObjectSerialization.TryEncode`).
- `GetTypedData` and `GetJsonData` read the bytes that another process rendered with `TryGetData<T>`.

`Items` sets the number of integers (16 and 1024).

```sh
dotnet run -c Release -f net11.0 --project benchmarks/RPF.DataTransfer.Benchmarks -- --filter '*DataObjectSerialization*' --inProcess
```

`--trace <set-typed|get-typed|set-json|get-json> <operations>` runs one workload in a loop for an EventPipe trace.

Verified on Linux. Not verified on Windows or macOS.
