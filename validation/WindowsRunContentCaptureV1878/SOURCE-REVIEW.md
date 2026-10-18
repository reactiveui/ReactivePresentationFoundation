# Source audit and provenance (pre-execution)

Reviewed the complete harness source: bootstrap `Program.cs`, shared `Evidence.cs`, native `Oracle/Program.cs`, full `Oracle/Cases.cs`, both project files, SDK/build isolation files, and README. This audit describes source properties only. No build, test, Git operation or Windows execution was performed by the authoring subagent. The root owns compile verification, integration, commit and final review. No expected observations or fabricated runtime output are supplied.

Subsequent root verification compiled private Linux copies of both projects with zero warnings and zero errors (bootstrap 3.76 seconds; WPF caller 3.53 seconds). It selected the available preview SDK `11.0.100-rc.2.26504.105` privately; the public capture retains stable SDK 10 selection and empty local Directory.Build isolation files. This establishes compilation under that private adaptation only, not execution on Windows or verification of the unchanged public SDK 10 command. No Windows observations have been collected.

The bootstrap follows the retained `validation/LocalWindowsCaptureV810` C# pattern: Windows/x64 guard; clean Git identity; installed SDK and exact runtime listing; child process argument lists, raw logs, real exit status and timeout; actual native receipt validation; external evidence directory; ZIP and SHA-256. The native harness follows the `validation/BitmapWindowsCaptureV558` assembly and portable PDB/source retention pattern. It is a new independent public caller and does not reuse the bitmap corpus.

## Guidance and limits

The motivating review is `scratch/canonical-run-content-review-v1873/REVIEW.md`. Pinned public WPF guidance came from the retained `validation/TextBufferParityV341/Guidance/wpf-v10.0.0.tar.gz`, archive SHA-256 `6eaf366fa852f131b55e5efeea3731c2e4f6c8dbfa688431e8203b955f694b5d`. Its document source directory is `wpf-10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/`.

Public source pointers:

- [Run.cs](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Run.cs): default and string constructors, `OnTextUpdated`, text changed callback and null coercion.
- [TextElement.cs](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextElement.cs): logical children read actual document positions/emptiness.
- [RangeContentEnumerator.cs](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/RangeContentEnumerator.cs): cached and unread Current, MoveNext and Reset have distinct evaluation order.
- [TextContainer.cs](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextContainer.cs): insertion/deletion and actual content generations.

SHA-256 of the complete extracted files reviewed (stored with `.cs.txt` suffix in `scratch/document-cursor-v1763/guidance`):

| Source | SHA-256 |
| --- | --- |
| Run.cs | `7722e80d3cb7a32e219ec0e229454b497727725d4cbd153f7b549f2eb8eed7aa` |
| TextElement.cs | `b07fe0abf952bb0a873794251f4889154aede0522432378e28c68c93c4f1c6ab` |
| RangeContentEnumerator.cs | `de559f2438c9da24a3feea7565794c215b483776d48e7defb1b5594b9b6aaf34` |
| TextContainer.cs | `1960769024523c52c8d4f75f670249e574f1b0774a0ba5a7a6d63416acd412a0` |

Source inference is not a Windows execution result, and the source/runtime patch versions differ explicitly. The callback and cursor outcomes must be read from the eventual Windows archive.

## Compiler pins

All four Microsoft.WindowsDesktop.App.Ref **10.0.13**, `ref/net10.0` files are checked by physical reference path and exact SHA-256 at native startup. These are the existing canonical public reference fixtures, independently read and hashed during authoring:

| File | SHA-256 |
| --- | --- |
| PresentationFramework.dll | `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8` |
| PresentationCore.dll | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` |
| WindowsBase.dll | `f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c` |
| System.Xaml.dll | `84ed34ca62f1121c29d608f5907648a06150f24037b054db562f6b9ec013990f` |

The capture retains identities for every resolved compiler reference, not only these four. Reference identity does not prove runtime implementation bytes. Loaded managed runtime assemblies have their own actual physical paths and SHA-256 identities in the native receipt. Core runtime must be 10.0.13; the four WPF actors must physically come from `Microsoft.WindowsDesktop.App/10.0.13`. Their exact file and product versions are retained without replacing them with the source tag.

## Whole-harness review points

- Native `Main` is explicitly `[STAThread]`; process and OS must be x64 Windows.
- Both projects isolate repository Directory.Build settings. The bootstrap explicitly lists its two C# inputs so it cannot compile the nested WPF caller accidentally.
- Genuine SDK WPF references are used. No RPF project/package reference or replacement assembly is loaded deliberately; loaded RPF assembly names are rejected.
- All behavioral calls are public WPF APIs and genuine `Run` derivations. Reflection/PE metadata serves physical provenance only, never behavior or arbitrary internal calls.
- Constructor callbacks use a case-scoped static recorder established before construction, so instance field initialization does not erase constructor observations.
- Every case starts with fresh instances. Distinct metadata overrides live on distinct CLR types. WPF combines changed callbacks through its own metadata behavior.
- Each further-derived class invokes the harness base class's static `EnsureMetadata` method before registering its override, ensuring that the harness base metadata is installed first even if a derived case is run alone.
- Equal-style experiments apply actual Style instances containing a Setter. Equal setter cases include real constructor/pointer/previous-setter content, separately from readable metadata defaults.
- Four old cursor preparations distinguish cache state. The prepared unread cursor is not read before mutation. The parent cursor advances to the middle derived child; identity numbers distinguish elements without reading their properties.
- Old cursor outcomes precede fresh post-mutation reads. Exceptions are observed independently at each cursor call, including calls after a prior failure.
- Untouched initial setter/coercion variants avoid preliminary snapshots. Callback diagnostic reads are explicit; Text is not read recursively inside CoerceValueCallback.
- Reentry is bounded to one nested setter and propagates errors through normal callback invocation. No callback exception is silently converted to a successful outer write.
- Operation exceptions are data; setup failures produce HOLD. Capture success does not assert any proposed semantic result.
- Portable PDB checksums are SHA-256 and checked against actual source bytes before retention, including generated compiler documents. Caller DLL/PDB/config/deps and build source inputs are retained for independent review.
- The exact generated runtime config is retained before pinning. Only the expected two framework entries are pinned, and the executed config is retained separately. Native runtime checks happen again inside the actual Windows process.
- Final manifest excludes itself and precedes ZIP creation. The ZIP checksum is calculated after the ZIP closes. Failed startup/build/native captures are packaged when the output directory remains writable.
- There is no automation, messaging, deployment, installation, product mutation, expected-row generation or new production-coverage claim in the harness.
