# Reusable content alignment view

`AlignmentView` is an ordinary WPF `UserControl` library. Run the showcase [Operations Dashboard](../OperationsDashboard/README.md) and choose **Content alignment** to compare a plain content control with a trailing content presenter in an explicit template. The button changes both controls' alignment properties; the explicit presenter follows them, while the plain presenter's behavior depends on its theme template. The view's own content stretches through the `UserControl` metadata defaults.

The XAML and code-behind are unchanged between the Windows WPF and portable SDK paths. Resolve an actual `ReactiveUI.RPF.Sdk` package version through a versioned SDK declaration and configure its feed, then build `ContentAlignmentCard.csproj` using `RPFBackend=Portable`. This library has no application entry point. On Windows, the SDK's Windows WPF path uses Microsoft's installed desktop tooling.

The checked-in `validation/COHORTS.md (cohort ContentAlignmentFixture); license: third-party/dotnet-wpf/LICENSE.TXT` directly runs the current compiler against this same XAML and compiles this same code-behind against project references. It observes actual generated literals, style setters, template bindings, routed click handlers and resulting arrangement without requiring a packaged SDK. Its Linux result does not establish packaged SDK, native window, Windows/macOS or Microsoft WPF execution.

See [content alignment](../../docs/content-alignment.md) for precedence and scope.

Validated portable direct-project results for this increment are in [the validation record](../../docs/validation/content-alignment/README.md). The generated fixture registers genuine Skia text measurement and records six successful behavior groups. Windows WPF and packaged SDK builds of this new sample remain unperformed.
