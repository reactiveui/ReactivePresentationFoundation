# Text, fonts and rich documents

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/rpf-logo-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/rpf-logo-light.png">
  <img alt="RPF logo" src="../../assets/branding/rpf-logo-light.png" width="160">
</picture>

[Home](../../README.md) · [Guide index](README.md) · [API and examples](api-and-examples.md)

## Plain and masked editing

`TextBox` supports text, read-only state, multiline/tab acceptance, maximum length, character casing, caret/selection and selected text within the portable subset. Bind `Text` with `Mode=TwoWay, UpdateSourceTrigger=PropertyChanged` for immediate view-model updates; use the [binding guide](controls-and-xaml.md#bindings-resources-and-templates-in-practice) for other trigger choices.

[CharacterCasing](../textbox-character-casing.md) applies to committed user input while preserving programmatic text. `PasswordBox.Password` is a CLR property, with no dependency-property binding; its mutable text buffer is wiped and `SecurePassword` returns an independent read-only snapshot. See the [interaction guide](../desktop-interaction-controls.md) and [scoped evidence](compatibility-evidence.md) for grapheme, lifetime, threading and editing limits.

## Fonts and Unicode

Measurement, hit testing and CPU Skia drawing share grapheme-aware fallback. On Ubuntu install `fonts-dejavu-core` and `fonts-dejavu-extra` for Latin regular/bold/italic faces, and `fonts-noto-cjk` plus `fonts-noto-color-emoji` for available CJK/emoji glyphs. Restart after installing fonts: missing files are cached for the process lifetime.

Linux optionally discovers exact installed primary font families with Fontconfig and matches the nearest installed weight, stretch and slant. Explicit `RPF_FONT_*_PATH` settings override discovery; absent families or unavailable Fontconfig use deterministic DejaVu/Liberation fallbacks. See [rendering configuration](../rendering-options.md) for collection, variable-font and cache limitations. `RPF_FONT_PATH` is an environment variable, not an MSBuild property.

Glyph fallback checks installed Noto Sans/Serif CJK regular and bold collections and Noto Color Emoji first. If none covers the whole grapheme, Fontconfig searches other installed fonts using the requested family and style. Fontconfig remains optional and the known Noto files can still supply fallback glyphs without it.

Native font matching paths exist for Windows/macOS; this does not establish macOS execution evidence. Installed coverage determines whether a character or emoji sequence can render. Bidi, IME, complete Unicode shaping and WPF metrics remain incomplete.

`GlyphTypeface` can load standalone TrueType or OpenType SFNT files and registered package parts that contain the required horizontal metrics and a Unicode cmap in format 4 or 12. It exposes face style, weight and stretch, symbol classification, embedding rights, height, baseline, capital and x heights, underline and strikethrough metrics, the glyph count, nominal character map, advance widths and left side bearings. Symbol-only fonts without a supported Unicode cmap are not yet loadable. Right side bearings are available for TrueType outlines; accessing an individual bearing for a CFF outline throws `NotSupportedException`. Capital or x height also throws when its metadata is unavailable and a CFF glyph outline is needed for fallback. Its font stream reopens the source and belongs to the caller. This is a partial implementation: font collections, other font sources, variable-font named instances, simulation-adjusted metrics, outlines, subsetting and other members remain incomplete. Non-`None` style simulations throw `NotSupportedException` rather than returning unadjusted metrics. Some fonts accepted by WPF lack tables required by this reader, and RPF's metric snapshot does not retain WPF's font-file mapping lock.

`TextRunCache` supports creating, changing and invalidating an empty cache. Populating and reusing cached runs requires `TextFormatter`, which remains incomplete.

## FlowDocument and RichTextBox

The portable document subset includes rich text editing and formatting, inline images/hyperlinks, clipboard integration and supported stream formats. The [OperationsDashboard Rich report editor](../../samples/OperationsDashboard/README.md#rich-report-editor) is the complete consumer example: its reusable ribbon raises edit requests and the host applies them to the selection or future caret input.

The example covers font family/size, bold/italic/underline, foreground/highlight, paragraph alignment, clipboard, undo/redo, image and hyperlink insertion. Its seeded report includes Unicode and scrolling content. `TextRange.CanSave`/`CanLoad` should determine active-backend format capabilities rather than assuming every format is shared. The sample inspects Text, UnicodeText, RTF, HTML, XAML and XamlPackage where supported; native WPF does not support HTML or UnicodeText through `TextRange.Save`. UnicodeText remains a clipboard format; plain-text serialization intentionally drops formatting.

On a pure Wayland session, the managed Wayland host uses the compositor's core `wl_data_device` selection protocol. Clipboard publication requires a shown, focused RPF surface and a genuine keyboard or pointer input serial, as required by Wayland. The owner must remain alive because core Wayland does not provide a clipboard-manager persistence contract; a request to persist after exit is rejected rather than reported as successful. RPF-to-RPF transfers preserve the exact WPF format names and bytes in a private versioned representation, while also advertising standard UTF-8 text, RTF, HTML, CSV, XAML and encoded-image MIME types for other applications. X11 and native Windows continue to use their respective OS transports.

The independent clipboard probe has windowed `write-windowed` and `read-windowed` modes for genuine compositor validation. The WSLg test is run with `DISPLAY` removed so an X11 fallback cannot satisfy it; each probe surface must receive a real click before the transfer. The test transfers Unicode text, RTF with formatting/link/image data, HTML, XAML, XamlPackage and PNG bytes between separate processes, then decodes the standard image representation.

Flow content supports explicit `FrameworkContentElement.Style`, `BasedOn` and local-value restoration after a style is removed. Hyperlinks have blue/underline defaults, with gray foreground when the owning editor disables document interaction. See [document architecture and limits](../architecture-and-compatibility.md) and the [control ledger](../control-compatibility.md).

Native interaction, font fallback, bidi, scrolling chrome and document structures have remaining gaps. This example does not establish full RichTextBox, FlowDocument, pagination or printing parity.

## Package signing certificate selection

RPF adds `PackageDigitalSignatureManager.CertificateSelector`, a `Func<IntPtr, X509Certificate?>` callback for selecting a signing certificate. When `Sign(parts)` or `Countersign()` needs a certificate, RPF calls this callback on any platform if it is set, passing the manager's `ParentWindow` handle. Return a certificate with its private key to sign, or return `null` to cancel; the signing method then returns `null`.

Without a callback, Windows uses the WPF-compatible certificate selector. On Linux and macOS, these selection-based overloads throw `PlatformNotSupportedException` unless a callback is configured. Overloads that accept a certificate directly do not need the selector. `CertificateSelector` is an RPF extension and is not available on Microsoft WPF.

Legacy RSA/SHA-1 signing and verification may be rejected by the host cryptographic policy, for example on Fedora.

When trimming, applications using custom registered XML signature algorithms must retain the runtime registry and the algorithms' constructors. Package-signature Native AOT support is not established: a strict Native AOT publish failed.

## Encrypted package detection

`EncryptedPackageEnvelope.IsEncryptedPackageEnvelope` can inspect a file or a readable, seekable stream for the compound-file marker used by WPF. A positive result identifies the envelope structure; it does not prove that its contents are encrypted, valid, or readable. Stream detection leaves ownership of the stream with the caller.

Envelope creation, opening, decryption, package properties and rights-management operations are not yet implemented.
