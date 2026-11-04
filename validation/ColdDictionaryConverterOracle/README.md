# Fresh-process ResourceDictionary converter oracle

The TUnit executable targets genuine Windows Desktop 10.0.13 with roll-forward disabled. Each invocation below is a separate process. The test checks that WPF's internal converter table is empty before each case, checks again after dictionary construction, and optionally runs the `Application` type initializer. This guards against the runner accidentally warming WPF. It then asserts `ResourceDictionary.Source`, the exact exception, and local and merged resource state.

Run on Windows from the repository root:

```powershell
dotnet build validation/ColdDictionaryConverterOracle/Oracle.csproj
foreach ($format in @('xaml', 'baml')) {
    foreach ($initialized in @('0', '1')) {
        $env:RPF_PROBE_FORMAT = $format
        $env:RPF_PROBE_INITIALIZED = $initialized
        $env:RPF_PROBE_DIRECTORY = Join-Path $env:TEMP "rpf-converter-$([guid]::NewGuid())"
        New-Item -ItemType Directory -Path $env:RPF_PROBE_DIRECTORY | Out-Null
        dotnet validation/ColdDictionaryConverterOracle/bin/Debug/net10.0-windows/Oracle.dll `
            --treenode-filter '/*/*/ConverterTests/*' --minimum-expected-tests 1
        if ($LASTEXITCODE -ne 0) { throw "Oracle failed: $format initialized=$initialized" }
    }
}
```

Each directory contains only a test-generated source file. Failed WPF loads can retain file handles until process exit, so removal must occur after each test process has terminated. The `.baml` input contains XAML text; the observed exception precedes BAML decoding and does not demonstrate decoding valid BAML.

Cold loose XAML and BAML throw the generic `InvalidOperationException`, set `Source`, clear local entries and preserve existing merged dictionaries. Initialized loose XAML succeeds and replaces both local and merged entries; initialized loose BAML throws the outside-application navigation `InvalidOperationException` and retains the failure state. Constructing resource dictionaries leaves the converter table unchanged. This oracle does not establish other platforms.

## Registered-package MIME cases

Each case starts a fresh process; the tree filter prevents the loose-file probe from warming the converter table.

```powershell
foreach ($mime in @('application/baml+xml', 'text/html', 'application/x-ms-xbap', 'application/octet-stream')) {
    foreach ($initialized in @('0', '1')) {
        $env:RPF_PROBE_MIME = $mime
        $env:RPF_PROBE_INITIALIZED = $initialized
        dotnet validation/ColdDictionaryConverterOracle/bin/Debug/net10.0-windows/Oracle.dll `
            --treenode-filter '/*/*/PackageMimeTests/*' --minimum-expected-tests 1
        if ($LASTEXITCODE -ne 0) { throw "Oracle failed: $mime initialized=$initialized" }
    }
}
```

The part has an opaque `.data` extension and XAML text as its payload. Cold converters yield the generic `ResourceDictionary LoadFrom` failure for all four MIME types. Once `Application` initializes its converters, BAML reports that navigation outside the application is unsupported; HTML and XBAP report that the package resource cannot be navigated using a WebBrowser; unsupported MIME still gives the generic failure. Every case sets `Source`, clears local entries, and retains the original merged dictionary. All exceptions are `InvalidOperationException` with no inner exception. This does not test BAML decoding or establish the lifetime of the stream opened by WPF.
