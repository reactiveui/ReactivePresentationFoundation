# Writer and services strong metadata gate v197

Acceptance remains **HOLD**: helper preparation passes; the four actual product types, actual metadata acceptance, behavior and coverage remain pending.

This isolated C# helper owns exactly `XamlObjectWriter` (25 declared member rows), `XamlObjectWriterSettings` (44), `IXamlObjectWriterFactory` (2), and `XamlServices` (14): four types and 85 rows. It clones the XML writer metadata engine's serialization, normalization/diff, and PE signature/interface mapping sections. Preparation checks those three sections byte for byte. It reads public/protected declarations, raw signatures, custom attributes/modifiers, flags, typed defaults, accessor associations and interface mappings; it reads no IL/method bodies and executes no Microsoft desktop code.

Canonical input is Microsoft WindowsDesktop reference **10.0.13** `System.Xaml.dll`, SHA256 `84ed34ca62f1121c29d608f5907648a06150f24037b054db562f6b9ec013990f`. The immutable scope and retained scope copy are pinned to `9982dc8480bae4a8bdc9f141efe33c5e3e20025bf0053219687713baae802b31`. Expected JSON is pinned to `22e8874d2a7fe390c36f06461df6c06cd89f921dd13e3c9930dcebe973b59aae`; both comparator modes reject a changed expectation.

`AccessLevel` remains physically owned by the real `System.Windows.Extensions, Version=10.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51`, including its raw public signature. This scope does not define or accept a replacement AccessLevel type. Neither comparison mode has owner exemptions, including foreign-name source assemblies. Canonical differences must remain visible.

Run from `/workspace/ReactivePresentationFoundation`:

```bash
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/XamlWriterServicesStrongMetadataV197/Metadata.csproj --configuration Release --nologo -m:1 -p:UseSharedCompilation=false
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/XamlWriterServicesStrongMetadataV197/bin/Release/net10.0/Metadata.dll --verify-preparation /absolute/new-preparation-directory
```

Preparation requires a nonexistent destination. It extracts canonical twice, requires byte identity and the pinned hash, compares canonical with itself in both modes, runs the inherited eight negative controls and seven additional controls, then independently invokes every control in both modes. Additional controls cover writer protected-hook flags, factory return type, Services parameter flags/names, Settings accessor association, and AccessLevel reflection/raw physical owner. It also checks foreign owner rejection in both modes, five unsupported argument forms and unpinned expectation rejection. `engine-preservation.json` and `reproduction-receipt.json` retain the results.

The retained passing run is `records/preparation-v197-final-2/reproduction-receipt.json`: canonical extraction repeated with byte/hash identity, all 15 controls rejected in both modes, and all three engine sections were byte-identical. The isolated helper build completed with zero warnings/errors; `records/helper-build-final.log` retains the result. These controls validate the helper and comparator, not actual product behavior.

Root-owned actual extraction and acceptance commands (supply a real built product artifact with its colocated dependencies):

```bash
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/XamlWriterServicesStrongMetadataV197/bin/Release/net10.0/Metadata.dll /absolute/actual/System.Xaml.dll > /absolute/actual-writer-services.json
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/XamlWriterServicesStrongMetadataV197/bin/Release/net10.0/Metadata.dll --compare validation/XamlWriterServicesStrongMetadataV197/records/canonical.json /absolute/actual-writer-services.json > /absolute/actual-writer-services-comparison.json
```

For a separately compiled real-source artifact, use the same extraction command and `--compare-source`; it applies the same strict owner rules. Extraction may use colocated dependencies followed by 10.0.13 reference Core/Desktop dependencies; raw AssemblyRefs remain independently recorded.

This folder retains metadata verification preparation. No product source/build/tests or frozen behavior callers/corpora were changed by this preparation. Root owns actual verification and fresh acceptance documentation after actual results. **HOLD** remains until actual metadata, behavior and coverage evidence support acceptance; these helper records establish no product parity.
