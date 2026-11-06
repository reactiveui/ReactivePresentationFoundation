# AccessText WPF oracle

Run on Windows with the genuine Microsoft.WindowsDesktop.App and Microsoft.NETCore.App 10.0.13 runtimes installed:

```powershell
dotnet run --project validation/AccessTextOracle/AccessTextOracle.csproj -- --coverage --coverage-output-format cobertura
```

The project imports the repository analyzer settings, references genuine WPF (no RPF product assembly references), and disables runtime roll-forward. Tests verify the actual loaded framework location and runtime version. TUnit runs each test on an STA thread.

The assertions characterize dependency-property flags and callback presence, public defaults, text replacement, escaped underscores, surrogate mnemonic code units, inline/logical ownership before and after layout, formatting forwarding, markup validation, moved-inline mnemonic behavior, cross-thread access, and unhosted access-key query routing. A second suite checks actual GlyphRunDrawing characters for ellipsis at tiny, narrow, and infinite widths and when wrapping with constrained height. These are API observations, not a claim that the internal TextBlock text is the final rendered glyph sequence. AccessText deliberately retains the first mnemonic underscore in its exposed Run text, even after layout. The internal TextBlock has no logical children; the Runs belong logically to AccessText.

This oracle executes only on Windows. It supplies the Microsoft baseline for portable RPF tests; it does not verify Linux or macOS behavior.

Mnemonic drawing tests separately verify that '_A' draws 'A', '__A' draws '_A', and 'A_B' draws 'AB', while the public Run and TextRange retain the mnemonic marker. They enable or disable WPF's internal KeyboardNavigation.ShowKeyboardCuesProperty through test-only reflection; this flag is not a public API. Visible cues add underline geometry beneath the mnemonic glyph while leaving public Run.Style and Run.TextDecorations unchanged.

Physical graph tests snapshot every TextPointer context boundary, offset, parent and adjacent Run identity, and both forward/backward text runs. The nested mnemonic Run has a marker-free Text property but its own TextRange restores the marker. Mutation cases separately pin down hidden Run.Text updates, prefix pointer insertion, nested TextRange replacement, outer Run.Text replacement, and movement of a previously captured live pointer. Scope tests cover raw registered Border and AccessText with routed Scope/Target handlers, including disabled and hidden registrations.
