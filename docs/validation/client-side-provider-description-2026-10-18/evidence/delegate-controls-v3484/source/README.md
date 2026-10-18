# Delegate body-proof negative controls (source proposal)

Source only. No build, producer run, verifier run, or actual acceptance/rejection evidence has been performed for this proposal. Root owns bounded compilation and execution.

`DelegateBodyControls.csproj` / `Program.cs` adapt the MetadataBuilder producer and actual-tool verifier from `/workspace/scratch/uia-bodyproof-mutants-v3422`. Target: `UIAutomationClient.dll`, `System.Windows.Automation.ClientSideProviderFactoryCallback`, target kind `delegate`.

Expected root workflow:

```sh
dotnet build /workspace/scratch/delegate-body-controls-v3477/DelegateBodyControls.csproj -o /tmp/delegate-controls-build-v3477
dotnet /tmp/delegate-controls-build-v3477/DelegateBodyControls.dll produce /tmp/simple-contracts-metadata-v3473/candidate.tsv <exact-source-manifest-sha256> /tmp/delegate-controls-fixtures-v3477
dotnet /tmp/delegate-controls-build-v3477/DelegateBodyControls.dll verify <rebuilt-actual-metadata-tool.dll> /tmp/delegate-controls-fixtures-v3477
```

The producer requires a fresh output directory and the exact source manifest SHA-256. It validates all input hashes and the 11-primary/167-core inventory, clones all 11 current owners per case, replaces only the selected DLL, and writes each case's manifest and target list with hashes in `cases.tsv`. Every original core path/hash is retained verbatim. AssemblyDef name/version/culture/flags/hash algorithm/full public key and module MVID are preserved and compared. Generated DLLs are synthetic metadata fixtures; their signatures, attributes, and overall APIs do not establish API parity or Windows runtime behavior.

| Case | Sole generated mutation | Expected exit / JSON accepted |
| --- | --- | --- |
| real-baseline | Exact current selected owner | 0 / true |
| generated-baseline | Sealed MulticastDelegate-derived type; four Runtime Managed methods named .ctor, Invoke, BeginInvoke, EndInvoke; all RVA 0 | 0 / true |
| extra-runtime-method | Adds a fifth Runtime Managed method, RVA 0 | 1 / false |
| renamed-runtime-method | Renames Invoke; keeps count four and Runtime Managed/RVA 0 | 1 / false |
| il-zero-rva | Invoke implementation becomes IL Managed; keeps RVA 0 | 1 / false |
| runtime-unmanaged | Invoke becomes Runtime Unmanaged; keeps RVA 0 | 1 / false |
| pinvoke-flag | Adds Invoke PinvokeImpl; keeps Runtime Managed/RVA 0 | 1 / false |

`verify` calls the actual tool's `body-proof-profile` mode separately for every fixture with a 60-second process bound. It requires exact exit codes, parsable JSON, exactly one selected result, expected kind/type/source/hash, and matching manifest/target-list hashes. Exceptions or failures before JSON emission cannot count as successful rejection. It also rechecks generated PE shapes. Expected totals: two accepted baselines, five rejected mutants. Actual stdout/stderr and summary are written only when root runs the verifier.

Scope: selected TypeDef body guard, including nonpublic methods as implemented by the actual tool. No managed fixture execution, assembly-wide zero-body claim, strong-name signature validation, or API parity claim.
