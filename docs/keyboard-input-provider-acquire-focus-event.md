# Keyboard input-provider focus acquisition event data

> **Status:** `KeyboardInputProviderAcquireFocusEventArgs` and `KeyboardInputProviderAcquireFocusEventHandler` form a bounded accepted passive `PresentationCore` contract. They carry and dispatch a focus-acquisition notification; RPF does not currently acquire focus or produce this event.

The payload records whether an input provider acquired keyboard focus, together with the keyboard device and timestamp inherited from `KeyboardEventArgs`:

```csharp
using System.Windows.Input;

KeyboardDevice device = Keyboard.PrimaryDevice;
var args = new KeyboardInputProviderAcquireFocusEventArgs(
    device,
    timestamp: 125,
    focusAcquired: true);

KeyboardInputProviderAcquireFocusEventHandler handler = (sender, eventArgs) =>
{
    Console.WriteLine(eventArgs.FocusAcquired);
};

handler(this, args);
```

Directly invoking the delegate calls the consumer's managed method with the same sender and payload references. Constructing the payload or invoking the delegate does not ask the device, window system, or operating system to move keyboard focus.

## Payload contract

`KeyboardInputProviderAcquireFocusEventArgs` is public, concrete, and unsealed. It derives directly from `KeyboardEventArgs`, which supplies the inherited `KeyboardDevice`, `Device`, and `Timestamp` getters. Its constructor forwards the exact device reference and every signed `Int32` timestamp to that base, then stores the supplied Boolean. `FocusAcquired` returns that value and has no public setter.

Passing a null keyboard preserves the inherited `InputEventArgs` validation: construction throws `ArgumentNullException` with `ParamName == "inputDevice"`. A newly constructed payload otherwise retains the routed-event base defaults: `RoutedEvent`, `Source`, and `OriginalSource` are null, and `Handled` is false.

The selected WPF runtime shape uses a private mutable Boolean field named `_focusAcquired` and an explicit getter. The field's mutability is an implementation-shape detail; the accepted public API exposes only the constructor and getter. All public reference-type positions in this pair remain nullable-oblivious.

## Typed dispatch hook

The handler is the canonical `void (object sender, KeyboardInputProviderAcquireFocusEventArgs e)` delegate. Its generated constructor and `Invoke`, `BeginInvoke`, and `EndInvoke` members have the exact WPF 10.0.13 runtime-implemented metadata.

The payload also overrides the protected `RoutedEventArgs.InvokeEventHandler` hook. When RPF's routed-event machinery invokes that hook, the override casts the supplied delegate to `KeyboardInputProviderAcquireFocusEventHandler` and calls it with the current route target as `sender` and the same payload instance as `e`. Standard multicast order is retained, a null sender passes through, and an exception from a handler propagates unchanged. A different delegate type fails at the typed cast with `InvalidCastException`; a null handler reaches invocation and fails with `NullReferenceException`.

This override is a dispatch specialization, not an event producer. The pair declares no event or routed-event identifier and performs no registration. Application code can invoke the public delegate directly, while the protected hook becomes relevant only if a framework producer supplies the payload to a routed dispatch path.

## Ownership and platform boundary

Both types are owned by strong-named `PresentationCore, Version=10.0.0.0, PublicKeyToken=31bf3856ad364e35` and ship through `RPF.PresentationCore` for `net8.0`, `net9.0`, `net10.0`, and `net11.0`.

The accepted slice contains managed storage and delegate dispatch only. It does not add an input-provider implementation, focus negotiation or transfer, a public focus-acquisition event, a routed-event registration, keyboard polling, window activation, dispatcher integration, native calls, or a Windows/Linux/macOS backend. The retained validation executes the carrier against RPF and uses official WPF binaries as metadata and caller authorities; it does not execute genuine WPF focus behavior on Windows.

The [dated validation dossier](validation/keyboard-input-provider-acquire-focus-event-2026-10-19/README.md) records the exact technical commit, admitted source set, WPF 10.0.13 metadata and IL evidence, builds, focused behavior, coverage, mutations, callers, package assets, archive review, and documentation guard.
