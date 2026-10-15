# Binding transfer foundation evidence

The frozen genuine WPF caller uses only API available before the RelativeSource foundation. Its SHA-256 is `40712e57a07403a23b89047fbd1d9c30449c80fd0a5ae8fe73dd36fe3903f4ed`. Against the frozen old products it returns stale marker 23 and the compatibility host fails; the unchanged binary returns marker 31 with the corrected transfer engine. Both observations record the actual private runtime assemblies and their hashes.

The caller source hash is `5c423a1378b2d0d3108d80201fcba69d4ebcd75cd60328c5f58bc9b8c39a143b`. The genuine reference project and portable SDK project compile this exact physical file. The first portable SDK build reports four `CS8767` errors. After matching WPF's nullable-oblivious `IValueConverter` contract, the unchanged source builds with zero warnings and errors and returns marker 31 on the actual portable runtime. No warning setting or caller source was changed.

The metadata observer reads public reference metadata with `MetadataLoadContext`; it does not execute or inspect Microsoft implementation bodies. It records `Unknown` nullability for both return values and all reference parameters in the WPF contract, the mismatching old RPF annotations, and the corrected matching annotations. The observer source is retained as forensic C# text.

Eight general regression rows cover actual reentrant notifications, replaced one-time data contexts, both source-writing modes, disposal, rebinding, exception identity, recovery and bounded nonsettling conversion. The worker's frozen full test actor passes 1,462 cases, including those eight and 15 RelativeSource cases. That combined worker runtime includes the separate RelativeSource implementation; it is not evidence that those extra declarations belong to the shared transfer foundation. The orchestrator validates the shared patch separately before publishing it.

All execution here is local Linux x64. The artifacts do not assert native Windows/macOS behavior, full binding parity, or native WPF performance. `source.sha256` and `actors.sha256` identify the relevant worker inputs; absolute paths in raw logs are historical execution locations.

## Root integration

The shared patch was integrated independently of the RelativeSource implementation, over the committed resource hook and canonical collection getter. Strict PresentationFramework and same-source portable SDK fixture builds have zero warnings/errors. Actual root PF is `32db15775ecc515d76e1c839bb9157e26320ae9c972238f42f0915668434484c`.

The fresh complete Presentation actor passes **1,472/1,472** cases; the retained SDK actor `c7e7a727…` passes **390/390**, both with zero failures/skips. Eight new binding cases are included in the Presentation total. Independent genuine-reference actor `40712e57…` and root SDK actor `de772e3d…` return marker 31 on the actual private runtime. Eighteen products, 232 PresentationFramework C# source inputs and 55 independent-runtime files are guarded. The public converter method and per-position nullability projections are byte-identical to the genuine references, including every reference parameter and return value.

The previously rebuilt sample/dashboard probe also passes against this runtime. It preserves owner-thread binding updates, all four theme image bytes and the earlier measured image differences: sample 1,436 theme pixels; dashboard 1,792 theme pixels and 934 pixels per focused binding frame. This verifies the actual application consumers after the binding change; it does not repeat native-window lifecycle testing.

These first `root/` receipts predate the independently authored dispatcher lifetime commit `36fbd22`, pulled during integration. The subsequent `latest-root/` receipts cover the closure refreshed with that commit; the shared binding source and PF binary are identical. Earlier results remain historical rather than being relabeled as tests of the later WindowsBase build.

The refreshed WindowsBase DLL is `9ae659cc5fe8b6296deafe90a3e4d8380e65bba5304f47916f2e9e9b3c22780b`; its strict build and the fresh WindowsBase test build report zero warnings/errors. The updated closure passes **141 WindowsBase, 1,472 Presentation and 390 SDK tests**, zero failures/skips. The Presentation and SDK actors are unchanged from the first root run. Sample/dashboard observations repeat successfully and preserve the four image bytes. This includes the newly pulled shutdown-protection tests while retaining the binding implementation and consumer sources unchanged.
