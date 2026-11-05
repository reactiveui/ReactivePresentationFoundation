# Registered-package stream failure oracle

This TUnit executable targets genuine Windows Desktop 10.0.13 with roll-forward disabled. Its custom read-only package exposes an `application/octet-stream` part and throws a specific `IOException` instance when WPF opens that part's stream. Each invocation must be a fresh process because WPF's converter registration is process-wide.

```powershell
dotnet build validation/PackageStreamFailureOracle/Oracle.csproj
foreach ($initialized in @('0', '1')) {
    $env:RPF_PROBE_INITIALIZED = $initialized
    dotnet validation/PackageStreamFailureOracle/bin/Debug/net10.0-windows/Oracle.dll --minimum-expected-tests 1
    if ($LASTEXITCODE -ne 0) { throw "Oracle failed: initialized=$initialized" }
}
```

The cold case verifies the converter table is empty; the initialized case explicitly runs the `Application` type initializer and verifies the converter table has nine entries. Both cases open the part once with `FileMode.Open` and `FileAccess.Read` and propagate the exact original `IOException` instance with no inner exception. At failure, `Source` has been set, local entries have been cleared, and the original merged dictionary remains. Thus this stream-opening failure precedes the unsupported-MIME generic `ResourceDictionary LoadFrom` error observed by the successful-stream cases in `validation/ColdDictionaryConverterOracle`. The oracle does not characterize failures after opening a stream, other MIME types, a constructed `Application` instance, or non-Windows platforms.
