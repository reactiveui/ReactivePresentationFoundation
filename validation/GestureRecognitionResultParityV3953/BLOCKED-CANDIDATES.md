# Ranked blocked candidates

These candidates were ranked ahead of or near the accepted carrier but are not dependency-closed passive additions.

1. `System.Windows.Interop.HwndSourceParameters`: its defaulted getters read absent mutable globals from `Keyboard.DefaultRestoreFocusMode` and `HwndSource.DefaultAcquireHwndFocusInMenuMode`. Adding the struct alone cannot reproduce canonical behavior.
2. `System.Windows.Media.PixelFormat`: channel masks and extended bits-per-pixel behavior depend on WIC COM and absent pixel-format tables, GUID mappings, and related services. It is not a pure stored-value carrier.
3. `MS.Internal.BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailureOptions`: the enum is nested in an absent outer type whose canonical implementation includes configuration, registry, sealing, and dispatcher behavior. An incomplete outer shell would be incorrect.
4. `System.Printing.PrintDocumentImageableArea`: although its six values are stored doubles, construction allocates `PrintSystemDispatcherObject`, and every canonical accessor verifies dispatcher/thread access. The class is not a dependency-free carrier.

`GestureRecognitionResult` is the highest-ranked examined candidate that is absent at the base revision, has only existing dependencies, and exactly preserves unrestricted stored values without external behavior.
