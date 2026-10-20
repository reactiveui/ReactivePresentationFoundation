# InputMethodStateChanged event validation — 20 October 2026

Status: **bounded accepted** for the passive `System.Windows.Input.InputMethodStateChangedEventArgs` carrier, `InputMethodStateChangedEventHandler` delegate, and internal `InputMethodStateType` discriminator on exact technical commit `04194e6a4d9250fab31bf94eefecb917c3053c74`. The [consumer guide](../../input-method-state-changed-event.md) describes the usable behavior and platform boundary. The companion [`manifest.json`](manifest.json) is the machine-readable acceptance ledger.

## Exact technical commit

The technical commit has tree `83e9c803cf6639cf3101aa7449ce0803521dd334` and parent `616b23be554af7428726334641f472f539c31fbb`. It adds exactly seven paths. This documentation follow-up changes no product, test, project, package, or technical-evidence byte.

| Added technical path | SHA-256 |
| --- | --- |
| `src/RPF.PresentationCore/Input/InputMethodStateChangedEventArgs.cs` | `98390d689d9fd9ffad350d70edc0e122007b0b1bb834b07f9c4859edd020dcc5` |
| `src/RPF.PresentationCore/Input/InputMethodStateChangedEventHandler.cs` | `7deb1c096ab6341e2d80dc168a00f893cea062e57f0d1256c7ed42049daff93d` |
| `src/RPF.PresentationCore/Input/InputMethodStateType.cs` | `af3df8626f033a64648759449d5afeeadf359086a1dffa2b63879afc18494024` |
| `tests/RPF.Presentation.Tests/InputMethodStateChangedEventArgsTests.cs` | `0e3b9f17599fcde5480cfc35675ba8b26ab352afcf5ad40b26543ad93cff9ff7` |
| `validation/InputMethodStateChangedContractParityV4012/FocusedTests/FocusedTests.csproj` | `86720b4449aa0ccd99aa3062795390ee6e539252003fa560e0590de8b4351af3` |
| `validation/InputMethodStateChangedContractParityV4012/GenuineReferenceCaller/GenuineReferenceCaller.csproj` | `036d9eb05eb1075c4d3cff15b041f7b061be202856ef0b174d605de0aefa3a5c` |
| `validation/InputMethodStateChangedContractParityV4012/PackageCaller/PackageCaller.csproj` | `d2a22ddfa04ba1d9695431632e0d54f04d60abad98f2d49720447c25590351b5` |

The retained technical packet's seven-path patch has SHA-256 `4580ee4e4fa42a38818744fe94a5a907082707f2f5a5f85b7c6da79f7532be7f`. Forward and reverse checks, patch/postimage byte comparison, a clean tracked worktree, and protected shared-file checks passed. The committed seven postimages above are the authoritative integrated bytes.

## WPF 10.0.13 authority and exactness

The comparison pins dotnet/wpf release `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`:

| Authority | SHA-256 |
| --- | --- |
| Selected `InputMethodStateChangeEventArgs.cs` source | `4a9b3aa94016b272de0789c6eeac7a671cccf5feecd01a572e81b7f470a45603` |
| Selected `InputMethodStateTypeInfo.cs` source | `d323da365cfcdceaaefe9bf5db5305f302958c0937e377ef2557c08410163dd0` |
| Selected `InputMethod.cs` source | `f710aac1265ba3903093c72219d03f77019cedb9887e512d30d51926f0b24105` |
| Microsoft.WindowsDesktop.App.Ref 10.0.13 `PresentationCore.dll` | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` |
| Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 `PresentationCore.dll` | `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` |

Both public types resolve to `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. The carrier is public, unsealed, derives directly from `EventArgs`, and exposes six public getter-only Boolean properties. Its complete WPF runtime shape is one private mutable `InputMethodStateType _statetype` field, one internal `(InputMethodStateType statetype)` constructor, and six direct comparison getters. Candidate/runtime normalized metadata and symbolic managed IL are exact.

The public carrier shape is exact against the reference assembly. The reference's internal carrier constructor is a parameterless throw-stub and the reference omits `InputMethodStateType`; neither is treated as implementation authority. The pinned runtime and source establish the internal constructor, private field, enum, and getter bodies.

The internal enum is sealed over `System.Enum` with an `Int32` underlying field. Its seven literals are `Invalid = 0`, `ImeState = 1`, `MicrophoneState = 2`, `HandwritingState = 3`, `SpeechMode = 4`, `ImeConversionModeValues = 5`, and `ImeSentenceModeValues = 6`. Candidate/runtime normalized metadata is exact.

The public sealed delegate derives from `MulticastDelegate`. Its runtime-implemented constructor takes `(object object, nint method)`. `Invoke` returns `void` and takes `(object sender, InputMethodStateChangedEventArgs e)`; `BeginInvoke` adds `(AsyncCallback callback, object object)` and returns `IAsyncResult`; `EndInvoke` takes `(IAsyncResult result)` and returns `void`. All reference positions are nullable-oblivious. Candidate/reference and candidate/runtime normalized delegate comparisons are exact, and the generated members have no managed bodies.

## Behavior, builds, coverage, and mutations

For each recognized discriminator, exactly its corresponding property is true. `Invalid`, `-1`, and `Int32.MaxValue` produce six false properties, demonstrating that invalid and undefined values are preserved without validation and match no getter. Direct typed invocation preserves sender and payload identity, multicast order, and removal behavior.

| Gate | `net8.0` | `net9.0` | `net10.0` | `net11.0` |
| --- | ---: | ---: | ---: | ---: |
| Strict owner/focused Release build | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors |
| Focused tests | 6/6 | 6/6 | 6/6 | 6/6 |
| Isolated package-caller tests | 6/6 | 6/6 | 6/6 | 6/6 |

Whole changed-production coverage is 9/9 executable lines in `InputMethodStateChangedEventArgs.cs`. `InputMethodStateType.cs` and `InputMethodStateChangedEventHandler.cs` are declaration-only. The cohort has zero executable branch points; the coverage tool's conventional empty-denominator rate is not an executed-branch claim.

All three targeted mutants were killed: changing the IME getter to compare the microphone state failed the one-hot test; changing `MicrophoneState` from value 2 to 8 failed the enum-metadata test; and changing the delegate sender type from `object` to `EventArgs` failed invocation and delegate-metadata tests. The unmodified minimal control passed 6/6.

## Callers and package delivery

The genuine caller compiled with zero warnings and errors against the pinned official WPF reference `PresentationCore.dll`, then passed 6/6 against the candidate `PresentationCore.dll` on `net10.0`. This proves ordinary reference-compiled use of the public carrier properties and delegate without compiling against RPF declarations.

The validated six-package local graph contains `RPF.PresentationCore.10.0.13-inputmethodstate.v4012.cac60b.nupkg`, SHA-256 `a83bf184a83f5307884db50d6dbc131cd65dc56008f4357766ddcfdaa280a488`. An isolated restore resolved the exact package graph, and the package-only caller built with zero warnings and errors and passed 6/6 on every supported target. Its four `PresentationCore.dll` assets byte-match the corresponding strict-build binaries:

| TFM | Package and strict-build `PresentationCore.dll` SHA-256 |
| --- | --- |
| `net8.0` | `ff65fb7a19bc4f4a2bca100ed71e4729123bd847222bab940bcd620036a0c34e` |
| `net9.0` | `c874eac068ce3c98714bf79f97a2b7b8dcecbbdb1c404f5abe2039aaad6f9a1b` |
| `net10.0` | `6778b44ecd00103908ee8e8d4c03a7bf5da7c8a9bf1dc09bbd00050f082a95a0` |
| `net11.0` | `fc11379f5806ee20c813057275dd2d4b086e836ba4ea2a0dbb7b56d8a8dd9b5b` |

## Documentation and acceptance boundary

This seven-path documentation overlay adds the consumer guide, this dossier, and the machine-readable manifest, plus one additive entry in the repository README, consumer navigation, compatibility worklist, and `RPF.PresentationCore` project README. The dated machine-generated API baselines and JSON worklists remain frozen historical snapshots.

The accepted result establishes passive managed state reporting, exact selected public/reference and complete runtime metadata, managed carrier IL, typed delegate behavior, four-target delivery, and package consumption. It does not establish an `InputMethod` event owner or producer, `InputManager` routing, focus or dispatcher integration, IME open/close or conversion operations, sentence-mode changes, speech recognition, microphone control, handwriting recognition, keyboard-layout switching, text services or TSF, native Windows execution, Linux/macOS input-method integration, or complete WPF input compatibility.
