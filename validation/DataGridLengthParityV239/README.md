# DataGridLength parity V239

## Actual replay status — PASS, 2026-10-17

The frozen genuine caller has been replayed against the root-verified v272 actual actor: all 10,784 original ordered observations (2,743 returns and 8,041 throws) matched exactly, with no platform-blocked rows. The dated [actual validation receipt](../../docs/validation/data-grid-length-2026-10-17/README.md) retains the comparison, identity and execution evidence. The frozen `FrozenV244` oracle and ordered IDs remain unchanged.

The independent `GenuineCaller` compiles public calls against the captured official reference assembly at `validation/ApiBaselineV134/capture/references/PresentationFramework.dll`. It has no product reference or generated substitute. Freeze its compiled DLL and SHA-256 before replaying it against an implementation. `CallerHost` resolves dependencies from the selected actor directory and records actor path, SHA-256, MVID, and frozen caller SHA-256. It does not suppress static initialization or change official assemblies.

Historical initial-availability recipe (for the preparation stage; root ran builds and execution):

```sh
dotnet build validation/DataGridLengthParityV239/GenuineCaller/GenuineCaller.csproj -p:TargetFramework=net10.0
dotnet build validation/DataGridLengthParityV239/CallerHost/CallerHost.csproj -p:TargetFramework=net10.0
dotnet validation/DataGridLengthParityV239/CallerHost/bin/Debug/net10.0/CallerHost.dll artifacts/resource-reference-exception/oracle/PresentationFramework.dll validation/DataGridLengthParityV239/GenuineCaller/bin/Debug/net10.0/DataGridLengthReferenceCaller.dll Availability
```

This initial availability probe is historical preparation evidence, not a substitute for the completed actual replay. Once the official-reference-compiled caller has been frozen, actual replay must use the immutable caller DLL from `FrozenV244`; never rebuild it for replay. Explicitly target .NET 10 because the repository default target is .NET 11. The completed run and exact retained evidence are linked above.

Use repository-standard offline restore/analyzer overrides if required. Replace the last argument with `Run` for the broad matrix. The availability method separately reports default construction, pixel construction, static Auto, converter construction, and string conversion. Each operation catches and emits the complete nested exception chain, including full assembly-qualified exception type, message, argument parameter, and stack; host-level failures receive equivalent diagnostics. Errors are observations, never expected successes. Matrix cases contain no learned output and make no parity assertions.

The full caller covers constructors (including every combination of representative numeric values in the four-argument overload), invalid units and numeric values, desired/display NaN/infinity/negative behavior, defaults and named values, implicit conversion, typed/object/operator equality and hash relationships, converter capabilities and supported/unsupported numeric types, four culture selections, string grammar and unit suffixes, conversions to all probed destination types, TypeDescriptor discovery, and InstanceDescriptor member/arguments/invocation. Current culture is restored in finally. Stack strings naturally identify the executing actor and should be retained diagnostically rather than treated as portable equality values.

Preparation only: no build, test, runtime execution, product edit, or git operation was performed by the preparer.

## Upstream provenance

Downloaded 2026-10-17 over HTTPS directly from `https://raw.githubusercontent.com/dotnet/wpf/main/`:

- `src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGridLength.cs` -> `Upstream/DataGridLength.cs`, SHA-256 `f6c3072a021f267856bad467d0d5887c67076dfdb496d15ed69e37f54a42fd51`.
- `src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGridLengthConverter.cs` -> `Upstream/DataGridLengthConverter.cs`, SHA-256 `36aa7b763725af4be6ab9b3b9db6b9e7f049183bc0b60de3c4f7dfe9bf832d4b`.
- `LICENSE.TXT` -> `Upstream/LICENSE.TXT`, SHA-256 `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b`.

The upstream files retain their original headers and MIT license. They are retained research material and are not compiled into either project. The attempted GitHub commit API lookup returned HTTP 403, so these are content-hash-pinned downloads from main, not a claimed commit-pinned snapshot.
