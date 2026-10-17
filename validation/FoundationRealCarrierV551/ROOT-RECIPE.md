# Root execution recipe and completed evidence

Execution is complete for eight strict builds and final V627 PE/runtime proofs; see REPORT.md and compound-plan.json. The retained logs record V573/V584 carrier builds, V622 Reader and V626 Consumers, all zero warnings/errors. Commands below describe reproduction, not a request to rerun completed work. Use `/workspace/ReactivePresentationFoundation` and `/workspace/toolchains/dotnet/dotnet`; reviewed physical SDK/NuGet input paths must exist. Outputs are ordinary C# compiler bytes. Repository analyzers and warnings-as-errors remain enabled; no broad suppression or alternate emitter is used.

Build Reader once and Consumer once for each framework. ConsumerTfm is required to select the restore target; TargetFramework alone is insufficient under repository defaults. External intermediate output is supported because the Consumer excludes obj/bin from default source items.

```bash
/workspace/toolchains/dotnet/dotnet build validation/FoundationRealCarrierV551/Reader/Reader.csproj -c Release -o /tmp/foundation-carrier-v622/Reader
for tfm in net8.0 net9.0 net10.0 net11.0; do
  /workspace/toolchains/dotnet/dotnet build validation/FoundationRealCarrierV551/Consumer/Consumer.csproj -c Release -p:ConsumerTfm="$tfm" -p:BaseIntermediateOutputPath="/tmp/foundation-carrier-v626/obj/$tfm/" -o "/tmp/foundation-carrier-v626/$tfm"
done
```

For each framework build both roles with `-p:CarrierTfm=net8.0 -p:CarrierRole=Compiler` (substitute framework/role). Carrier output normally resides in `validation/FoundationRealCarrierV551/records/$tfm/$role/carrier/$tfm/`. Retain complete stdout/stderr. The final retained actual carrier bytes are `docs/validation/foundation-real-carriers-2026-10-17/evidence/$tfm-$role.dll`; their hashes and MVIDs are in compound-plan.json.

Pass arguments to Reader and Consumer in this exact order: reviewed pins, inventory, TFM, role, actual carrier path. Compiler and Runtime select compile inputs; both runtime executions use the same framework's Runtime selected owners. Example for retained net8.0 Compiler:

```bash
/workspace/toolchains/dotnet/dotnet /tmp/foundation-carrier-v622/Reader/RPF.Validation.FoundationRealCarrierReader.dll validation/FoundationRealCarrierV551/reviewed-pins.input.json validation/FoundationRealCarrierV551/remaining-25.tsv net8.0 Compiler docs/validation/foundation-real-carriers-2026-10-17/evidence/net8.0-Compiler.dll
/workspace/toolchains/dotnet/dotnet exec --fx-version 8.0.31 --roll-forward Disable /tmp/foundation-carrier-v626/net8.0/RPF.Validation.FoundationRealCarrierConsumer.dll validation/FoundationRealCarrierV551/reviewed-pins.input.json validation/FoundationRealCarrierV551/remaining-25.tsv net8.0 Compiler docs/validation/foundation-real-carriers-2026-10-17/evidence/net8.0-Compiler.dll
```

Use native runtime versions 8.0.31, 9.0.20, 10.0.12 and 11.0.0-rc.2.26504.105 for the corresponding framework. Final V627 receipts show all eight exact PE passes, 23-type reflection passes and three-owner identity/path/hash passes; joined receipts are true for the same carrier hash/MVID and reviewed input hash. Final V628 inventory-pin, canonical-pin, wrong-carrier and wrong-role negative controls all produce expected nonzero exits, and original before/after input hashes match. Reader wrong-role returns clean usage exit 2. Retain the earlier V618 unexpected Consumer canonical-pin success as historical failure evidence.

SHA256SUMS in the evidence directory's parent pins the retained artifacts. Physical source dependencies remain external. Recursive closure and shipping migration remain PENDING; every ExactDependencyClosurePass and standalone MigrationReceipt remains false.
