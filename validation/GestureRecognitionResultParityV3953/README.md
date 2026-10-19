# GestureRecognitionResult parity packet

Status: **ACCEPT**

Selected API: `System.Windows.Ink.GestureRecognitionResult` in `PresentationCore`.

This is a passive result carrier. Its canonical internal constructor stores two existing enum values without validation or normalization, and its two public getters return those values. The implementation has no native call, global state, dispatcher/thread dependency, allocation beyond the carrier itself, or missing type dependency. This packet does not propose `GestureRecognizer` or its native producer path.

## Surface

```csharp
public class GestureRecognitionResult
{
    public ApplicationGesture ApplicationGesture { get; }
    public RecognitionConfidence RecognitionConfidence { get; }
}
```

The canonical runtime also has exactly one internal constructor with parameters `(RecognitionConfidence confidence, ApplicationGesture gesture)` and two private, mutable instance fields named `_confidence` and `_gesture`. The type is public, unsealed, nonabstract, auto-layout, derives directly from `System.Object`, and implements no interfaces.

## Validation result

| Gate | Result |
| --- | --- |
| Base revision | `9e6437862e2ccd993010d917df9a687dec515d72` |
| Official authority | WPF `v10.0.13`, source commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, REF and win-x64 runtime packages `10.0.13` |
| Owner build net8.0 | PASS, 0 warnings, 0 errors |
| Owner build net9.0 | PASS, 0 warnings, 0 errors |
| Owner build net10.0 | PASS, 0 warnings, 0 errors |
| Owner build net11.0 | PASS, 0 warnings, 0 errors |
| Focused tests | PASS, 7/7 |
| Selected production file coverage | PASS, 12/12 instrumented lines (100%); no branch points |
| Metadata | PASS, official REF/runtime/candidate public contract exact |
| Complete selected-type shape | PASS, official runtime/candidate exact |
| IL | PASS, constructor stores both arguments; each getter loads its matching field |
| Mutations | PASS, 12/12 contract-leaf mutations rejected |
| Genuine caller | PASS, caller compiled against official WPF 10.0.13 REF bound to candidate and read both properties |
| Package | PASS, all four packaged assemblies byte-match the corresponding strict-build assemblies |

The package is integration-ready. `DESTINATION-MAP.tsv` lists the three items to copy. `MANIFEST.sha256` covers every file in this packet except itself using repository-relative paths. `records/metadata-validation.json` is the machine-readable parity and coverage receipt.

## Reproduction

Use the repository's configured .NET SDK and run the owner build for each of `net8.0`, `net9.0`, `net10.0`, and `net11.0`. Run `FocusedTests`, `Metadata`, `GenuineCaller/Caller`, and `GenuineCaller/Host` from this directory. Exact commands and outcomes are preserved in `records/validation-commands.md` and the adjacent logs.
