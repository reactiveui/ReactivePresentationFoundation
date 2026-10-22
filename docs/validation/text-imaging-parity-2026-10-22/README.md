# Text and imaging compatibility — 22 October 2026

This delivery adds TextEffect, TextEffectCollection and its nested Enumerator, and the PixelFormat, PixelFormats and PixelFormatConverter family. It adds the TextEffects field/property pair on TextElement, TextBlock and FlowDocument. BitmapSizeOptions, Rotation and PixelFormatChannelMask already existed; the work retains those types and adds bitmap-size edge coverage. Implementation and tests use C#. SDK/settings-only migration remains unchanged.

## Comparison scope

The saved [C# probe](SurfaceAudit.cs) compares the nine complete type declarations listed in [types.txt](types.txt), plus only the TextEffects field/property/accessor declarations for the three framework owners. Existing unrelated owner declarations and inheritance are deliberately excluded from that projection; this is not an exact-class claim for those owners.

The probe includes accessible methods, fields, properties, events, explicit-interface declarations, parameter names, params/default projections, readonly method projections, enum values and static type flags. Custom attributes beyond those projections, recursive nullable annotations, physical assembly identities and complete behavior are excluded. The reference is Microsoft.WindowsDesktop.App.Ref 10.0.13 with .NET 10 framework references. Candidate/reference path lists and hashes identify the inspected artifacts. The probe takes the framework reference directory, candidate paths, reference paths and selected type list as arguments.

All twelve selected reports have empty missing/extra arrays: nine complete type declarations and three owner-member projections. The class audit covers five complete classes with zero class/interface differences, missing/extra accessible method declarations, or method-contract mismatches. Focused tests separately check collection localization metadata and pixel-format converter discovery.

To rebuild the saved standalone probe, copy Audit.csproj and SurfaceAudit.cs into an empty directory outside the checkout, then run it with the four arguments above. This preserves the isolated audit environment used for the receipts; the repository's production project settings are separate.

## Linux checks

The integrated net10.0 production/test build and final test-only compilation pass with zero warnings/errors on SDK 11.0.100-rc.2.26504.105. The WindowsBase test project also builds cleanly. Six focused selections pass 27 tests: three resource, eight collection, four owner, two added-owner metadata, four bitmap-size and six pixel-format cases. Broader Presentation selections pass 345 binding, six Freezable, 30 property-metadata and 31 dependency-property tests; WindowsBase selections pass 19 metadata and 38 dependency-property tests. These overlap and are not additive unique test counts.

New text/effect and metadata cases exercise defaults, nonnegative range guards, constructor validation order, child resources, graph copies, duplicate ownership, enumeration and array validation. Framework-owner cases check shared property identity, render-only noninherited metadata, independent mutable defaults, explicit null and document notifications. Added-owner regressions check factory retention through global metadata, unrelated owners, inherited overrides and explicit-null replacements.

Bitmap-size coverage exercises integer limits, factory independence, invalid dimension values/parameter names, validation order, rotation ordinals versus degree numbers and API visibility. Broader binding, Freezable, property and metadata selections overlap the focused tests; do not add their counts as unique tests. Saved text receipts record each selection.

Reproduce production/test compilation with `dotnet build tests/RPF.Presentation.Tests -f net10.0 --no-restore -v:q`. Run its test DLL using `--treenode-filter '/*/*/CLASS/*' --progress off --no-ansi`, substituting TextEffectTests, TextEffectCollectionTests, TextEffectsOwnerTests, FactoryAddedOwnerMetadataTests, BitmapSizeOptionsTests or PixelFormatTests. WindowsBase selections use its corresponding built DLL and the same filter syntax. Use separate output directories for concurrent test processes.

## Limits and lessons

Registration must preserve a default factory when copying metadata: copying only DefaultValue exposes the frozen prototype to unrelated added owners. Unspecified metadata inherits the factory, while explicit null replaces it. Preserve writable collection setters with narrow canonical API suppressions; fix ordinary analyzer diagnostics.

Pixel formats supply managed built-in metadata. Default value identity differs from PixelFormats.Default even though both have the same display name. Native WIC default-format failure is translated to NotSupportedException by WPF. Built-in channel counts/storage layouts are informed by official WIC documentation, with supplementary compatibility evidence for mask ordering. This run does not certify every mask byte against native Windows execution or implement extensible native WIC components.

PixelFormat bit widths and masks use private immutable lookup tables; mask views remain fresh and channel-byte access remains defensive. C# generated/refined the managed tables; no generation runtime is required by the product. Neutral English exception messages are retained without claiming the complete WPF localized message catalog.

Renderer text effects are not implemented here. The [resolver investigation](text-effect-resolution-prerequisites.md) records why TextEffectResolver/Target require a symbol-aware text container and TextPointer model before a faithful implementation. FlowDocument's existing inheritance and other owner gaps remain open. Full WPF parity, arbitrary prebuilt-library binding and macOS/native execution remain separate work; frozen inventory totals are unchanged.

See [text effects](../../text-effect-contracts.md), [bitmap sizing](../../bitmap-size-options.md), and the [worklist](../../api-parity-worklist.md). Each feature section is published through the GitHub app with an expected-head lease and matching local/published trees. Remote commit IDs differ because app publication preserves remote parent history.

Local section commits are `1bad55da`, `8c58087c`, `2f8e361d`, `6624604f`, `7bea54ac` and `66fc6220`. The saved hashes identify the audited/tested build artifacts rather than certifying a reproducible source-to-binary closure; later commits can change generated build metadata.
