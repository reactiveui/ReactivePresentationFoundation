# Excluded enum owner assessment v3567

Source/retained-metadata inspection only. No managed execution, builds, tests, Git, runtime evidence, or product edits. No eligible absent WPF enum owner was found among the 31 excluded owners. Adding their enums to existing RPF WPF owners would change genuine ownership; creating signed Microsoft dependency impersonations would be inappropriate.

## Denominator and classification

The retained genuine inventory has 752 public top-level enums: 310 in the 19 selected WPF owners (17 physical candidates; PresentationUI and System.Windows.Presentation have zero enums), and 442 in 31 excluded owners. `excluded-owners.tsv` lists every excluded owner/count; `excluded-enums.tsv` lists all 442 owner/name/literal-count tuples directly from that inventory. Existing inventory reports zero missing from expected owner in the 310-name scope. This does not assert full metadata equality.

Excluded owner groups (mutually exclusive):

* WPF/UIA ancillary or WPF/WinForms integration: UIAutomationClientSideProviders (0), WindowsFormsIntegration (0). Genuine types are a provider entry point and host/integration classes, not enums. System.Windows.Primitives (0) is an empty reference owner, not a hidden enum tranche.
* Windows Forms/Visual Basic/desktop drawing design surface: Accessibility (1); Microsoft.VisualBasic.Forms (6); Microsoft.VisualBasic (0); System.Design (0); System.Drawing.Common (63); System.Drawing.Design (0); System.Drawing (0); System.Private.Windows.Core (0); System.Private.Windows.GdiPlus (0); System.Windows.Forms.Design.Editors (0); System.Windows.Forms.Design (11); System.Windows.Forms.Primitives (8); System.Windows.Forms (228). Total 317 enums in 13 owners. These are separate desktop APIs, not missing WPF-owned declarations.
* Shared .NET ancillary dependencies: Microsoft.Win32.Registry.AccessControl (0); Microsoft.Win32.SystemEvents (4); System.CodeDom (7); System.Configuration.ConfigurationManager (12); System.Diagnostics.EventLog (11); System.Diagnostics.PerformanceCounter (5); System.DirectoryServices (39); System.Formats.Nrbf (1); System.IO.Packaging (4); System.Resources.Extensions (0); System.Security.Cryptography.Pkcs (5); System.Security.Cryptography.ProtectedData (1); System.Security.Cryptography.Xml (0); System.Security.Permissions (35); System.Windows.Extensions (1). Total 125 enums in 15 owners. Being used by WPF does not transfer these declarations into WPF owners.

Thus the absent WPF ancillary owners contribute **zero** eligible enums; 317 + 125 = 442 excluded enums. No product enum source proposal is warranted from this denominator.

## Smallest plausible adjacent tranche and blocker

System.IO.Packaging is the closest useful cross-platform adjacent API: CompressionOption, EncryptionOption, PackageRelationshipSelectorType, TargetMode (four enums). None of these names appeared in the inspected product `src` or `schema` searches. Genuine ownership is System.IO.Packaging, not WindowsBase. Existing WindowsBase CertificateEmbeddingOption and VerifyResult are different genuine WindowsBase-owned types and must remain there. Packaging functionality also includes classes and relationships, so four bare enums do not implement packaging support. Next prerequisite is an explicit dependency/packaging scope decision and authentic System.IO.Packaging dependency closure, preferably the genuine supported package, plus verification of candidate assets and metadata before counting anything as product coverage. No counterfeit owner project or dependency was prepared.

Microsoft.Win32.SystemEvents has four ancillary event enums (PowerModes, SessionEndReasons, SessionSwitchReason, UserPreferenceCategory), but its native event service is not a WPF enum acceleration target. System.Windows.Extensions has only X509SelectionFlag, a certificate-dialog API; the product already pins the genuine System.Windows.Extensions 10.0.13 package and retains original identity policy in RPF.Wpf.Compatibility. It is not a fresh WPF owner candidate. No local enum redefinitions of these names were found in src/schema.

## Authority and licensing

Metadata authority: Microsoft.WindowsDesktop.App.Ref 10.0.13 retained ref/net10.0 files, with complete unchanged paths/hashes in `authority/reference.tsv` (source SHA256 365dd43368c410344f07785b8f81d7a07e139e71fcd7d56343c52443e4bcca12). Inventory `/workspace/scratch/wpf-enum-inventory-v3446/inventory.json` SHA256 79148978fc094e3cd082aa6fdb3c0c9978780d06bac446339b5890c91080f10b is a retained root-produced observation, not rerun here. Ref package MIT license copied verbatim to `authority/desktop-reference.LICENSE`, SHA256 a89886665765362eb77e0f8e26602c924520041d1711b2eedc136434fe4d01ab.

Read-only source corroboration used the retained WPF tree at `/workspace/scratch/enum-struct-discovery-v3108/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d/src`: packaging source namespaces and ordinary MIT file headers. No source is redistributed or treated as fresh 10.0.13 metadata authority. Product duplicate/dependency checks inspected `/workspace/ReactivePresentationFoundation/src`, `schema`, `Directory.Packages.props`, and the genuine dependency provenance in `third-party/System.Windows.Extensions/10.0.13/PROVENANCE.json`.
