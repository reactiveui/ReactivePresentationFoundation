# Supplementary public XML markup oracle V263

Independent caller, compiled against the official System.Xaml reference assembly. No product internals or fixture-sensitive product branches. The original 265-row oracle is untouched.

Preparation only: this directory has not been built or executed. Root coordinator owns genuine capture, freezing, and unchanged-caller actual replay.

Suggested capture recipe (from repository root):

```sh
dotnet build validation/XamlXmlMarkupParityV263/GenuineCaller/GenuineCaller.csproj -c Release
dotnet build validation/XamlXmlMarkupParityV263/CallerHost/CallerHost.csproj -c Release
dotnet validation/XamlXmlMarkupParityV263/CallerHost/bin/Release/net10.0/CallerHost.dll artifacts/resource-reference-exception/oracle/System.Xaml.dll validation/XamlXmlMarkupParityV263/GenuineCaller/bin/Release/net10.0/XamlXmlMarkupReferenceCallerV263.dll artifacts/resource-reference-exception/oracle
```

Host arguments: actor assembly, unchanged caller assembly, exact official dependency directory. Output records actor/caller identity, SHA256, MVID, and every assembly loaded in the isolated context. `result` is the JSON string returned by public `XamlXmlMarkupReferenceCalls.Run`.

Rows contain exact emitted XML, first error (recursive Type/Message/HResult/ParamName/Inner/Stack), and stable IDs. Failed writers are not retried, disposed, or repaired. No output filtering is applied. Compare errors with an explicitly documented stack-path policy if necessary; retain complete original rows.
