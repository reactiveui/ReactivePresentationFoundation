# RequestBringIntoViewEventArgs parity validation

This harness checks the bounded contract of `System.Windows.RequestBringIntoViewEventArgs` and `RequestBringIntoViewEventHandler` in PresentationFramework. The public, unsealed argument class derives from `RoutedEventArgs`. Its only constructor is internal and has the exact signature `RequestBringIntoViewEventArgs(DependencyObject target, Rect targetRect)`; the public getter-only properties are `DependencyObject TargetObject` and `Rect TargetRect`. The delegate signature is `void (object sender, RequestBringIntoViewEventArgs e)`.

The candidate stores the supplied target reference and rectangle unchanged, including null, `Rect.Empty`, negative coordinates, NaN, and infinities. It adds no rectangle validation or normalization. Construction leaves the inherited routed state at its defaults, and later changes to `Source` or `Handled` do not alter the payload.

`GenuineCaller` compiles against genuine WindowsDesktop 10.0.13 reference assemblies supplied through `OfficialReferenceDirectory`. It reflects the internal constructor and protected override because applications have no public construction entry point. `CallerHost` loads that unchanged compiled caller against the physical candidate closure supplied through `CandidateDir`, reporting assembly paths, identities, and SHA-256 hashes for the six required assemblies and the caller. This is candidate execution of an official-reference-compiled caller; it is not Windows WPF runtime replay.

`FocusedTests` exposes three fixture entry points covering:

- Construction and metadata: class inheritance, internal-only constructor and parameter names, protected virtual override slot, getter-only properties, private field shape, oblivious nullable metadata, delegate signature, target identity, rectangle preservation, and inherited state defaults and independence.
- Protected typed dispatch: sender and argument identity, null sender, multicast order and shared `Handled` state, null-handler `NullReferenceException`, incompatible-handler `InvalidCastException`, and unchanged exception propagation that stops subsequent handlers.
- Public routed dispatch: registration of a custom direct routed event, typed invocation through `UIElement.RaiseEvent`, handler removal, propagated handler exceptions, and restoration of the event identifier after the exception case.

The dispatch override casts to `RequestBringIntoViewEventHandler` before invocation. Both `RoutedEventHandler` and `EventHandler<RequestBringIntoViewEventArgs>` are incompatible delegate types despite their superficially similar signatures.

Accepted verification on 2026-10-17 recorded 3/3 focused TUnit tests passing, with zero failures or skips, and successful execution of the unchanged genuine-WindowsDesktop-10.0.13-reference-compiled caller against the physical candidate closure on .NET 10.0.13. Whole selected source-file coverage passed: 9/9 executable lines (100%) and 0/0 branches (no reported branches). All declared public/protected metadata matched the genuine reference contract with raw equality, including nullable encodings. The metadata comparer rejected these leaf mutations: RequestBringIntoViewEventArgs: 126; RequestBringIntoViewEventHandler: 159. These mutation counts are metadata-comparer probes, not runtime tests. See the [retained evidence dossier](../../docs/validation/generator-routed-contracts-2026-10-17/README.md).

The strict `framework-fourth.log` build completed with zero warnings and zero errors. PDB identity and source-checksum review passed for all six closure modules and all 1,074 PDB documents. This acceptance is bounded to the retained .NET 10 candidate and actual .NET 10.0.13 runtime; it does not establish other target frameworks or Windows WPF runtime behavior.

The scope excludes scrolling, a bring-into-view engine, automatic request production, framework `RequestBringIntoView` event integration, full WPF parity, other target frameworks, and Windows-runtime replay. See the [contract guide](../../docs/request-bring-into-view-event-args.md) for a handler example.
