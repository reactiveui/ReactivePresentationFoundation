# ColorConverter compiler negatives v2262

Source-only consumers for the negative source-binding cases documented in v2243. No builds, tests, managed execution, or diagnostic capture were performed while preparing this directory. The codes below are expectations, not observed compiler results.

| Project | Expression location | Expected category | Reason |
| --- | --- | --- | --- |
| `CanConvertFromContext/CanConvertFromContext.csproj` | `CanConvertFromContext/Consumer.cs:7` | CS1739, invalid named argument | Concrete `ColorConverter.CanConvertFrom` uses the canonical `td` / `t` parameter names; the expression uses `context` / `sourceType`. |
| `ConvertFromContext/ConvertFromContext.csproj` | `ConvertFromContext/Consumer.cs:7` | CS1739, invalid named argument | Concrete `ColorConverter.ConvertFrom` uses canonical `td` / `ci` names; the expression uses `context` / `culture`. |
| `InstanceConvertFromString/InstanceConvertFromString.csproj` | `InstanceConvertFromString/Consumer.cs:6` | CS0176, static member accessed through an instance | The matching `ColorConverter.ConvertFromString(string)` helper is static; the expression accesses it through `converter`. |

Each library project has one consumer expression and takes an already typed concrete converter parameter. They do not instantiate candidate converters, include candidate source, add project references, or provide a default candidate compilation fallback. Build each project separately to keep negative categories isolated.

`OfficialReferences.props`, `Directory.Build.props`, `Directory.Build.targets`, and `global.json` are copied byte for byte from `/tmp/color-converter-caller-v2253/`. Every project imports `../OfficialReferences.props`, relative to its own project directory. The inherited policy explicitly references all four genuine WindowsDesktop assemblies, removes the conflicting .NETCore WindowsBase reference, requires exactly four resolved official assemblies at the specified paths, and checks the pinned Microsoft.WindowsDesktop.App.Ref 10.0.13 assembly hashes before compilation. Pass an absolute canonical `OfficialReferenceDirectory` pointing to that pinned pack's `ref/net10.0` directory. There is no substitute reference policy when it is absent or mismatched.

Example commands for the root agent's later execution (not executed during preparation):

```sh
dotnet build CanConvertFromContext/CanConvertFromContext.csproj -p:OfficialReferenceDirectory=/absolute/path/to/Microsoft.WindowsDesktop.App.Ref/10.0.13/ref/net10.0
dotnet build ConvertFromContext/ConvertFromContext.csproj -p:OfficialReferenceDirectory=/absolute/path/to/Microsoft.WindowsDesktop.App.Ref/10.0.13/ref/net10.0
dotnet build InstanceConvertFromString/InstanceConvertFromString.csproj -p:OfficialReferenceDirectory=/absolute/path/to/Microsoft.WindowsDesktop.App.Ref/10.0.13/ref/net10.0
```

A later check must distinguish the expected compiler error at the listed consumer line from restore, SDK, reference-policy, or unrelated compile failures. A nonzero build exit alone does not establish the negative case.

`SHA256SUMS.txt` covers all prepared source, project, policy, and documentation files, excluding the manifest itself. It can be checked using `sha256sum -c SHA256SUMS.txt` from this directory.

## Observed root diagnostics

The preceding source-preparation wording is historical. Root built these actual projects separately in `/tmp/converter-compiler-negatives-v2265` against genuine pinned references. `/tmp/color-converter-v2265-negative-CanConvertFromContext.log` records CS1739 at Consumer.cs(7,34), missing named parameter `context`; `/tmp/color-converter-v2265-negative-ConvertFromContext.log` records CS1739 at (7,31), missing named parameter `context`; `/tmp/color-converter-v2265-negative-InstanceConvertFromString.log` records CS0176 at (6,9), static member accessed through an instance. These are observed expected compiler rejections, not inferred from nonzero exits. No outputs or logs are copied here and the relocated public layout has not been built. The enclosing SOURCE-SHA256SUMS supplies the current public inventory; no SHA256SUMS.txt is included in this subdirectory.
