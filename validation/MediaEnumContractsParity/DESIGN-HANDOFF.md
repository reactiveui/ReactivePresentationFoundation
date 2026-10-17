# Root acceptance handoff

Prepared scope: exactly 20 enum types / 79 public field rows / 59 named literals, all `int`; the only Flags type is `System.Windows.Media.Imaging.BitmapCreateOptions`. The 20 proposed source files are in `ProductDraft`; namespace placement is declared inside each file. No source or project outside this new validation folder has been edited.

Canonical reference: `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll`.

Canonical PE SHA256: `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`.
Scope SHA256: `42180c4da34590508459763d314485930a900a785c02fc4867d846d2a0058fca`.
Canonical JSON SHA256: `6c9797352bcb4d0b54e16c60ee5afd2e8e0cd036d7cb1206cee76e5477c7b29d`.

The metadata helper build passed with zero warnings/errors. Self-comparison PASS, exact repeated canonical extraction PASS, 19 negative controls PASS. Reflection identity plus raw signature/AssemblyRef scopes are compared. No Microsoft code execution or product builds/tests occurred. Root acceptance remains pending, with no declaration coverage claim yet.

Root must run strict PresentationCore acceptance after installing/reviewing declarations, use the strong `--compare` CLI in README on the actual assembly, prove paired PE/PDB identity plus zero MethodDef/sequence-point rows for the scope, and refresh public docs before committing. Preserve existing historical baselines and validation folders. No files under `src` were created by this preparation.
