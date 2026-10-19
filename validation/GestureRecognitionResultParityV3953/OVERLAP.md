# Overlap review

No product implementation, proposal, or dedicated documentation for `System.Windows.Ink.GestureRecognitionResult` exists at base revision `9e6437862e2ccd993010d917df9a687dec515d72`. Matches inside this packet are authority, validation, or proposed integration files.

The selected carrier does not overlap the explicitly excluded or queued cohort:

- `XamlSourceInfo`
- `BitmapMetadataBlob`
- `DataFormat`
- `InputScope`
- `CollectionViewRegisteringEventArgs`
- `GeometryHitTestParameters`
- `MultiBinding`
- `SpotLocation`

It also does not overlap the screened EventArgs cohort (`PropertyDataChangedEventArgs`, `HwndDpiChangedEventArgs`, `GetPageCompletedEventArgs`, or input-language EventArgs types). The only dependencies in its signature are the already-present `RecognitionConfidence` and `ApplicationGesture` enums.
