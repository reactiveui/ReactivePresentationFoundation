# Keyboard event handler

> **Status:** `System.Windows.Input.KeyboardEventHandler` is a bounded accepted passive delegate contract in physical `PresentationCore` on technical commit `501d88f679cf7f7083fbc7560fa3ef2695030f90`. It supplies the canonical typed callback for existing `KeyboardEventArgs` values. It does not register, produce, route, or observe keyboard input.

The public nullable-oblivious declaration is:

```csharp
public delegate void KeyboardEventHandler(object sender, KeyboardEventArgs e);
```

A consumer can declare and directly invoke the handler with an existing payload:

```csharp
using System.Windows.Input;

var sender = new object();
var eventArgs = new KeyboardEventArgs(Keyboard.PrimaryDevice, 0);
KeyboardEventHandler handler = (actualSender, actualEventArgs) =>
{
    Console.WriteLine(ReferenceEquals(sender, actualSender));
    Console.WriteLine(ReferenceEquals(eventArgs, actualEventArgs));
};

handler(sender, eventArgs);
```

Direct invocation preserves the supplied sender and event-argument references. The delegate adds no wrapper validation, so null references also pass through to the target at runtime. Combination, invocation-list order, removal, and handler exception propagation follow ordinary CLR multicast-delegate behavior.

## Metadata and ownership

`KeyboardEventHandler` is a public sealed `MulticastDelegate` physically owned by `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. Its generated surface contains the runtime-implemented constructor plus `Invoke`, `BeginInvoke`, and `EndInvoke`; none has a managed method body. The `sender` and `e` parameters are nullable-oblivious, matching genuine WPF 10.0.13 reference and runtime metadata.

The delegate depends on the existing public `KeyboardEventArgs` type in the same physical assembly. This slice adds no new payload state or behavior. The focused coverage run hit all 3 existing executable lines in `KeyboardEventArgs.cs`, while the new delegate declaration contributes zero executable lines, zero branches, and no sequence point. Coverage for the added contract is therefore N/A on a zero-body denominator.

## Delivery, validation, and limits

Strict `PresentationCore` owner builds completed with zero warnings and zero errors for `net8.0`, `net9.0`, `net10.0`, and `net11.0`. Source callers passed on .NET 8.0.31, 9.0.20, 10.0.13, and 11.0.0-rc.2.26504.105. The focused .NET 10.0.13 run passed 2/2 tests. A caller compiled only against Microsoft.WindowsDesktop.App.Ref 10.0.13 passed when bound to the candidate, and its assembly bytes remained unchanged across execution.

Official reference/runtime and rebuilt reference/candidate comparisons both have raw and semantic public/protected metadata equality and reject all 159 independent scalar-leaf mutations. The exact seven-package `10.0.13-passive4035` feed passed isolated restore and strict package-caller builds on all four target frameworks; package callers passed on the same four pinned runtimes, and the four packaged `PresentationCore.dll` assets byte-match the audited owner builds.

The [dated validation dossier](validation/keyboard-event-handler-2026-10-20/README.md) and [machine-readable acceptance manifest](validation/keyboard-event-handler-2026-10-20/manifest.json) bind those results to the exact technical commit, evidence lineage, package closure, protected inputs, and rejected stale evidence.

This accepted slice supplies only the passive managed delegate identity and ordinary direct invocation. It does not add a keyboard event, event owner or producer, routed-event registration or dispatch, `KeyboardEventArgs` production, keyboard-device state observation, focus acquisition, key translation, text input, platform integration, native calls, or Windows execution evidence.
