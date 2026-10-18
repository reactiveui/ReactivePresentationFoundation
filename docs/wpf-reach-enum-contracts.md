# ReachFramework enum contracts

The current `RPF.ReachFramework` source supplies 28 public `System.Int32` enums with 323 literal fields. Their physical assembly identity is `ReachFramework, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`.

| Namespace | Types |
|---|---|
| `System.Printing` (18) | `Collation`, `ConflictStatus`, `DeviceFontSubstitution`, `Duplexing`, `InputBin`, `OutputColor`, `OutputQuality`, `PageBorderless`, `PageMediaSizeName`, `PageMediaType`, `PageOrder`, `PageOrientation`, `PageQualitativeResolution`, `PagesPerSheetDirection`, `PhotoPrintingIntent`, `PrintTicketScope`, `Stapling`, `TrueTypeFontMode` |
| `System.Printing.Interop` (1) | `BaseDevModeType` |
| `System.Windows.Xps.Packaging` (5) | `PackageInterleavingOrder`, `PackagingAction`, `XpsDigSigPartAlteringRestrictions`, `XpsImageType`, `XpsResourceSharing` |
| `System.Windows.Xps.Serialization` (4) | `FontSubsetterCommitPolicies`, `PrintTicketLevel`, `SerializationState`, `XpsWritingProgressChangeLevel` |

`XpsDigSigPartAlteringRestrictions` and `FontSubsetterCommitPolicies` carry `[Flags]`. Exact names, constants, field order and attributes are retained in the evidence rather than reproduced here.

The strict Release owner build passed for `net8.0`, `net9.0`, `net10.0` and `net11.0` with zero warnings and errors. Full raw metadata comparison of the `net10.0` candidate against genuine Windows Desktop 10.0.13 runtime metadata passed for all 28 types. Reference metadata comparison passed for 25 types; `ConflictStatus`, `PrintTicketScope` and `BaseDevModeType` differ solely because the genuine reference omits `[ComVisible(false)]`, retained by both the candidate and genuine runtime. There is no claim of exact reference parity for those three types.

The measured candidate assembly contains exactly these 28 enums, zero declared methods and zero executable bodies. Executable line and branch coverage is N/A, with zero executable denominators. This is declaration-shape validation; SDK27 admission, packaging and runtime caller validation remain pending.

These declarations supply labels and flags. They establish no printing backend, printer discovery, PrintTicket processing, DEVMODE conversion, XPS packaging or serialization, font processing, signing, or Windows execution behavior.

The [dated validation record](validation/reach-enums-2026-10-18/README.md) retains original WPF source and full MIT license, current product source, source hashes, build receipts, metadata gate source and raw comparisons. Source is pinned to .NET Foundation WPF commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`; package version 10.0.13 and assembly version 10.0.0.0 are separate identifiers.

Later SDK source integration and its actual selection-test results are tracked in the [common SDK/package admission record](validation/enum-sdk-admission-2026-10-18/README.md). The pending statements above describe this owner metadata evidence set; consult the common record for later gates. Its measured changed-scope coverage passes; none of that integration changes the metadata failures or behavioral boundaries recorded here.
