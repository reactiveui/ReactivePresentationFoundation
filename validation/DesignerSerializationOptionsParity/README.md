# DesignerSerializationOptions parity evidence

This validation captures the parity contract for `System.Windows.Markup.DesignerSerializationOptions` and `DesignerSerializationOptionsAttribute`. The actor is root-v25's `wb-actor` WindowsBase build; the product facade build forwards the public contract through `RPF.WindowsBase.Facade` as `WindowsBase`.

## Contract

- The public `[Flags]` enum has exactly one supported member, `SerializeAsAttribute = 1`.
- `DesignerSerializationOptionsAttribute` is sealed. Its `AttributeUsage` targets methods, properties, and fields, with `AllowMultiple = false`.
- The attribute constructor accepts only `SerializeAsAttribute`. Zero, negative, undefined, and combined values throw `InvalidEnumArgumentException` with a null `ParamName`.
- The selected value is returned by the read-only `DesignerSerializationOptions` property.

The flags annotation does not permit combinations here: every value except `SerializeAsAttribute` is rejected.

## Evidence

The root-v25 run reports 15 genuine rows, exact canonical metadata parity, and six of six lines plus two of two branches covered (100%). The metadata comparison includes the whole attribute contract. The canonical comparison is against the WindowsBase reference assembly; its results are recorded in `records/root-v25/metadata-comparison.json` and the compared metadata is in `records/root-v25/actual-metadata.json` and `records/canonical-metadata.json`.

The validation snapshot contains the newly built WindowsBase implementation and facade, with PresentationCore and PresentationFramework companions retained from the earlier v20 snapshot. These focused checks establish the selected WindowsBase contracts. The archived product logs are gzip-compressed: [RPF.WindowsBase build log](records/product-build/RPF.WindowsBase-build.log.gz) records a 15.05-second build with zero warnings and zero errors; [facade build log](records/product-build/RPF.WindowsBase.Facade-build.log.gz) records a 5.61-second build with zero warnings and zero errors. The actor and source guards are archived alongside them in `records/product-build/`.

The enum declaration-only PE/PDB proof reports zero methods and zero sequence points, so method coverage is not applicable to the enum declaration. See [the enum declaration proof](records/root-v25/enum-declaration-proof.json).

The root-v25 coverage gate and restore receipts are [coverage-gate.txt](records/root-v25/coverage-gate.txt), [post-restore.txt](records/root-v25/post-restore.txt), and [source-restore.txt](records/root-v25/source-restore.txt). The restore receipt confirms all 54 actor, runner, and canonical caller inputs were restored byte-identically. Source hashes are in [frozen-source.sha256](records/frozen-source.sha256).

These results validate the enum and attribute contracts. They do not establish that a designer or serialization pipeline consumes the option.
