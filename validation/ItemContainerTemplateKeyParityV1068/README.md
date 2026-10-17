# ItemContainerTemplateKey parity V1068

This harness compiles the consumer against genuine Windows Desktop 10.0.13 reference assemblies and executes those compiled calls against the actual repository PresentationFramework plus its dependencies. It does not compile a source-subset candidate. The canonical v10.0.0 source and URL/SHA256 are retained in `canonical/`.

From the repository root, with the actual Release net10.0 product already built:

```sh
dotnet build validation/ItemContainerTemplateKeyParityV1068/Genuine/Genuine.csproj -c Release
dotnet build validation/ItemContainerTemplateKeyParityV1068/CallerHost/CallerHost.csproj -c Release -p:ActualCandidateDir=/absolute/product/output
dotnet validation/ItemContainerTemplateKeyParityV1068/CallerHost/bin/Release/net10.0/CallerHost.dll
dotnet build validation/ItemContainerTemplateKeyParityV1068/FocusedTests/FocusedTests.csproj -c Release -p:ActualCandidateDir=/absolute/product/output
dotnet validation/ItemContainerTemplateKeyParityV1068/FocusedTests/bin/Release/net10.0/FocusedTests.dll --coverage --coverage-output-format cobertura
dotnet build validation/ItemContainerTemplateKeyParityV1068/Metadata/Metadata.csproj -c Release
dotnet validation/ItemContainerTemplateKeyParityV1068/Metadata/bin/Release/net10.0/Metadata.dll extract /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationFramework.dll System.Windows.Controls.ItemContainerTemplateKey > /tmp/item-key-reference.json
dotnet validation/ItemContainerTemplateKeyParityV1068/Metadata/bin/Release/net10.0/Metadata.dll extract /absolute/product/output/PresentationFramework.dll System.Windows.Controls.ItemContainerTemplateKey > /tmp/item-key-product.json
dotnet validation/ItemContainerTemplateKeyParityV1068/Metadata/bin/Release/net10.0/Metadata.dll compare /tmp/item-key-reference.json /tmp/item-key-product.json
```

`Metadata/FullMetadata.cs` is an unchanged copy of V945's generic public/protected metadata utility. Require both `rawEqual` and `semanticEqual`; `rawEqual` compares the complete raw contract before normalization. No type-specific metadata omissions are used.

The consumer verifies both constructors, inherited initialization and validation (including recovery), category/hash/equality behavior against a derived TableTemplate key and distinct DataTemplateKey, markup reception, ResourceDictionary reception, and actual assembly identity. It prints the loaded assembly path and MVID. Both new constructors execute; expected new-type line coverage is 100%, with no conditional branches in the new type. Coverage and runtime results must be measured by the verifier; none are claimed as executed here. Broader TemplateKey branches belong to the existing base implementation.
