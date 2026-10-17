# VirtualizationCacheLength parity V253

The [2026-10-17 root actual-assembly receipt](../../docs/validation/virtualization-cache-length-2026-10-17/README.md) records exact replay of the unchanged FrozenV264 caller: 1,696 unique ordered observations, 531 returns and 1,165 expected API throws, with no differences. It also records strict 17-row metadata and whole-file coverage acceptance for the actual .NET 10 actor. The actor includes uncommitted XAML dependencies; no clean-main, all-TFM, Windows-runtime, package or complete virtualization-control acceptance is claimed. FrozenV264 and its inventory pin `f42931bea382bba74dccb15c2440bdb30b5e848e20cec9d5225dedb3ac5601c9` remain immutable. The original caller/host initial build emitted one MSB3277 warning; later clean product/harness builds do not imply a clean original caller build.

## Historical preparation instructions

This directory contains an independent public C# caller compiled against the canonical official PresentationFramework reference assembly, and a separate runtime host. No RPF implementation or project reference participates. Keep the built caller bytes unchanged for later official/product replay. Preparation has not built or executed either project and makes no successful-oracle claim.

Local Directory.Build.props and Directory.Build.targets deliberately stop parent analyzer/package/target inheritance. Upstream research files are excluded by project directory boundaries.

## Availability first

From the repository root, the authorized executor can use:

```sh
dotnet build validation/VirtualizationCacheLengthParityV253/GenuineCaller/GenuineCaller.csproj
dotnet build validation/VirtualizationCacheLengthParityV253/CallerHost/CallerHost.csproj
mkdir -p validation/VirtualizationCacheLengthParityV253/capture
dotnet validation/VirtualizationCacheLengthParityV253/CallerHost/bin/Debug/net10.0/CallerHost.dll artifacts/resource-reference-exception/oracle/PresentationFramework.dll validation/VirtualizationCacheLengthParityV253/GenuineCaller/bin/Debug/net10.0/VirtualizationCacheLengthReferenceCaller.dll Availability > validation/VirtualizationCacheLengthParityV253/capture/official-availability.raw.json
```

Inspect outer host failure and every row error before deciding whether genuine availability is established. A JSON output file, zero host exit, or captured expected-looking exception is not by itself successful availability. Host reflection/type-load failures retain full recursive exception diagnostics. No exception messages, parameter names, HResults, stacks, or nested exceptions are normalized or rewritten. A dependency/resource blocker remains a blocker.

Only after genuine availability is established, invoke the same host and same caller with `Run` and retain raw stdout/stderr, exit status, actor/caller SHA256 and MVID metadata. For product replay substitute only the actor path; do not recompile caller against RPF. Host loads actor-directory dependencies in its isolated AssemblyLoadContext. Output includes raw caller JSON as a string inside the metadata envelope.

`Run` covers single and before/after constructors across signed zero, negative finite values, extremes, NaN and infinities; default/properties; boxed/typed equality and operators; hash; converter capabilities including null and InstanceDescriptor; numeric/object conversions; invariant/fr-FR/de-DE/null cultures; delimiter, malformed, exponent and special-value parsing; formatting and current-culture behavior; descriptor member/arguments/completeness/invocation. Both string and exact IEEE bits are recorded for length values. Serialized observation is limited to return-value representation; exception trees remain original.

## Upstream research provenance

Downloaded over HTTPS on 2026-10-17 directly from dotnet/wpf main:

- https://raw.githubusercontent.com/dotnet/wpf/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/VirtualizationCacheLength.cs
- https://raw.githubusercontent.com/dotnet/wpf/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/VirtualizationCacheLengthConverter.cs
- https://raw.githubusercontent.com/dotnet/wpf/main/LICENSE.TXT

The GitHub commit API request returned HTTP 403, so this is explicitly a content-hash-pinned download, not a claimed commit-pinned snapshot. Original MIT headers and LICENSE.TXT are retained. SHA256:

```text
70eba89da1028b38bde276dca1e348f98d528389afa2cd49c83379d8b1353b03  VirtualizationCacheLength.cs
31135431d7a5b19abe1210c8358f2defbda3ee3e781832f7612af6a63ad46663  VirtualizationCacheLengthConverter.cs
ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b  LICENSE.TXT
```

Source inspection indicates constructors reject NaN and permit negative/infinite values; this is research guidance, not genuine runtime evidence. The enum is already present in RPF; adding it from retained source would duplicate product surface. Product work was on hold at preparation; the subsequent bounded actual acceptance is linked above.
