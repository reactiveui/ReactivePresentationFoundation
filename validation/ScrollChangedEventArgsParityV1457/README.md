# ScrollChangedEventArgs validation fixture

This .NET 10 fixture checks the bounded payload and typed dispatch contract of
`System.Windows.Controls.ScrollChangedEventArgs` and
`ScrollChangedEventHandler` in PresentationFramework. Accepted verification is recorded below.

## Contract under review

The class is public, unsealed, and derives from `RoutedEventArgs`. Its sole
declared constructor is internal:

```csharp
ScrollChangedEventArgs(Vector offset, Vector offsetChange,
    Size extent, Vector extentChange, Size viewport, Vector viewportChange)
```

It stores six value-type copies and exposes twelve public getter-only `double`
properties: `HorizontalOffset`, `VerticalOffset`, `HorizontalChange`,
`VerticalChange`, `ExtentWidth`, `ExtentHeight`, `ExtentWidthChange`,
`ExtentHeightChange`, `ViewportWidth`, `ViewportHeight`,
`ViewportWidthChange`, and `ViewportHeightChange`. Each getter returns the
corresponding component directly, without calculating or validating changes.

The protected override
`InvokeEventHandler(Delegate genericHandler, object genericTarget)` casts to
the public delegate `void ScrollChangedEventHandler(object sender,
ScrollChangedEventArgs e)` and forwards the target and this payload.

## Fixture structure

- [GenuineCaller](GenuineCaller/ReferenceCaller.cs) locates the internal
  constructor and protected override through reflection. Its project compiles
  against supplied WindowsDesktop reference assemblies using
  `OfficialReferenceDirectory`; the project requires that directory explicitly
  and identifies WindowsDesktop 10.0.13 as the intended reference input.
- [FocusedTests](FocusedTests/Contracts.cs) defines three test entry points,
  calling the construction, protected-dispatch, and custom-route checks in the
  compiled caller. `CandidateDir` supplies candidate assemblies.
- [CallerHost](CallerHost/Program.cs) loads six physical candidate assemblies
  (`WindowsBase`, `RPF.WindowsBase`, `RPF.Core`, `PresentationCore`, `System.Xaml`,
  and `PresentationFramework`), prints their identities, paths, and SHA-256
  hashes, and invokes `Verify` in a supplied compiled caller DLL. The host
  project also requires `CandidateDir` explicitly.

The shared project configuration targets `net10.0`; accepted execution used .NET 10.0.13.

## Checks represented in source

Construction checks cover the internal six-parameter signature and names,
absence of public constructors, class/delegate shape, the protected override
slot, and twelve getter-only properties. Distinct inputs detect component
swaps. Mutating original `Vector` and `Size` variables checks value-copy
behavior. Other checks cover default zeros, initial inherited routed state,
and component stability after inherited-state changes.

Boundary inputs include `Size.Empty` in both size positions and vectors with
NaN, positive and negative infinity, negative zero, finite extremes, and
positive and negative `double.Epsilon`. Comparisons use the returned double
bits. `Size.Empty` is expected to expose negative infinity for both dimensions;
the payload adds no validation beyond the supplied structs' own rules.

Protected dispatch checks target and payload reference identity, null target
forwarding, multicast order and shared `Handled` state, null-delegate failure,
wrong-delegate-type failure, and direct propagation of a handler exception
without invoking later handlers.

The route check registers a uniquely named direct routed event on `UIElement`,
attaches a `ScrollChangedEventHandler`, and raises the constructed payload. It
also exercises handler removal and routed exception propagation, then clears
the event identifier after failure. This tests the existing generic routed
event path with this payload; it does not test `ScrollViewer.ScrollChanged`
registration, event production, scrolling controls, or a scrolling engine.

## Verification status and limits

Accepted verification on 2026-10-17 recorded 3/3 focused TUnit tests passing, with zero failures or skips, and successful execution of the unchanged genuine-WindowsDesktop-10.0.13-reference-compiled caller against the physical candidate closure on .NET 10.0.13. Whole selected source-file coverage passed: 23/23 executable lines (100%) and 0/0 branches (no reported branches). All declared public/protected metadata matched the genuine reference contract with raw equality, including nullable encodings. The metadata comparer rejected these leaf mutations: ScrollChangedEventArgs: 546; ScrollChangedEventHandler: 159. These mutation counts are metadata-comparer probes, not runtime tests. See the [retained evidence dossier](../../docs/validation/generator-routed-contracts-2026-10-17/README.md).

The strict `framework-fourth.log` build completed with zero warnings and zero errors. PDB identity and source-checksum review passed for all six closure modules and all 1,074 PDB documents. This acceptance is bounded to the retained .NET 10 candidate and actual .NET 10.0.13 runtime; it does not establish other target frameworks or Windows WPF runtime behavior.

This scope excludes ScrollViewer integration, full WPF parity, acceptance on
other target frameworks, and Windows WPF runtime replay. See the
[user documentation](../../docs/scroll-changed-event-args.md) for the component
mapping and handler usage.
