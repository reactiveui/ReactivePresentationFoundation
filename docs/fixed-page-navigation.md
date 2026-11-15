# Fixed page and fixed document navigation

Ported from WPF `Hyperlink.cs`, `FixedPage.cs`, `FixedHyperlink.cs`, `FixedDocument.cs`, `DocumentSequence.cs` and `BindUriHelper.cs`.

What works:

- `FixedPage.NavigateUri` is registered with `Hyperlink.OnNavigateUriChanged`. Only `Path`, `Canvas`, `Glyphs` and `FixedPage` become
  pseudo-hyperlinks: they get the hand cursor and key and mouse handlers. A press with capture followed by a release over the element,
  or the Enter key, raises `Hyperlink.RequestNavigate` on the element. Other elements (for example `Border`) are unaffected.
- `Hyperlink` and the pseudo-hyperlinks share one code path (`Hyperlink.Navigation.cs`). `Hyperlink.OnClick` navigates first, then raises
  `Click`, then runs the command, as in WPF.
- `FixedPage.GetLinkUri` resolves the destination: a relative link with a fragment inside a document sequence points at the start part of
  the sequence plus the fragment. Relative links resolve against the base URI, or against the current navigation source for fragment-only links.
- `FixedDocument`, `FixedDocumentSequence` and `FixedPage` implement the internal `IFixedNavigate`: numbers find pages (one based), names find
  elements, `PageContent.LinkTargets` name pages that are not loaded inline. A fragment navigation of a hosting `Frame` or `NavigationWindow`
  that nothing handled brings the element into view; if pagination is not complete the navigation waits for it.

Not implemented:

- The browser status bar and URI spoofing countermeasures of `Hyperlink` (off by default in WPF), `Hyperlink.QueryCursor` for editable text
  (RPF has no `TextEditor.IsReadOnly` for hyperlinks) and the user-initiated check of input events.
- `FixedPage.OnVisualParentChanged` adds a `HighlightVisual` adorner for text selection; `FixedPage.OnPreviewMouseWheel` only acts in WPF debug builds.
- `FixedPage.GetElement`/`CreateFixedNode`, `XpsValidatingLoader.DocumentMode` and the `FixedDocument` text services (`ITextContainer`,
  `RubberbandSelector`) belong to the fixed text selection area, which is not started.
- The `NavigationService` attached property of WPF does not exist; the fragment handler is called from `NavigationService` directly.

Verified on Linux. Not verified on Windows or macOS.
