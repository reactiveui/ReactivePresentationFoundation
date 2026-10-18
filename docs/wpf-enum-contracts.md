# WPF enum declaration contracts

**Scope:** Six accepted public enum declarations from `RPF.WindowsBase`: one diagnostics type, two packaging types, and three rights management types. This guide summarizes their declared names and values. The types contain no executable behavior.

## Verified boundary

The strict `net10.0` main build passed with zero warnings and zero errors (149.046 seconds). For each enum, full raw metadata extraction from the candidate, pinned Windows Desktop reference, and runtime assembly was compared. All 12 candidate-to-reference and candidate-to-runtime comparisons passed with exact JSON equality, including assembly identity, type/member attributes, fields, and constants. The runtime check is a metadata comparison; it does not execute Windows behavior.

The candidate metadata reports zero declared methods and zero executable bodies for all six enums. Their executable line and branch denominators are zero, so coverage is N/A; this is not a 100% coverage claim. The containing assembly has executable code, and this statement applies only to these six enum types.

## WindowsBase declarations (6)

| Type | Values | Declaration boundary |
|---|---|---|
| `System.Diagnostics.PresentationTraceLevel` | `None=0`, `Low=1`, `Medium=2`, `High=3` | `Int32`; no custom attributes. Provides no tracing sources, listeners, or logging. |
| `System.IO.Packaging.CertificateEmbeddingOption` | `InCertificatePart=0`, `InSignaturePart=1`, `NotEmbedded=2` | `Int32`; certificate placement labels only. Provides no signing or cryptography. |
| `System.IO.Packaging.VerifyResult` | `Success=0`, `InvalidSignature=1`, `CertificateRequired=2`, `InvalidCertificate=3`, `ReferenceNotFound=4`, `NotSigned=5` | `Int32`; result labels only. Provides no signature verification. |
| `System.Security.RightsManagement.AuthenticationType` | `Windows=0`, `Passport=1`, `WindowsPassport=2`, `Internal=3` | `Int32`; labels only. Provides no authentication, DRM, licensing, or decryption service. |
| `System.Security.RightsManagement.UserActivationMode` | `Permanent=0`, `Temporary=1` | `Int32`; activation mode labels only. Provides no activation or certificate issuance. |
| `System.Security.RightsManagement.ContentRight` | `View=0`, `Edit=1`, `Print=2`, `Extract=3`, `ObjectModel=4`, `Owner=5`, `ViewRightsData=6`, `Forward=7`, `Reply=8`, `ReplyAll=9`, `Sign=10`, `DocumentEdit=11`, `Export=12` | `Int32`; symbolic labels only. Provides no DRM or permission enforcement. |

## Dated evidence

The [WindowsBase enum validation record](validation/windowsbase-enums-2026-10-18/README.md) contains build receipts, raw metadata extractions and comparisons, the metadata gate source and build receipt, source review, and original source provenance. The original WPF declarations and MIT license are retained separately under the evidence packet. The source repository is .NET Foundation WPF commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.
