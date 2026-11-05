# Registered-package stream disposal oracle

This TUnit executable targets genuine Windows Desktop WPF 10.0.13 with roll-forward disabled. Its custom read-only package returns an instrumented readable stream. The stream counts `Dispose` calls and optionally throws an `IOException` from `Dispose`; the sentinel is disabled after assertions so package cleanup can close the part normally. Each invocation must be a fresh process because converter registration is process-wide.

```powershell
dotnet build validation/PackageStreamDisposalOracle/Oracle.csproj
foreach ($scenario in @('unsupported-cold', 'unsupported-warm', 'baml-warm', 'xaml-warm')) {
    foreach ($throwing in @('0', '1')) {
        $env:RPF_PROBE_SCENARIO = $scenario
        $env:RPF_PROBE_THROW_DISPOSE = $throwing
        dotnet validation/PackageStreamDisposalOracle/bin/Debug/net10.0-windows/Oracle.dll --minimum-expected-tests 1
        if ($LASTEXITCODE -ne 0) { throw "Oracle failed: $scenario, throw=$throwing" }
    }
}
```

In all eight Windows runs, assigning `Source` opens the part once with `FileMode.Open` and `FileAccess.Read`, and has not disposed the stream at the point of failure. The throwing and nonthrowing streams produce the same exception and state. The source URI is retained, local entries are cleared, and the original merged dictionary remains.

| Scenario | Failure |
| --- | --- |
| Unsupported MIME, cold or initialized | `InvalidOperationException`: `ResourceDictionary LoadFrom operation failed with URI '...'.`; no inner exception |
| BAML MIME, initialized | `InvalidOperationException`: `Navigation to BAML outside of the application is not supported.`; no inner exception |
| Malformed XAML MIME, initialized | `XamlParseException`, with an `XmlException` inner exception. Both messages are `Unexpected end of file has occurred. The following elements are not closed: Broken, ResourceDictionary. Line 1, position 95.` |

The BAML input is malformed XAML bytes, so this probes the external BAML guard rather than BAML decoding. It does not establish successful-load stream ownership or behavior on non-Windows platforms.
