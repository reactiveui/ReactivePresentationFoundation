# Input-method state change event data

> **Status:** `System.Windows.Input.InputMethodStateChangedEventArgs` and `InputMethodStateChangedEventHandler` form a bounded accepted passive `PresentationCore` contract in technical commit `04194e6a4d9250fab31bf94eefecb917c3053c74`. The carrier reports which one of six input-method settings changed. RPF does not currently produce this event or integrate with a platform input method editor.

A consumer can inspect a payload supplied by an internal producer and use the typed handler signature:

```csharp
using System.Windows.Input;

static void OnInputMethodStateChanged(
    object sender,
    InputMethodStateChangedEventArgs e)
{
    if (e.IsImeConversionModeChanged)
    {
        Console.WriteLine("The IME conversion mode changed.");
    }
}

InputMethodStateChangedEventHandler handler = OnInputMethodStateChanged;
```

The class has no public constructor. Declaring or directly invoking the delegate does not register an event, query an input method, or change any operating-system input state.

## One-hot state properties

The six public getter-only Boolean properties compare one stored discriminator with one internal enum member:

| Internal discriminator | Value | Public property that is `true` |
| --- | ---: | --- |
| `ImeState` | 1 | `IsImeStateChanged` |
| `MicrophoneState` | 2 | `IsMicrophoneStateChanged` |
| `HandwritingState` | 3 | `IsHandwritingStateChanged` |
| `SpeechMode` | 4 | `IsSpeechModeChanged` |
| `ImeConversionModeValues` | 5 | `IsImeConversionModeChanged` |
| `ImeSentenceModeValues` | 6 | `IsImeSentenceModeChanged` |

For every recognized value, exactly one property is `true` and the other five are `false`. The internal `InputMethodStateType.Invalid` member has value zero. `Invalid` and every undefined underlying `Int32` value leave all six properties `false`; construction performs no validation or normalization.

## Internal construction and discriminator

`InputMethodStateChangedEventArgs` is a public, unsealed `EventArgs` subclass. Its only constructor is internal:

```csharp
internal InputMethodStateChangedEventArgs(InputMethodStateType statetype)
```

The constructor stores the exact discriminator in the private mutable `_statetype` field. Each getter performs one equality comparison; there is no setter, derived-state cache, event dispatch, device query, or side effect.

`InputMethodStateType` is internal, uses `Int32` as its underlying type, and contains the contiguous values `Invalid` through `ImeSentenceModeValues` shown above. It exists as the runtime-facing discriminator for the carrier and is not part of the public consumer surface.

## Delegate and metadata

`InputMethodStateChangedEventHandler` is the public nullable-oblivious delegate `void (object sender, InputMethodStateChangedEventArgs e)`. Direct invocation preserves the supplied sender and payload references. Combination, invocation order, removal, null arguments at runtime, and handler exceptions follow ordinary multicast-delegate behavior.

The generated delegate surface contains the canonical runtime-implemented constructor plus `Invoke`, `BeginInvoke`, and `EndInvoke`; those members have no managed IL bodies. The public carrier shape and complete delegate metadata match Microsoft.WindowsDesktop.App.Ref 10.0.13 exactly. The complete carrier metadata and managed IL, complete delegate metadata, and internal enum metadata match the pinned WPF 10.0.13 runtime exactly. The reference assembly omits the internal enum and uses an internal parameterless carrier stub, so runtime and pinned source authority establish the implementation constructor and discriminator.

All three types are physically owned by `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`.

## Delivery, validation, and limits

RPF delivers the public carrier and delegate through `RPF.PresentationCore` for `net8.0`, `net9.0`, `net10.0`, and `net11.0`. Strict owner/focused builds completed with zero warnings and zero errors on every target. Focused tests and isolated package callers each passed 6/6 on every target. The genuine WPF-reference-compiled caller passed 6/6 when bound to the candidate on `net10.0`. Whole changed-production coverage is 9/9 executable lines; the enum and delegate are declaration-only, and the cohort has zero executable branch points. Three targeted semantic, enum-value, and delegate-signature mutants were killed.

The validated six-package graph includes `RPF.PresentationCore.10.0.13-inputmethodstate.v4012.cac60b.nupkg`; all four packaged `PresentationCore.dll` assets byte-match the corresponding strict-build outputs. The [dated validation dossier](validation/input-method-state-changed-event-2026-10-20/README.md) and its [machine-readable acceptance manifest](validation/input-method-state-changed-event-2026-10-20/manifest.json) bind these results to exact technical commit `04194e6a4d9250fab31bf94eefecb917c3053c74`.

This accepted slice supplies passive managed state reporting and a typed delegate. It does not supply an `InputMethod` state-change event producer, input-manager or dispatcher integration, IME activation or conversion, speech, microphone, handwriting, keyboard-layout, text-services, TSF, native Windows, Linux, or macOS integration, or genuine platform event execution.
